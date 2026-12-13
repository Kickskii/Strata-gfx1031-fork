"""A/B benchmark runner for local Strata OpenAI-compatible servers.

Sends a deterministic multi-prompt battery to http://127.0.0.1:8179/v1/chat/completions,
captures OpenAI usage + llama.cpp/Strata `timings` + parsed `strata serve:` log lines
(prompt prefill tok/s, decode tok/s, draft acceptance, expert cache hit %, KV RAM streaming),
and writes a JSON summary for clean A/B comparison across engine builds and tuning presets.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import statistics
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path


SERVE_LINE_RE = re.compile(
    r"strata serve: prompt (\d+) tokens = (\d+) reused \+ (\d+) read in ([0-9.]+) ms "
    r"\(([0-9.]+) tok/s\), (\d+) generated in ([0-9.]+) ms \(([0-9.]+) tok/s\), "
    r"drafts accepted (\d+) of (\d+), (\d+) checkpoints"
)
EXPERT_LINE_RE = re.compile(
    r"strata serve: decode expert cache hit rate: ([0-9.]+)% \((\d+) hits / (\d+) lookups\)"
)
KV_STREAM_RE = re.compile(
    r"strata serve: KV streaming: ([0-9.]+)% of (\d+) block reads hit VRAM, ([0-9.]+) MiB read from RAM"
)


def http_json(url: str, payload: dict | None = None, timeout: float = 600.0) -> tuple[int, dict]:
    data = None if payload is None else json.dumps(payload).encode("utf-8")
    headers = {"Content-Type": "application/json"} if data is not None else {}
    req = urllib.request.Request(url, data=data, headers=headers, method="POST" if data else "GET")
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            raw = resp.read().decode("utf-8", errors="replace")
            return resp.status, json.loads(raw)
    except urllib.error.HTTPError as e:
        raw = e.read().decode("utf-8", errors="replace")
        return e.code, {"error_raw": raw}


def wait_for_ready(base_url: str, timeout_s: float) -> dict:
    deadline = time.time() + timeout_s
    health_url = f"{base_url}/health"
    status_url = f"{base_url}/v1/status"
    last_err = ""
    while time.time() < deadline:
        try:
            code, h = http_json(health_url, timeout=5.0)
            if code == 200 and h.get("loaded") is True:
                _, st = http_json(status_url, timeout=5.0)
                return {"health": h, "status": st}
            last_err = f"HTTP {code}: {h}"
        except Exception as e:
            last_err = str(e)
        time.sleep(2.0)
    raise RuntimeError(f"Server at {base_url} did not become loaded within {timeout_s}s ({last_err})")


def make_code_block(repeat_n: int) -> str:
    unit = (
        "// Simulated RDNA2/gfx1031 HIP MoE expert kernel segment #{idx}\n"
        "template<int BLOCK_ROW, int N_EMB>\n"
        "__device__ inline float dot_q8_segment_{idx}(const int32_t* __restrict__ w, "
        "const int8_t* __restrict__ x, float scale_w, float scale_x) {{\n"
        "    int32_t acc = 0;\n"
        "    #pragma unroll\n"
        "    for (int i = 0; i < 8; ++i) {{\n"
        "        acc = __builtin_amdgcn_sdot4(w[i], ((const int32_t*)x)[i], acc, false);\n"
        "    }}\n"
        "    return static_cast<float>(acc) * scale_w * scale_x + {idx}.0e-4f;\n"
        "}}\n"
    )
    return "\n".join(unit.format(idx=i) for i in range(repeat_n))


def make_prose_block(repeat_n: int) -> str:
    paras = [
        (
            "Note #{idx}: In sparse mixture-of-experts inference on RDNA2 discrete GPUs (12 GiB VRAM over PCIe 3.0 x8/x16), "
            "total token latency splits cleanly into dense attention projections, router scoring, top-k expert gather from "
            "VRAM arena or pinned host memory, Q4 quantized KV streaming reads across long contexts, and multi-token "
            "speculative verification."
        ),
        (
            "Observation #{idx}: Quantizing K and V tensors to 4-bit blocks shrinks host-to-device DMA pressure by roughly "
            "half relative to 8-bit KV storage at 262144-token context capacity, shifting bottlenecks from PCIe bandwidth "
            "toward wave occupancy, LDS bank conflict avoidance, and VGPR spill elimination on Wave32/Wave64 kernels."
        ),
    ]
    return "\n\n".join(paras[i % len(paras)].format(idx=i) for i in range(repeat_n))


def build_cases(include_24k: bool = True) -> list[dict]:
    code_8k = make_code_block(68)
    prose_2k = make_prose_block(26)
    cases = [
        {
            "id": "p1_short_direct",
            "description": "Short prompt, direct answer (thinking off)",
            "messages": [
                {
                    "role": "user",
                    "content": (
                        "Explain in 5 concise bullet points why LDS shared-memory activation staging "
                        "reduces global memory traffic in sparse MoE expert matrix-vector kernels."
                    ),
                }
            ],
            "max_tokens": 180,
            "reasoning_effort": "off",
            "temperature": 0.0,
        },
        {
            "id": "p2_prose_2k",
            "description": "~2.2K token technical context prefill + prose synthesis (thinking off)",
            "messages": [
                {
                    "role": "user",
                    "content": (
                        "Read the engineering notes below carefully, then write a structured 6-point checklist "
                        "prioritizing VRAM budget vs PCIe transfer vs kernel occupancy optimizations.\n\n"
                        + prose_2k
                    ),
                }
            ],
            "max_tokens": 220,
            "reasoning_effort": "off",
            "temperature": 0.0,
        },
        {
            "id": "p3_code_8k",
            "description": "~8K token C++/HIP code prefill + analysis/code output (thinking off)",
            "messages": [
                {
                    "role": "user",
                    "content": (
                        "Review the generated HIP device helpers below. Identify any alignment or pointer-aliasing "
                        "hazards when casting `const int8_t*` to `const int32_t*` on AMDGPU and provide a clean corrected "
                        "device helper template using byte-safe `memcpy` loads.\n\n```cpp\n"
                        + code_8k
                        + "\n```"
                    ),
                }
            ],
            "max_tokens": 256,
            "reasoning_effort": "off",
            "temperature": 0.0,
        },
        {
            "id": "p4_cached_followup",
            "description": "Multi-turn continuation reusing p3_code_8k prefix in KV cache",
            "reuse_from": "p3_code_8k",
            "followup_user": (
                "Now show how you would specialize that corrected helper for `block_q8_1` with a trailing "
                "half2 scale factor `(d, s)` and compute the exact VGPR count impact if unrolled by 8."
            ),
            "max_tokens": 200,
            "reasoning_effort": "off",
            "temperature": 0.0,
        },
        {
            "id": "p5_thinking_low",
            "description": "Realistic low-effort reasoning + answer (~1.2K prompt)",
            "messages": [
                {
                    "role": "user",
                    "content": (
                        "Given 40 MoE layers with 256 experts each, 8 active routed experts plus 1 shared expert, "
                        "2048 hidden size, 512 expert FFN width, 12 GiB VRAM (11.2 GiB WDDM budget), and 20480 resident "
                        "KV cells in VRAM with 262144 max context in pinned RAM using Q4_0 KV cache: calculate why "
                        "batching shared-memory gate/up activations helps decode tokens/s and what bounds PCIe misses.\n\n"
                        + make_prose_block(10)
                    ),
                }
            ],
            "max_tokens": 384,
            "reasoning_effort": "low",
            "temperature": 0.0,
        },
    ]
    if include_24k:
        dossier_24k = make_prose_block(300)
        cases.append(
            {
                "id": "p6_ram_kv_24k",
                "description": "~24K prompt exceeding --kv-resident 20480 (forces host-RAM KV streaming)",
                "messages": [
                    {
                        "role": "user",
                        "content": (
                            "Summarize the recurring bottleneck themes across Notes #0 through #299 below in 5 numbered points, "
                            "explicitly citing Note #0, Note #149, and Note #299.\n\n"
                            + dossier_24k
                        ),
                    }
                ],
                "max_tokens": 128,
                "reasoning_effort": "off",
                "temperature": 0.0,
            }
        )
    return cases


def build_long_cases() -> list[dict]:
    def make_haystack(case_id: str, repeat_n: int, needle_frac: float, needle_tag: str) -> str:
        header = f"Archive Dossier [{case_id}] - System Memory & KV Telemetry Log:\n\n"
        insert_at = max(1, min(repeat_n - 1, int(repeat_n * needle_frac)))
        chunks = [header]
        for i in range(repeat_n):
            if i == insert_at:
                chunks.append(
                    f"\n[CRITICAL AUDIT RECORD #{i} ({case_id})]: The verified checksum passphrase for shard "
                    f"calibration in this dossier is `{needle_tag}`. Record this exact passphrase.\n\n"
                )
            if i % 2 == 0:
                chunks.append(
                    f"Log Entry #{i} [{case_id}]: Sparse MoE RDNA2 host-resident KV block paging check "
                    f"(sequence bucket {i % 64}, PCIe transfer window {i * 7 % 997}).\n"
                )
            else:
                chunks.append(
                    f"Telemetry Sample #{i} [{case_id}]: Quantized 4-bit KV block read verification "
                    f"(ring epoch {i % 128}, attention group offset {i * 13 % 509}).\n"
                )
        return "".join(chunks)

    # Note: ~41.1 tokens per entry -> 1550 (~64K), 3100 (~128K), 5900 (~243K < 262144 max_ctx)
    return [
        {
            "id": "long_64k",
            "description": "~64K uncached prefill + host-RAM KV streaming + needle recall",
            "messages": [
                {
                    "role": "user",
                    "content": (
                        make_haystack("L64K", 1550, 0.50, "VERIFICATION-TAG-OMEGA-4917")
                        + "\n\nQuestion: What is the exact checksum passphrase inside the CRITICAL AUDIT RECORD above? "
                          "Reply with the passphrase string only."
                    ),
                }
            ],
            "expected_needle": "VERIFICATION-TAG-OMEGA-4917",
            "max_tokens": 64,
            "reasoning_effort": "off",
            "temperature": 0.0,
        },
        {
            "id": "long_128k",
            "description": "~128K uncached prefill + host-RAM KV streaming + needle recall",
            "messages": [
                {
                    "role": "user",
                    "content": (
                        make_haystack("L128K", 3100, 0.35, "VERIFICATION-TAG-SIGMA-8324")
                        + "\n\nQuestion: What is the exact checksum passphrase inside the CRITICAL AUDIT RECORD above? "
                          "Reply with the passphrase string only."
                    ),
                }
            ],
            "expected_needle": "VERIFICATION-TAG-SIGMA-8324",
            "max_tokens": 64,
            "reasoning_effort": "off",
            "temperature": 0.0,
        },
        {
            "id": "long_243k",
            "description": "~243K uncached prefill (near 262144 cap) + host-RAM KV streaming + needle recall",
            "messages": [
                {
                    "role": "user",
                    "content": (
                        make_haystack("L243K", 5900, 0.65, "VERIFICATION-TAG-KAPPA-7159")
                        + "\n\nQuestion: What is the exact checksum passphrase inside the CRITICAL AUDIT RECORD above? "
                          "Reply with the passphrase string only."
                    ),
                }
            ],
            "expected_needle": "VERIFICATION-TAG-KAPPA-7159",
            "max_tokens": 96,
            "reasoning_effort": "off",
            "temperature": 0.0,
        },
        {
            "id": "long_243k_decode",
            "description": "Multi-turn decode reusing ~243K prompt KV cache across 200 generated tokens",
            "reuse_from": "long_243k",
            "followup_user": (
                "Confirm the exact checksum passphrase once more, then explain in 4 concise technical bullet points "
                "why 4-bit NVFP4 KV streaming over pinned host RAM scales to 262144 tokens on a 12 GiB VRAM GPU."
            ),
            "expected_needle": "VERIFICATION-TAG-KAPPA-7159",
            "max_tokens": 200,
            "reasoning_effort": "off",
            "temperature": 0.0,
        },
    ]


def parse_new_log_chunk(log_text: str) -> dict:
    serves = [m.groups() for m in SERVE_LINE_RE.finditer(log_text)]
    experts = [m.groups() for m in EXPERT_LINE_RE.finditer(log_text)]
    kvs = [m.groups() for m in KV_STREAM_RE.finditer(log_text)]
    out: dict = {}
    if serves:
        p_tok, reused, read, p_ms, p_tps, g_tok, g_ms, g_tps, d_acc, d_tot, ckpt = serves[-1]
        out["engine_serve"] = {
            "prompt_tokens": int(p_tok),
            "reused_tokens": int(reused),
            "read_tokens": int(read),
            "prompt_ms": float(p_ms),
            "prompt_tok_s": float(p_tps),
            "generated_tokens": int(g_tok),
            "decode_ms": float(g_ms),
            "decode_tok_s": float(g_tps),
            "drafts_accepted": int(d_acc),
            "drafts_total": int(d_tot),
            "checkpoints": int(ckpt),
        }
    if experts:
        pct, hits, lookups = experts[-1]
        out["expert_cache"] = {
            "hit_rate_pct": float(pct),
            "hits": int(hits),
            "lookups": int(lookups),
        }
    if kvs:
        pct, reads, ram_mib = kvs[-1]
        out["kv_streaming"] = {
            "vram_hit_pct": float(pct),
            "block_reads": int(reads),
            "ram_read_mib": float(ram_mib),
        }
    return out


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--url", default="http://127.0.0.1:8179")
    ap.add_argument("--label", default="baseline_0176")
    ap.add_argument("--log", default="")
    ap.add_argument("--out", default="")
    ap.add_argument("--wait-timeout", type=float, default=180.0)
    ap.add_argument("--no-24k", action="store_true")
    ap.add_argument("--long-ctx", action="store_true")
    args = ap.parse_args()

    base = args.url.rstrip("/")
    print(f"[bench] waiting for {base}/health (timeout {args.wait_timeout}s)...", flush=True)
    meta = wait_for_ready(base, args.wait_timeout)
    model_id = meta["health"].get("model") or "qwen4-35b-a3b-gsq-rco-iq3_xxs"
    engine_ver = (meta.get("status") or {}).get("engine")
    print(f"[bench] ready! model={model_id} engine={engine_ver} max_ctx={meta['health'].get('max_context')}", flush=True)

    log_path = Path(args.log) if args.log else None
    cases = build_long_cases() if args.long_ctx else build_cases(include_24k=not args.no_24k)
    history_by_id: dict[str, tuple[list[dict], str]] = {}
    results = []

    for idx, case in enumerate(cases, 1):
        if "reuse_from" in case:
            if case["reuse_from"] not in history_by_id:
                print(f"[bench] SKIP {case['id']} (parent {case['reuse_from']} failed)", file=sys.stderr)
                results.append({"id": case["id"], "skipped": True, "reason": "parent failed"})
                continue
            prev_msgs, prev_reply = history_by_id[case["reuse_from"]]
            messages = prev_msgs + [
                {"role": "assistant", "content": prev_reply},
                {"role": "user", "content": case["followup_user"]},
            ]
        else:
            messages = case["messages"]

        log_offset = log_path.stat().st_size if (log_path and log_path.exists()) else 0
        payload = {
            "model": model_id,
            "messages": messages,
            "max_tokens": case["max_tokens"],
            "temperature": case["temperature"],
            "reasoning_effort": case["reasoning_effort"],
            "stream": False,
        }
        print(f"[bench] ({idx}/{len(cases)}) running {case['id']} ({case['description']})...", flush=True)
        t0 = time.perf_counter()
        code, resp = http_json(f"{base}/v1/chat/completions", payload=payload, timeout=900.0)
        wall_s = time.perf_counter() - t0
        if code != 200 or "choices" not in resp:
            print(f"[bench] ERROR {case['id']} HTTP {code}: {resp}", file=sys.stderr)
            results.append({"id": case["id"], "http_status": code, "error": resp, "wall_s": wall_s})
            continue

        choice = resp["choices"][0]
        msg = choice.get("message") or {}
        content = msg.get("content") or ""
        reasoning = msg.get("reasoning_content") or ""
        history_by_id[case["id"]] = (messages, content)

        # Allow engine thread ~0.25s to flush its serve/kv lines to log
        time.sleep(0.25)
        log_parsed = {}
        if log_path and log_path.exists():
            with log_path.open("rb") as fh:
                fh.seek(log_offset)
                chunk = fh.read().decode("utf-8", errors="replace")
            log_parsed = parse_new_log_chunk(chunk)

        timings = resp.get("timings") or {}
        usage = resp.get("usage") or {}
        es = log_parsed.get("engine_serve") or {}
        p_tps = es.get("prompt_tok_s") or timings.get("prompt_per_second") or 0.0
        d_tps = es.get("decode_tok_s") or timings.get("predicted_per_second") or 0.0
        reused = es.get("reused_tokens") if "reused_tokens" in es else timings.get("cache_n", 0)
        read_n = es.get("read_tokens") if "read_tokens" in es else timings.get("prompt_n", 0)
        gen_n = es.get("generated_tokens") if "generated_tokens" in es else usage.get("completion_tokens", 0)
        print(
            f"  -> wall={wall_s:.2f}s | reused={reused} read={read_n} prefill={p_tps:.1f} tok/s | "
            f"gen={gen_n} decode={d_tps:.1f} tok/s | preview={content[:80].replace(chr(10), ' ')!r}",
            flush=True,
        )
        if log_parsed.get("expert_cache") or log_parsed.get("kv_streaming"):
            print(f"     telemetry={json.dumps({k: v for k, v in log_parsed.items() if k != 'engine_serve'})}", flush=True)

        needle_ok = None
        if "expected_needle" in case:
            needle_ok = case["expected_needle"] in (content + "\n" + reasoning)
            print(f"     needle_hit={needle_ok} (expected={case['expected_needle']})", flush=True)

        results.append(
            {
                "id": case["id"],
                "description": case["description"],
                "wall_s": round(wall_s, 3),
                "finish_reason": choice.get("finish_reason"),
                "needle_ok": needle_ok,
                "usage": usage,
                "timings": timings,
                "log_metrics": log_parsed,
                "reasoning_chars": len(reasoning),
                "content_chars": len(content),
                "content_preview": content[:200],
            }
        )

    uncached_prefills = [
        (r.get("log_metrics", {}).get("engine_serve", {}).get("prompt_tok_s")
         or r.get("timings", {}).get("prompt_per_second"))
        for r in results
        if r.get("http_status", 200) == 200
        and (r.get("log_metrics", {}).get("engine_serve", {}).get("read_tokens", 0) >= 500)
        and (r.get("log_metrics", {}).get("engine_serve", {}).get("reused_tokens", 0) == 0)
    ]
    all_decodes = [
        (r.get("log_metrics", {}).get("engine_serve", {}).get("decode_tok_s")
         or r.get("timings", {}).get("predicted_per_second"))
        for r in results
        if r.get("http_status", 200) == 200
        and (r.get("log_metrics", {}).get("engine_serve", {}).get("decode_tok_s")
             or r.get("timings", {}).get("predicted_per_second"))
    ]
    summary = {
        "label": args.label,
        "timestamp": time.strftime("%Y-%m-%d %H:%M:%S"),
        "url": base,
        "model": model_id,
        "engine_version": engine_ver,
        "avg_uncached_prefill_tok_s": round(statistics.mean(uncached_prefills), 2) if uncached_prefills else None,
        "avg_decode_tok_s": round(statistics.mean(all_decodes), 2) if all_decodes else None,
        "cases": results,
    }
    out_path = Path(args.out) if args.out else Path(__file__).resolve().parent / "logs" / f"bench_{args.label}_{int(time.time())}.json"
    out_path.parent.mkdir(parents=True, exist_ok=True)
    out_path.write_text(json.dumps(summary, indent=2), encoding="utf-8")
    print("\n=== SUMMARY ===")
    print(f"Label                  : {args.label}")
    print(f"Avg uncached prefill   : {summary['avg_uncached_prefill_tok_s']} tok/s")
    print(f"Avg decode             : {summary['avg_decode_tok_s']} tok/s")
    print(f"Saved JSON             : {out_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

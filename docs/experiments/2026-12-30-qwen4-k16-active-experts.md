# Experiment: Doubling Active Experts on `Qwen4-35B-A3B` (`k=8 → k=16`)

**Date:** 2026-12-30  
**Branch / Binary:** `experiment` → `work/build-experiment-gfx1031/strata.exe` (`73.7 MB`, single-arch `gfx1031`)  
**Status:** Built & verified working; decode/prefill cost & thinking-mode compression measured on 12 GiB RX 6800M (`q4_lite.hpp = 16` stays on `experiment` only; `fork/main` stays `k=8`)

## Why we ran it
Community benchmarks ([`r/LocalLLaMA/1ysbe5z`](https://www.reddit.com/r/LocalLLaMA/comments/1ysbe5z/doubling_active_experts_on_qwen435ba3b_benchmarks/)) reported that doubling `Qwen4-35B-A3B`'s active routed experts from `k=8` to `k=16` with the EMNLP 2026 router norm fix (*"Watch Your Norms"*, `arXiv:2612.13386`):
- Cut output/thinking tokens by **~47%** on coding/SWE-bench tasks at roughly identical (or higher) pass rate.
- Reduced KV-cache pressure for long agentic runs.
- Cost **~19%** decode tok/s on all-VRAM vLLM/SGLang, still winning **~13%** end-to-end wall time.

## Math (EMNLP 2026 router norm fix)
Rescaling naive `k=16` weights by $\alpha = \frac{\sum_{i<16} p_i}{\sum_{i<8} p_i}$ simplifies cleanly because $\sum_{i<16} p_i$ cancels:

$$w_j = \alpha \cdot \frac{p_j}{\sum_{i<16} p_i} = \frac{p_j}{\sum_{i<8} p_i}$$

Top-8 experts retain their exact trained sum-to-1 scale, while experts `8..15` contribute proportionally instead of shrinking the top-8 weights.

## Patch (6 files in `experiment` worktree)
1. `engine/include/strata/core/geometries/q4_lite.hpp`: `g.n_expert_used = 16;` (`geometry_checks.hpp` already permits `1..16`).
2. `engine/include/strata/core/family_layout.hpp`: overrides `qwen4exp.expert_used_count` `8 → 16` at load time when compiled for `16`, so existing `trunk40.gguf` files load unmodified.
3. `engine/src/kernels/cuda/router_top10.cu`: adds `STRATA_TOPK_NORM_BASE` (default `8`; `0` = naive sum-to-1 over all `k`) to both `router_top10_kernel` and `router_top10_fast_kernel`.
4. `engine/src/prefill/kernels.cu`: same `STRATA_TOPK_NORM_BASE` logic in `route_kernel`.
5. `engine/src/core/verify.cpp`: guards `NE == 256` fast-path router with `&& K == 8` so `k=16` cleanly falls back to `router_top10`.
6. `engine/src/kernels/cuda/native_moe.cu`: fixed four runtime `k > 15` guards to `k > 16` (the `static_assert` and 32-bit `hit_mask` already supported `1..16`).

### Build command note
Built via VS BuildTools 18 `vcvars64.bat`, Ninja, TheRock `.rocm-win` `clang++ 24.0.0`, single-arch `-DCMAKE_HIP_ARCHITECTURES=gfx1031`, `-DSTRATA_GEOMETRY=q4_lite`, `-DSTRATA_BUILD_INKLING=OFF`, `-DSTRATA_BUILD_INKLING2=OFF`. First full build: `11m7s`; incremental `native_moe.cu` rebuild: `12s`.

## Results (`UD-Q2_K_XL`, own profile, compact `526 MiB` `Q4_K` MTP)

| Metric | `k=8` (hotfix fork) | `k=16` (`STRATA_TOPK_NORM_BASE=8`) | Delta |
|---|---:|---:|---:|
| VRAM expert slots | `5,113` (`6.16 GiB`) | `4,994` (`6.02 GiB`) | −119 slots |
| Verify window latency (ms) | — | `1:40, 2:44, 3:53, 4:61, 5:68` | — |
| `conv` tok/s (hit / draft acc) | **89.1** (94.2% / 61.2%) | 55.9 (89.3% / 66.2%) | **−37.3%** |
| `struct` tok/s (hit / draft acc) | **138.2** (97.3% / 95.1%) | 95.8 (96.2% / 96.5%) | **−30.7%** |
| `prose` tok/s (hit / draft acc) | **88.8** (96.4% / 54.2%) | 58.2 (94.2% / 51.1%) | **−34.5%** |
| `16K prefill` tok/s (post hit) | **1,552.8** (69.4%) | 753.1 (63.1%) | **−51.5%** |
| `conv` output tokens (`enable_thinking=false`) | `840` | `914` | +8.8% |

## Outcome & Analysis
- **Worked cleanly on first fixed build:** zero crashes, all 5 verify windows captured, coherent outputs, higher draft acceptance on `conv` (`66.2%` vs `61.2%`) and `struct` (`96.5%` vs `95.1%`).
- **Why decode dropped −31% to −37% (vs −19% on all-VRAM vLLM):** on 12 GiB VRAM with ~45–50% offloaded experts, doubling `k` doubled expert lookups (`354K → 744K` on `conv`) and pushed more misses onto RAM/PCIe (`hit 94.2% → 89.3%`).
- **Why 16K prefill dropped −51.5%:** layer-major prefill logged **`1,693 expert groups (1,693 on the FP16 path, 0 fused)`** vs `1,385 (0 on FP16)` on `k=8`.
- **Untested hypothesis (NOW TESTED BELOW — 2026-12-31):** ShareCard benchmarks run with `enable_thinking=false`.

## Follow-up (2026-12-31): Rebuilt with `-DSTRATA_PREFILL_MMQ=ON` + Thinking Suite
Root cause of the `753.1 tok/s` prefill drop was **`STRATA_PREFILL_MMQ:BOOL=OFF`** (`mmq_absent.cpp.obj`) in `work/build-experiment-gfx1031/CMakeCache.txt`! Reconfiguring with `-DSTRATA_PREFILL_MMQ=ON` (`strata_k16_mmq.exe`) restored MMQ prefill and boosted **every** ShareCard metric (`UD-Q2_K_XL`, own profile + native `mtp-rt-q4k` `s6/0.6`):

| Metric | Old `k=16` (`mmq_absent`) | New `k=16` (`MMQ=ON`) | Gain |
|---|---:|---:|---:|
| `conv` tok/s | 55.9 | **63.2** | **+13.1%** |
| `struct` tok/s | 95.8 | **143.7** | **+50.0%** |
| `prose` tok/s | 58.2 | **66.4** | **+14.1%** |
| `16K prefill` tok/s | 753.1 | **1,201.2** | **+59.5%** |

### Thinking / Code-Repair / Planning / Math (`work/bench-experiments/bench_thinking.py`, `enable_thinking=True`, greedy)

| Config | Pass | Total tokens | Total wall | `math_mod` (tok / wall) | `math_combo` (tok / wall) |
|---|---:|---:|---:|---:|---:|
| `k=8` baseline (`hotfix`) | 6/6 | 3,183 | **30.64s** | 909 / 7.70s | 539 / 4.83s |
| **`k=16` (`STRATA_TOPK_NORM_BASE=8`)** | 6/6 | **2,698 (−15.2%)** | 37.66s | **615 / 7.29s** | **343 / 4.30s** |
| `k=16` (`STRATA_TOPK_NORM_BASE=0`, naive) | 6/6 | 3,146 (−1.2%) | 40.84s | 942 / 9.71s | 450 / 5.68s |

- **EMNLP 2026 *"Watch Your Norms"* (`STRATA_TOPK_NORM_BASE=8`) is confirmed on RX 6800M:** naive `k=16` barely moves token count (−1.2%, +33% wall), whereas `norm_base=8` cuts **−15.2% overall** and **−32% to −36% on math** — beating `k=8` **wall-clock** on both math problems (`7.29s` vs `7.70s`, `4.30s` vs `4.83s`). On short code-repair/planning, 2× active experts' CPU-offload hit penalty still keeps `k=8` faster overall (`30.64s` vs `37.66s`).
- **Raw JSONs:** `work/bench-experiments/bench_udq2_k16_mmq_norm8.json`, `work/bench-experiments/think_udq2_{k8_baseline,k16_mmq_norm8,k16_mmq_norm0}.json`.

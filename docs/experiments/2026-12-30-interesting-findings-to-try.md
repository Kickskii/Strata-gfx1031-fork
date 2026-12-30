# Interesting Findings & Ideas to Try Out

## High-value Qwen4 / `gfx1031` follow-ups
1. **Build a compact `Q4_K` MTP drafter from `UD-Q2_K_XL`'s own `mtp-blk40.gguf`:**
   `mtp_qwen4_rt.py` currently converts `blk.40` to **`Q8_0/Q8_0`** (`1,940 MiB` VRAM, costing `−1,185` expert slots on 12 GiB). Adding a `Q4_K` output mode would let `UD-Q2_K_XL` use its own matched drafter at `~526 MiB` VRAM instead of reusing `IQ3_XXS`'s `mtp-rt-blk40`.
2. **Test `k=16` (`work/build-experiment-gfx1031/strata.exe`) on real thinking/agentic prompts:**
   Our 4-workload ShareCard bench used `enable_thinking=false` (so it couldn't show the ~47% output-token reduction claimed in `r/LocalLLaMA/1ysbe5z`). Measure **total task wall-time** + token count + pass rate on real coding/reasoning prompts comparing `k=8` vs `k=16` (`STRATA_TOPK_NORM_BASE=8`) vs naive `k=16` (`STRATA_TOPK_NORM_BASE=0`).
3. **Investigate why `k=16` 16K prefill fell onto FP16 (`1,693/1,693` groups, `−51.5%`):**
   On `k=8`, `1,385` expert groups had `0` on FP16 (`1,552.8 tok/s`); on `k=16`, `1,693/1,693` ran on FP16 (`753.1 tok/s`). If `k=16` proves worthwhile for thinking tasks, fixing that dispatch recovers huge prefill speed.
4. **Profile fragmentation check (`pin by need` ranges):**
   `IQ3_XXS`'s older profile registered `71` pinned ranges on `UD-Q2_K_XL`, while our fresh 6-trace profile hit `4,000–4,222` ranges (still faster on hit rate: `+2.9%` `conv`, `+0.6%` `prose`, `+2.4%` post-16K pp!). Check whether sorting/grouping or expanding the trace corpus (e.g., 15–20 prompts) improves `struct` and `pin by need` overhead.
5. **Sweep `DFlash2` confidence / `spec` if Stage 1/2 are competitive:**
   Default is `--draft-conf 0.45 --spec 8`; check `--draft-conf 0.30..0.60` and `--draft-cap` on RX 6800M (author tuned `0.45` on RTX 3060 12 GiB).
6. **Test Qwen's updated 2026-12-07 MTP draft weights (`Qwen4-35B-A3B-MTP-ptq-e45bb9529f2e.strata`):**
   Flagged in [`Niko1221/Strata#8066`](https://github.com/Niko1221/Strata/issues/8066) (2026-12-09 comment by `aiordanescu`): drops in unchanged on RX 6900 XT with zero extra compute cost and boosts code draft acceptance **`81% → 89%`** (`62.2 → 65.5 tok/s` stock), 2nd-draft acceptance **`0.59 → 0.77`** (`T=3`), and 3rd-draft **`0.42 → 0.71`** (`K=3`). High payoff to test with our `--spec 5/6` setups on both `IQ3_XXS` and `UD-Q2_K_XL`.
7. **Test Titus's zero-LoRA `v2.2` loop adapter (`sliderforthewin/Looped-Qwen4-35B-A3B`, `ckpt_best_alesha_v3.safetensors`) for agentic/code-repair CoT compression:**
   `strata.exe` (`0.1.96-rdna2-hotfix`) already compiles `STRATA_WITH_LOOP` (`--loop-adapter`, `--loop-passes`, `--loop-coda`, `--loop-cd-omega` via `engine/src/kernels/cuda/loop_adapter.cu`). Per the author's Dec 7 controlled 5-arm scorecard (`4,305` rollouts, `eval_v22/SCORECARD_QWEN4_35B.md`), `T=3` ties stock `xhigh` on overall accuracy (`82.57%` vs `81.98%`, `p = 0.795`) — **not** a general accuracy win — but cuts thinking tokens by **−48.9%** on `agentic_state_planner` (`2,704 → 1,381`) and **−45.8%** on `humanevalfix_think` (`549 → 298`). Before running, verify `loop_adapter.cu` matches `v2.2` (`mixer_source: "core_exit"`, `s_hat_mode: "rms_match"`, `delta_rms_match: true`, `lora_rank: 0`) and check whether MTP stays active under `--loop-adapter` (upstream drops it unless ported). Skip for open-ended math/comp coding (`AIME`, `LiveCodeBench v6`), where mean tokens stay flat at ~`1.8×` per-token cost.

## Ideas noted from `arcosianIzeHakai/RDNA2-AgenticMemory.cpp` audit
Audited `d85ed81d` (Windows-native HIP fork of `llama.cpp` / `BeeLlama.cpp`, ROCm 10.2, `gfx1030`, targeting dense 9B models like `Qwen3.8-9B Q8_0`: `54 tok/s` decode / `962 tok/s` prefill on RX 6800 XT). Not drop-in for Strata, but three clean design ideas worth remembering:
- **16 MiB Windows executable stack (`203ed47d`):** bumped stack reserve from `1 MiB → 16 MiB` to prevent crashes on 24K–64K pasted prompts — keep in mind if Strata ever hits a stack overflow on huge inputs.
- **MoE small-batch crossover sweep (`f7a2c8e6`):** fixed `llama.cpp` switching `MMVQ → MMQ` too early at `n=8` (`1.86×–2.93×` faster on `Q8_0`/`Q4_0`/`IQ4_XS` MoE). Worth sweeping Strata's own `small_iq3` cutoff (`cap_entries <= 10` for `IQ3_XXS`, `<= 20` for `IQ3_S` in `iq_kernels.cu:10224`) and `STRATA_EXPDEC_MINB` on RX 6800M.
- **Authenticated SSD prefix restore (`2,860 MB/s`, `89.4%` of raw SSD):** uses Windows CNG SHA-256 + chunked immutable blocks + dedicated idle-time export controller (`server_rolling_capture_controller`). Good reference if we ever optimize Strata's `--conversation-spill-persist`.

## Ideas noted from `s1mply-parad0x1cal/llama-cpp-navi21-optimizations` (`r/LocalLLM/1ycw2jv`)
MIT-licensed 14-patch RDNA2 (`gfx1030`) `llama.cpp` stack (ROCm 7.2, RX 6900 XT; `27B UD-IQ3_XXS` `draft-mtp` decode `43.7 → 56.9 tok/s`, `pp=8` `+52.5%`, VRAM `−309 to −752 MiB`). Not drop-in, but concrete profiling & kernel ideas to check against Strata (`gfx1031`, **40 CUs / 20 WGPs**):
- **HSACO private-scratch register-spill audit:** `llama.cpp` had **45.5% (3,470 / 7,632)** of kernels spilling to private scratch (`273` FA, `1,299` MMQ). Audit our `strata.exe` `gfx1031` fatbin for register spills.
- **WGP vs CU count (`multiProcessorCount`):** On RDNA2, HIP reports WGPs (`40` on 6900 XT, **`20` on RX 6800M**) instead of physical CUs (`80` / **`40`**). Verify none of Strata's `gfx103x` launch/tile guards (`J=32` vs `J=64`, grid sizing) treat `multiProcessorCount` as CU count.
- **Bit-parallel IQ2/IQ3 sign unpack (`v_xad_u32` + `v_perm_b32`) & LDS-staged quantized KV + `v_dot8_u32_u4`:** Zero FP16 KV staging cut FA active time **−32.2%** at 16K ctx for 4-bit KV; compare against Strata's `iq_kernels.cu` and `nvfp4`/`int8` attention kernels.
- **GDN / `SSM_CONV` fusions + inline `Q8_1` epilogues** inside `RMSNorm`/`GLU`: cut `quantize_q8_1` decode dispatches **−75.2%** and AQL gaps **−34.6%** — check what's left unfused on `Qwen4-35B-A3B`.
- **Negative results (skip these):** non-temporal MALL weight loads (`−10% to −22%` decode), Gate+Up fusion above `B=1` (`−30% to −37%` at `pp=8`), and `v_dot8` inside MMVQ/MMQ (`−13% to −17.5%` at `pp=16..32` — same 1 op/cycle SIMD32 rate as `v_dot4` on RDNA2; only wins in long KV tiles).

## Paused / Later
- **`NemoChonk-Nano-95B-A7B-IQ2_XXS`** on `NoTensorStrata`: report `moe_router: device kernel image is invalid` on native `gfx1031` to `fgroo` alongside the 6 `qwen4` Windows bugs. **Caution:** avoid relying on `HSA_OVERRIDE_GFX_VERSION=10.3.0` on `gfx1031` — per `r/LocalLLM/1vpz336` (RX 6700 XT, TheRock ROCm 7.14), spoofing `10.3.0` broke Flash Attention, silently pushed `top_k` onto CPU, and caused random crashes; prefer native `gfx1031` kernel builds.

# Experiment: Titus `v2.2` Zero-LoRA Loop (`ckpt_best_alesha_v3.safetensors`)

**Date:** 2026-12-31  
**Branch / Binary:** `experiment` → `work/build-experiment-gfx1031/strata_loop_iq3_k8.exe` (`89.8 MB`, `k=8` + `STRATA_PREFILL_MMQ=ON` + full `v2.2` `loop_adapter.cu` port + `STRATA_SMALL_IQ3_*`)  
**Status:** **✅ FIXED, GUARDED IN SOURCE & MERGED TO `fork/main` (`1497df055`)** (6/6 at both `T=2` and `T=3`, full RDNA2 fast path + MTP + `STRATA_PF_NOWIDEN=1`)

## Why we ran it
To test `sliderforthewin/Looped-Qwen4-35B-A3B` (`v2.2`, `ckpt_best_alesha_v3.safetensors`, `51,253,688` B, SHA-256 `81018c42c6306985eb6dbe535affc3f3954b86e3c8c95ea44101acef05478130`, 46 F32 tensors, zero NaNs/Infs) on `UD-Q2_K_XL` (own profile) using `work/bench-experiments/bench_thinking.py` (6 deterministic `enable_thinking=True` problems: 2 Python code-repair, 2 agentic planning, 2 math). Per the author's Dec 7 controlled scorecard (`4,305` rollouts), `T=3` ties stock accuracy overall (`82.57%` vs `81.98%`) while cutting thinking tokens **−46% to −49%** on planning and code repair.

## Fixes applied to `engine/src/kernels/cuda/loop_adapter.cu`
1. **Sparse `alesha-v3` mixers:** skip absent `core_steps.{i}.mixer.*` entries (fail only if `n_mixers == 0`) and return early in `loop_cross_pass_mixer` when `!mx.norm_w`.
2. **Native nested `"loop_config"` JSON parsing:** reads `core_start`, `core_end`, `coda_lora_layers`, `t_max`, `lora_alpha`, `per_pass_conditioning`, `mode`, `s_hat_mode`, and `delta_rms_match` directly from `ckpt_best_alesha_v3.json` (no flat sidecar needed).
3. **Exact `v2.2` RMS-matched mixer math** (ported from `aiordanescu/Strata`'s `q4_loop.cu:250-279, 754-785`):
   - `s_hat_rms`: `sh = s_hat_rms ? rb / rms(ns) : rb`
   - `delta_rms`: `ds = delta_rms ? rb / rms(d) : 1` (`v22_proj_b_kernel` + `v22_stream_combine_kernel<ENTRY>`)
   - Folds `std::tanh` onto `g_mix`, `gamma`, and `dkappa` when `delta_rms` is true.
4. **Launcher bypass:** `work/bench-experiments/run_server_with_loop.py` passes `--loop-adapter` and `--loop-passes` through `serve.server`.

## Results (`bench_thinking.py`, 6 deterministic `enable_thinking=True` problems)

| Run | Pass | Tokens | Wall | Decode tok/s | Notes |
|---|---:|---:|---:|---:|---|
| Unlooped `k=8` (`hotfix`, `mtp-rt-q4k` `s6/0.6`) | **6/6** | 3,183 | **30.64s** | ~104 | Baseline |
| Before fix: `T=2` (`DEFAULTS=0`, no MTP) | 0/6 | 24,576 | 197.72s | — | Repetition collapse (missing `v2.2` math) |
| Before fix: `T=2/3` (`DEFAULTS=1` + MTP) | 503 | 0 | — | — | `non-finite logits (#879)` at pos 169/172 |
| **After fix: `T=2` (`DEFAULTS=0`, `--spec 6` suffix)** | 5/6 | 3,147 | 75.99s | 42.9–48.6 | Native nested JSON; `fix_lru` minor miss |
| **After fix: `T=3` (`DEFAULTS=0`, `--spec 6` suffix)** | **6/6** | 3,294 | 101.80s | 32.3–41.9 | Zero collapse, all 6 pass |
| **After fix: `T=2` (`DEFAULTS=1, FAST=1, pf_tiles_off` + MTP `s6/0.6`)** | **6/6** | **2,856** | **47.39s** | **57.7–79.6** | **+60% faster than clean; 1.55× unlooped** |
| **After fix: `T=3` (`DEFAULTS=1, FAST=1, pf_tiles_off` + MTP `s6/0.6`)** | **6/6** | 3,191 | **67.75s** | **49.0–58.6** | **+50% faster than clean; 2.21× unlooped** |
| **`main-phase1`: `T=2` (`DEFAULTS=1, FAST=1, NOWIDEN=1` + `PAL_DISABLE_SDMA=1` + MTP `s6/0.6`)** | **6/6** | **2,991** | **38.26s** | **72.7–98.3** | **`!loop_on` source guard eliminates `#879` with zero env workarounds!** |

## `#879` Non-Finite Logits Bisection (under `STRATA_GFX103_DEFAULTS=1`)
Isolated on the `T=173` `fix_lru` prompt (all 5 groups passed on a short `17*23` prompt, pointing to the `T >= 128` prefill path):
- **Not the culprit:** `FAST_DEFAULTS`, `VERIFY_ASYNC_LAUNCH`, `MTP`, `DENSE_I8`, `HC_Q8`, `GR/GDN`, `EXP/EXPDEC`, `STRATA_PREFILL_MMQ`, `PF_SIDE_STREAM`, `PF_DIRECT`, `PF_IQ2S/IQ3`, `PF_NL`.
- **Exact single culprit flag:** **`STRATA_PF_NOWIDEN=1`**!
  - `STRATA_PF_Q4_WIDE=0`: FAIL (`#879` at pos 169)
  - `STRATA_PF_Q2=0`: FAIL (`#879` at pos 169)
  - `STRATA_PF_Q51=0`: FAIL (`#879` at pos 169)
  - **`STRATA_PF_NOWIDEN=0`: PASS!** (zero non-finite logits; also confirmed with **`DEFAULTS=1, FAST=1, VERIFY_ASYNC_LAUNCH=0, MTP s6/0.6`**: `PASS`, `128 tok`, `51.9 tok/s`, leaving `PF_IQ2S`, `PF_IQ3`, `PF_NL`, `PF_Q4_WIDE`, `PF_Q2`, `PF_Q51`, `PREFILL_MMQ`, `DENSE_I8`, `HC_Q8`, and `EXPDEC` all ON!)
- **Code fix (merged in `fork/main` `1497df055`):** `prefill.cpp:6979/7573` already guarded `bo16` with `!loop_on`, whereas `prefill.cpp:6885/6897/6902` (`qkv16`/`z16`) did **not**. Added `#ifdef STRATA_WITH_LOOP const bool allow_nowiden = pf_nowiden() && !loop_on; #else const bool allow_nowiden = pf_nowiden(); #endif` and verified **`6/6 | 2,991 tok | 38.26s` (`72.7–98.3 tok/s`)** with `STRATA_PF_NOWIDEN=1` explicitly enabled (`think_mp1_v22_nowiden1.json`).

## Raw Artifacts
- `work/bench-experiments/think_udq2_v22fix_{clean_t2,clean_t3,fast_mtp_t2,fast_mtp_t3}.json`
- `work/bench-experiments/think_udq2_loop_{t2,t3,v22_clean_t2}.json` (pre-fix baseline)
- `work/bench-experiments/think_mp1_v22_nowiden1.json` (`fork/main` `1497df055` `!loop_on` source fix proof)

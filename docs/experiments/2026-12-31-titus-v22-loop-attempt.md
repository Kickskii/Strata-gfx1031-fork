# Experiment: Titus `v2.2` Zero-LoRA Loop (`ckpt_best_alesha_v3.safetensors`)

**Date:** 2026-12-31  
**Branch / Binary:** `experiment` → `work/build-experiment-gfx1031/strata_loop_k8.exe` (`89.8 MB`, `k=8` + `STRATA_PREFILL_MMQ=ON` + sparse `alesha-v3` patch)  
**Status:** Blocked on `0.1.96` `loop_adapter.cu` math mismatch (needs `v2.2` `delta_rms_match` / `mixer_source` port from `aiordanescu/Strata`'s `q4_loop.cu`)

## Why we ran it
To test `sliderforthewin/Looped-Qwen4-35B-A3B` (`v2.2`, `ckpt_best_alesha_v3.safetensors`, `51,253,688` B, SHA-256 `81018c42c6306985eb6dbe535affc3f3954b86e3c8c95ea44101acef05478130`, 46 F32 tensors, zero NaNs/Infs) on `UD-Q2_K_XL` (own profile) using `work/bench-experiments/bench_thinking.py` (6 deterministic `enable_thinking=True` problems: 2 Python code-repair, 2 agentic planning, 2 math). Per the author's Dec 7 controlled scorecard (`4,305` rollouts), `T=3` ties stock accuracy overall (`82.57%` vs `81.98%`) but cuts thinking tokens **−46% to −49%** on planning and code repair.

## Issues found & isolated (step by step)
1. **Sparse mixers in `v2.2`:** `ckpt_best_alesha_v3.safetensors` only stores the 4 active mixers (`core_steps.{3,7,11,15}.mixer.*`, layers `15/19/23/27`), whereas `0.1.96`'s `loop_adapter.cu:1080` required all 16.
   - **Fixed** in `engine/src/kernels/cuda/loop_adapter.cu` (+11/−2 lines): skip absent `core_steps.{i}.mixer.*` entries (fail only if `n_mixers == 0`) and return early in `loop_cross_pass_mixer` when `!mx.norm_w`.
2. **`serve.server` strips loop flags:** `serve.server` silently drops `--loop-adapter` and `--loop-passes` unless `qwen4_loop` is in the run config (confirmed in `task-12875`, which ran unlooped `strata_loop_k8.exe` at `6/6 | 2,861–2,923 tok | 27.79–28.29s`).
   - **Fixed** with `work/bench-experiments/run_server_with_loop.py`.
3. **Nested JSON sidecar:** `ckpt_best_alesha_v3.json` nests `core_start: 12, core_end: 28, coda_lora_layers: 0` under `"loop_config"`, so `loop_adapter.cu` fell back to Qwen3.8-Flash-Next's `core=[16,32) coda=8` and immediately hit `NaN` at position 169.
   - **Fixed** with flat sidecar `C:\Strata-local\loop\v22_flat.json` → log confirmed `loop adapter loaded (T=2/3 core=[12,28) coda=0 hooks=0 mode=gated_workspace cd_omega=0.000 vheads=tiled)`.
4. **`STRATA_GFX103_DEFAULTS=1` + MTP → instant `non-finite logits (#879)`:** Even with `core=[12,28) coda=0`, both `T=2` and `T=3` hit `non-finite logits (#879)` at position 169 (prompt window) and position 172 (batched path).
5. **Clean env (`STRATA_GFX103_DEFAULTS=0`, `--spec 0`, no MTP) → zero NaNs, but `0/6` repetition collapse:**

| Run | Pass | Tokens | Wall | Failure mode |
|---|---:|---:|---:|---|
| Unlooped `k=8` (`hotfix`, `mtp-rt-q4k` `s6/0.6`) | **6/6** | 3,183 | 30.64s | — |
| Unlooped `strata_loop_k8.exe` (`task-12875` stripped) | **6/6** | 2,861–2,923 | **27.79–28.29s** | — |
| `T=2` (`STRATA_GFX103_DEFAULTS=1` + MTP) | 503 | 0 | — | `non-finite logits (#879)` at pos 169/172 |
| `T=3` (`STRATA_GFX103_DEFAULTS=1` + MTP) | 503 | 0 | — | `non-finite logits (#879)` at pos 169/172 |
| **`T=2` (`STRATA_GFX103_DEFAULTS=0`, no MTP)** | **0/6** | 24,576 (`4,096 × 6`) | 197.72s | Starts coherently, then collapses into repetition loops (`118–134 tok/s` via suffix drafting!) |

## Root Cause & Next Step
- `0.1.96`'s `loop_adapter.cu` (`mixer_combine_kernel`) computes `R_out = x + dk_eff * x + g_eff * delta` without `v2.2`'s **`delta_rms_match: true`** (and `mixer_source: "core_exit"` / `s_hat_mode` handling), and also hits `#879` NaN under `STRATA_GFX103_DEFAULTS=1` + MTP.
- That matches why [`Niko1221/Strata#8066`](https://github.com/Niko1221/Strata/issues/8066) implemented a dedicated `alesha-v3` loader (`q4_loop.{hpp,cu}` on `aiordanescu/Strata` branch `qwen4-titus-loop`).
- **Next step to revisit later:** port `v2.2`'s exact `alesha-v3` RMS-matched mixer formula from `aiordanescu/Strata` (`qwen4-titus-loop`, `c7308e59`) and verify `T=1` parity + greedy `T=2/3` outputs against stock before benchmarking again.
- **Raw JSONs:** `work/bench-experiments/think_udq2_loop_{t2,t3,v22_clean_t2}.json`.

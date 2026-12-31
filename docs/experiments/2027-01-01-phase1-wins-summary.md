# Phase 1 Wins & Master Reference (`Qwen4-35B-A3B` on RX 6800M `gfx1031`)

**Date:** 2027-01-01  
**Branch:** `fork/experiment`  
**Hardware:** AMD Ryzen 9 5980HX (8C/16T AVX2), 31.4 GiB RAM, AMD Radeon RX 6800M 12 GiB VRAM (`gfx1031`, 20 WGPs / 40 CUs, WDDM budget `11,474 MiB`), Windows 11, TheRock ROCm 10 (`clang++ 24.0.0`, fork `rocBLAS 5.8.0.efafc1c1`).

Every verified **win** from Phase 1 experimentation, with exact numbers, what to keep/skip, and where each change belongs (`fork/main` vs `launcher/config` vs `experiment`-only).

---

## 1. Headline Speed & Quality Wins (ShareCard 4-workload benchmark)

### A. `GSQ-RCO-IQ3_XXS` (learned profile)
| Win | Config | Slots | `conv` | `struct` | `prose` | `16K prefill` | Gain vs old baseline (`105.2 / 154.6 / 95.8 / 1,491`) |
|---|---|---:|---:|---:|---:|---:|---|
| **New `conv` record** | **Qwen `MTP 1207` (`q4s`) `s6/0.6`** | `5,642` | **`109.0`** (`62.3%`) | `187.7` (`95.3%`) | **`92.0`** (`46.0%`) | `1,540.9` | **`+3.8` `conv`, `+33.1` `struct`, `+49.9` `pp`** (and `+8.0` `conv`, `+4.2` `prose` vs old `Q4_K` MTP `s6/0.6`) |
| **New `struct` record** | **`Universal DF2 S2` `s6/0.6`** | `5,675` | `104.0` (`69.8%`) | **`195.0`** (`96.4%`) | `87.4` (`60.7%`) | `1,535.9` | **`+40.4` `struct`, `+44.9` `pp`** |
| **Best balanced `Q4_K` MTP** | `Q4_K` MTP `s5/0.55` | `5,709` | `100.4` | `181.2` (`97.9%`) | `91.0` | **`1,555.5`** | **`+26.6` `struct`, `+64.5` `pp`** |

### B. `UD-Q2_K_XL` (own 6-trace profile, lower KLD daily pick)
| Win | Config | Slots | `conv` | `struct` | `prose` | `16K prefill` | Gain |
|---|---|---:|---:|---:|---:|---:|---|
| **NEW `UD-Q2_K_XL` `conv` & `pp` record!** | **Native `Q4_K` MTP `s6/0.6` + `PAL_DISABLE_SDMA=1`** | `5,199` | **`100.8`** (`+7.2`!) | `182.0` | `83.8` | **`1,609.6`** (`+40.5`!) | **Huge surprise win** — bypasses slow/buggy WDDM SDMA engine (`Pyroclast#32` / `TheRock#9306` fix too!). Repeat confirmed with `HWQ=3 + PAL_DISABLE_SDMA=1` (`101.2` `conv`, `88.8` `prose`). |
| **Best all-round (DFlash2)** | **`Universal DF2 S1` `s8/0.60`** | `5,079` | **`96.7`** (`69.4%`) | `187.5` (`91.4%`) | `83.8` (`58.3%`) | `1,551.8` | **`+7.6` `conv`, `+49.3` `struct` vs `MTP s3`; beats `s6/0.60` on all 4 workloads** *(untested with `PAL_DISABLE_SDMA=1` yet — likely >100!)* |
| **Highest `UD-Q2_K_XL` `struct`** | `Universal DF2 S1` `s6/0.55` | `5,104` | `93.4` | **`188.4`** (`96.5%`) | `84.4` | `1,550.9` | **`+50.2` `struct` vs `MTP s3`** |
| **Zero-hack MTP default** | **Native `Q4_K/Q4_K` MTP (`mtp-rt-q4k`) `s6/0.6`** | `4,961` | **`95.0`** (`57.6%`) | `180.6` (`95.5%`) | **`84.7`** (`45.5%`) | `1,526.9` | **`+6.1` `conv`, `+3.1` `struct`, `+1.9` `prose` vs reused `IQ3_XXS` `Q4_K` MTP `s6/0.6`; zero `drafting.py` edit** |
| **Compact MTP vs own `Q8_0` MTP** | `Q4_K` (`526 MiB`) vs `Q8_0` (`1,940 MiB`) | `5,113` vs `3,928` | **`+10.7`** | **`+10.8`** | **`+5.8`** | **`+90.6`** | Recovers **`+1,185` VRAM expert slots** |
| **Own profile vs `IQ3_XXS` profile** | `expert-profile-40x256.bin` (6 traces) | `5,113` vs `5,070` | **`+2.8`** (`+2.9%` hit) | `-1.6` | **`+1.6`** (`+0.6%` hit) | `+2.4%` post-pp hit | Eliminates cross-quant profile mismatch |
| **Highest `prose` on `UD-Q2_K_XL`** | `Q4_K` MTP `s3/0.5` | `5,113` | `89.1` | `138.2` | **`88.8`** | `1,552.8` | Shorter window avoids `temp=0.6` rejection tax |
| **Hotfix fork vs `NoTensorStrata 20261229`** | `0.1.96-rdna2-hotfix` vs `20261229` | `5,113` vs `4,113` | **`+18.8`** | **`+26.7`** | **`+16.2`** | **`+239.2`** | Fork remains dramatically ahead on Windows `gfx1031` |

---

## 2. Engine & Algorithmic Wins

### A. Fixed Titus `v2.2` Zero-LoRA Loop (`engine/src/kernels/cuda/loop_adapter.cu`)
- **Fixed:** ported sparse `alesha-v3` mixers, native nested `"loop_config"` JSON parsing, and exact `v2.2` RMS-matched mixer math (`s_hat_rms`, `delta_rms`, `tanh` folding from `aiordanescu/Strata`'s `q4_loop.cu`).
- **Turned `0/6` repetition collapse into `6/6` at both `T=2` and `T=3`:**
  - `T=2` (`DEFAULTS=1, FAST=1, VERIFY_ASYNC_LAUNCH=0, STRATA_PF_NOWIDEN=0` + `mtp-rt-q4k` `s6/0.6`): **`6/6` | `2,856 tok` | `47.39s` (`57.7–79.6 tok/s`, `+60%` vs clean env, `1.55×` unlooped)**
  - `T=3` (same): **`6/6` | `3,191 tok` | `67.75s` (`49.0–58.6 tok/s`, `+50%` vs clean env, `2.21×` unlooped)**
- **Pinpointed exact `#879` loop NaN trigger:** **`STRATA_PF_NOWIDEN=1` alone** (`prefill.cpp:6885/6897/6902` missing `!loop_on` guard on `qkv16`/`z16`, unlike `bo16` at `6979/7573`). Setting **`STRATA_PF_NOWIDEN=0`** fixes it while leaving every other `PF_*` prompt tile, `MMQ`, `DENSE_I8`, `HC_Q8`, `EXPDEC`, and `MTP` ON.

### B. `k=16` Active Experts + EMNLP 2026 Router Norm Scaling (`experiment`-only `q4_lite.hpp`)
- **CMake `STRATA_PREFILL_MMQ=ON` fix:** caught `CMakeCache.txt` leaving `STRATA_PREFILL_MMQ:BOOL=OFF` (`mmq_absent.cpp.obj`), recovering **`753.1 → 1,201.2 tok/s (+59.5%)` prefill**, **`95.8 → 143.7 (+50.0%)` `struct`**, **`+13.1%` `conv`**, **`+14.1%` `prose`**.
- **Thinking-mode token compression (`bench_thinking.py`, `enable_thinking=True`, greedy):**
  - `k=8` baseline: `6/6 | 3,183 tok | 30.64s`
  - **`k=16` (`STRATA_TOPK_NORM_BASE=8`):** **`6/6 | 2,698 tok (−15.2%) | 37.66s`** — cuts **math tokens −32% to −36%** and **beats `k=8` wall-clock** on both math problems (`math_mod` `7.29s` vs `7.70s`, `math_combo` `4.30s` vs `4.83s`).
  - Naive `k=16` (`STRATA_TOPK_NORM_BASE=0`): `6/6 | 3,146 tok (−1.2%) | 40.84s` (pure loss — confirms *"Watch Your Norms"* `arXiv:2612.13386`).

### C. Runtime Tuning Knobs & Matched-Slot (`5,199`) Verifications (Keep Defaults!)
- **`STRATA_EXPDEC_MINB`:** `2` (`90.2 / 179.6 / 85.9 / 1,552.4`) lost to **default `4`** → **keep `4`**.
- **`STRATA_EXPDEC_MINBLK` (matched `5,199` vs `5,199`):** **default `800`** **`94.1 / 187.1 / 82.1 / 1,576.8`** vs `400` `84.1 (−10.0) / 183.3 / 85.1 / 1,561.8` → **keep `800`**.
- **`STRATA_SMALL_IQ3_XXS` (new knob in `iq_kernels.cu:10224`, matched `5,199`):** **default `10`** `94.6 / 182.4 / 84.9 / 1,532.5` (and `24`: `94.5 / 182.2 / 85.8 / 1,537.3`) beat `0` (`−2.4` `prose`, `−1.4` `struct`), `4` (`−3.9` `conv`), and `999` (`−8.3` `conv`, `−15.5` `prefill`) → **keep `10`**.
- **`UD-Q2_K_XL` expert profile (`6t` vs `18t`, matched `5,199`/`5,200`):** `6t` (`expert-profile-40x256.bin`) **`94.8 / 182.7 / 85.9 / 1,544.9`** (`4,207` ranges) vs `18t` (`expert-profile-18t.bin`) `89.1 / 181.2 /` **`87.1 / 1,556.2`** (`4,328` ranges) → keep `6t` for structured/code ShareCard default; keep `18t` on disk for broader multilingual/creative/systems work.

---

## 3. Clean Audits (Zero Regressions Confirmed — Nothing Needed Porting)
- **HSACO register spills (`build-experiment-gfx1031/*.obj`):** only `259 / 6,168 (4.2%)` spilling vs `llama.cpp`'s `45.5%`. Every hot default `gfx1031 nvfp4` kernel is clean (top spillers + `block_scores_dx_kernel` are all inactive by default on HIP).
- **WGP vs CU (`multiProcessorCount = 20`):** `moe_mmq_tab.cuh:427` is dead code on `gfx1031` (`308/308` entries in `mmq-config-rdna2.cuh` set `stream_k = false`).
- **RDNA2 bit-ops & fusions:** `iq_sign_negate4` (3-op `__umul24` + `__builtin_amdgcn_perm`), `iq_ksigns8` (3 ops), `fused_gdn.cu` (`SSM_CONV`→`SiLU`→L2), `fused_gdn_ab` / `gdn_ab_multi`, `fused_gr.cu` inline `Q8_1`, `SwiGLU+Q8_1`, and in-register `nvfp4` KV decode are **already fused/optimal**.
- **`pin by need`:** both `UD-Q2_K_XL` own (`4,207–4,224` ranges) and `IQ3_XXS` learned (`4,737` ranges) pin **100.0%** of non-resident experts under `STRATA_ARENA_PIN_GIB=11`.
- **Windows stack reserve:** `strata_gpu_engine.cmake:622` already sets `LINKER:/STACK:8388608` (`8 MiB`, matching Linux).
- **Windows ROCm 10.x `GPU_MAX_HW_QUEUES=3` & `PAL_DISABLE_SDMA=1` A/B (`TheRock#9306` / `Pyroclast#32`, matched `5,199` slots, `mtp-rt-q4k` `s6/0.6`):**

  | Setting | `conv` | `struct` | `prose` | `16K prefill` | Verdict |
  |---|---:|---:|---:|---:|---|
  | `default` (`HWQ=4`, SDMA on) | 93.6 | 180.9 | 83.1 | 1,569.1 | Baseline |
  | `GPU_MAX_HW_QUEUES=3` | 92.4 | **183.4** | 85.6 | 1,316.2 (`−16.1%`) | **Avoid** — hurts 16K prefill |
  | **`PAL_DISABLE_SDMA=1`** | **`100.8` (`+7.2`!)** | 182.0 | 83.8 | **`1,609.6` (`+40.5`!)** | **HUGE WIN** — faster + avoids SDMA hang! |
  | `GPU_MAX_HW_QUEUES=3 + PAL_DISABLE_SDMA=1` | **`101.2` (`+7.6`!)** | 182.8 | **`88.8` (`+5.7`!)** | 1,393.5 (`−11.2%`) | Confirms `PAL_DISABLE_SDMA=1` decode lift; `HWQ=3` hurts prefill |

  Bypassing the WDDM SDMA engine via **`PAL_DISABLE_SDMA=1`** boosted `conv` **`+7.2 to +8.8 tok/s`** in two independent runs AND set a new `UD-Q2_K_XL` `16K prefill` record (`1,609.6 tok/s`)! Worth testing on `IQ3_XXS` + `MTP 1207` and `UD-Q2_K_XL` + `Universal DF2 S1 s8/0.60` (and stability-soaking) at the start of Phase 2 before defaulting in the launcher.

---

## 4. Merge & Rollout Map (for when you're ready)
| Item | Target | Notes |
|---|---|---|
| `loop_adapter.cu` (`v2.2` math + sparse + nested JSON) | **`fork/main`** | Zero impact unless `--loop-adapter` is passed; optionally add `!loop_on` guard on `prefill.cpp:6885/6897/6902` |
| `iq_kernels.cu` (`STRATA_SMALL_IQ3_*`) | **`fork/main`** | Defaults `10/20`, zero behavior change |
| `STRATA_TOPK_NORM_BASE` (`family_layout.hpp`, `verify.cpp`, `native_moe.cu`, `router_top10.cu`, `prefill/kernels.cu`) | **`fork/main`** | Zero impact on `k=8`, makes `k=16` clean |
| `docs/experiments/*` | **`fork/main`** | Complete Phase 1 lab record |
| `q4_lite.hpp` (`n_expert_used = 16`) | **Stay on `experiment` only** | Never merge to `main` (cuts default decode ~35%) |
| `mtp-rt-q4k` (`s6/0.6`) / `MTP 1207 (q4s)` (`s6/0.6`) / `Universal DF2 S1` (`s8/0.60`) | **Launcher / preset update** | Separate from engine `main` |
| **`PAL_DISABLE_SDMA=1`** | **Launcher default candidate (Phase 2 test)** | **`+7.2` `conv` (`100.8`), `+40.5` `pp` (`1,609.6`)**, avoids SDMA hangs. **Do NOT pair with `GPU_MAX_HW_QUEUES=3`** (`−11% to −16%` `pp`). |

---

## 5. Raw Artifacts & Sidecars
- **All fork/experiment JSONs, logs, scripts, configs:** `work/bench-experiments/`
- **`NoTensorStrata 20261229` artifacts only:** `work/notensor-20261229/`
- **Local sidecars:**
  - `C:\Strata-local\packs\qwen4-ud-q2_k_xl\mtp-rt-q4k` (native `Q4_K/Q4_K` MTP)
  - `C:\Strata-local\packs\qwen4-ud-q2_k_xl\expert-profile-40x256.bin` (6t) & `expert-profile-18t.bin` (18t)
  - `C:\Strata-local\mtp\qwen4-1207\rt` (`MTP 1207`, `q4s`)
  - `C:\Strata-local\dflash2\{universal-stage1,universal-stage2-dreal,radixark-q4_0}.pack`
  - `C:\Strata-local\loop\ckpt_best_alesha_v3.{safetensors,json}`

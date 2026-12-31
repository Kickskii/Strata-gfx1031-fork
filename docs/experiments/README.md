# Experiments Index (`experiment` worktree)

Branch: `fork/main` (`1497df055`, **Phase 1 merged 2027-01-01**, `k=8` default) · Research branch: `fork/experiment` (`736e701a9`, `k=16` preserved).  
Hardware: AMD Ryzen 9 5980HX (8C/16T AVX2), 31.4 GiB RAM, AMD Radeon RX 6800M 12 GiB VRAM (`gfx1031`, WDDM budget 11,474 MiB), Windows 11, TheRock ROCm 10 (fork `rocBLAS 5.8.0.efafc1c1` / NoTensorStrata `rocBLAS 5.10.0.cd3e9b1-dirty`).

## Scoreboard (`Qwen4-35B-A3B`, 4-workload ShareCard benchmark)

| Model / Experiment | Engine | Drafter (`VRAM`) | Profile | Slots (`VRAM`) | `conv` | `struct` | `prose` | `16K prefill` |
|---|---|---|---|---|---:|---:|---:|---:|
| `GSQ-RCO-IQ3_XXS` (baseline) | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | `IQ3_XXS` learned | `5,827` | **105.2** | 154.6 | **95.8** | 1,491 |
| `GSQ-RCO-IQ3_XXS` + `Q4_K` MTP `s5/0.55` | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | `IQ3_XXS` learned | `5,709` (`6.26 GiB`) | 100.4 | 181.2 | 91.0 | **1,555.5** |
| `GSQ-RCO-IQ3_XXS` + `Q4_K` MTP `s6/0.6` | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | `IQ3_XXS` learned | `5,652` (`6.20 GiB`) | 101.0 | 188.6 | 87.8 | 1,535.7 |
| `GSQ-RCO-IQ3_XXS` + `RadixArk` DF2 `s6/0.6` | `0.1.96-rdna2-hotfix` | `DFlash2` (`511 MiB`) | `IQ3_XXS` learned | `5,622` (`6.16 GiB`) | 94.1 | 185.7 | 87.2 | 1,537.3 |
| `GSQ-RCO-IQ3_XXS` + `Universal` DF2 S1 `s6/0.6` | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | `IQ3_XXS` learned | `5,676` (`6.22 GiB`) | 94.1 | 192.7 | 86.6 | 1,533.8 |
| `GSQ-RCO-IQ3_XXS` + `Universal` DF2 S2 `s5/0.55` | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | `IQ3_XXS` learned | `5,615` (`6.16 GiB`) | 101.9 | 179.3 | 88.1 | 1,542.5 |
| **`GSQ-RCO-IQ3_XXS` + `Universal` DF2 S2 `s6/0.6`** | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | `IQ3_XXS` learned | `5,675` (`6.22 GiB`) | 104.0 | **195.0** | 87.4 | 1,535.9 |
| **`GSQ-RCO-IQ3_XXS` + MTP 1207 (`q4s`) `s6/0.6`** | `0.1.96-rdna2-hotfix` | `MTP 1207` (`q4s`) | `IQ3_XXS` learned | `5,642` (`6.19 GiB`) | **109.0** | 187.7 | 92.0 | 1,540.9 |
| `UD-Q2_K_XL` + `IQ3_XXS` sidecars | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | `IQ3_XXS` | `5,070` (`6.12 GiB`) | 86.3 | 139.8 | 87.2 | **1,557.6** |
| `UD-Q2_K_XL` (pure, own sidecars) | `0.1.96-rdna2-hotfix` | `Q8_0` MTP (`1,940 MiB`) | Own (6 traces) | `3,928` (`4.73 GiB`) | 78.4 | 127.4 | 83.0 | 1,462.2 |
| `UD-Q2_K_XL` (own profile + compact MTP) | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | Own (6 traces) | `5,113` (`6.16 GiB`) | 89.1 | 138.2 | 88.8 | 1,552.8 |
| `UD-Q2_K_XL` (`k=16`, `norm_base=8`, `mmq_absent`) | `experiment` (`gfx1031`) | `Q4_K` MTP (`526 MiB`) | Own (6 traces) | `4,994` (`6.02 GiB`) | 55.9 | 95.8 | 58.2 | 753.1 |
| `UD-Q2_K_XL` (`k=16`, `norm_base=8`, **`MMQ=ON`**) | `experiment` (`gfx1031`) | Native `Q4_K` MTP `s6/0.6` | Own (6 traces) | `5,128` (`6.18 GiB`) | 63.2 | 143.7 | 66.4 | 1,201.2 |
| `UD-Q2_K_XL` (bonus) | `NoTensorStrata` `20261229` | `Q8_0` MTP (`1,940 MiB`) | `IQ3_XXS` | `4,113` (`4.96 GiB`) | 70.3 | 111.5 | 72.6 | 1,313.6 |
| `UD-Q2_K_XL` + `Q4_K` MTP `s6/0.6` | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | Own (6 traces) | `5,033` (`6.07 GiB`) | 88.9 | 177.5 | 82.8 | 1,531.6 |
| `UD-Q2_K_XL` + `Q4_K` MTP `s6/0.55` | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | Own (6 traces) | `5,102` (`6.15 GiB`) | 91.2 | 181.2 | 83.2 | 1,555.7 |
| `UD-Q2_K_XL` + MTP 1207 (`q4s`) `s6/0.55` | `0.1.96-rdna2-hotfix` | `MTP 1207` (`q4s`) | Own (6 traces) | `5,062` (`6.10 GiB`) | 90.8 | 176.7 | 84.1 | 1,533.8 |
| `UD-Q2_K_XL` + native `Q4_K` MTP `s6/0.55` | `0.1.96-rdna2-hotfix` | Native `Q4_K` MTP | Own (6 traces) | `4,938` (`5.95 GiB`) | 89.7 | 179.8 | **85.4** | 1,535.2 |
| `UD-Q2_K_XL` + native `Q4_K` MTP `s6/0.6` | `0.1.96-rdna2-hotfix` | Native `Q4_K` MTP | Own (6 traces) | `4,961` (`5.98 GiB`) | 95.0 | 180.6 | 84.7 | 1,526.9 |
| `UD-Q2_K_XL` + native `Q4_K` MTP `s6/0.6` (`MINB=2`) | `0.1.96-rdna2-hotfix` | Native `Q4_K` MTP | Own (6 traces) | `5,148` (`6.21 GiB`) | 90.2 | 179.6 | 85.9 | 1,552.4 |
| `UD-Q2_K_XL` + native `Q4_K` MTP `s6/0.6` (`MINBLK=800`, matched `5,199` slots) | `0.1.96-rdna2-hotfix` | Native `Q4_K` MTP | Own (6 traces) | `5,199` (`6.27 GiB`) | 94.1 | **187.1** | 82.1 | **1,576.8** |
| `UD-Q2_K_XL` + native `Q4_K` MTP `s6/0.6` (`MINBLK=400`, matched `5,199` slots) | `0.1.96-rdna2-hotfix` | Native `Q4_K` MTP | Own (6 traces) | `5,199` (`6.27 GiB`) | 84.1 | 183.3 | 85.1 | 1,561.8 |
| `UD-Q2_K_XL` + native `Q4_K` MTP `s6/0.6` (`SMALL_IQ3_XXS=10`, matched) | `experiment` (`k=8`) | Native `Q4_K` MTP | Own (6 traces) | `5,199` (`6.27 GiB`) | 94.6 | 182.4 | 84.9 | 1,532.5 |
| `UD-Q2_K_XL` + native `Q4_K` MTP `s6/0.6` (`6t` profile, matched) | `experiment` (`k=8`) | Native `Q4_K` MTP | Own (6 traces) | `5,199` (`6.27 GiB`) | **94.8** | 182.7 | 85.9 | 1,544.9 |
| `UD-Q2_K_XL` + native `Q4_K` MTP `s6/0.6` (`18t` profile, matched) | `experiment` (`k=8`) | Native `Q4_K` MTP | Own (18 traces) | `5,200` (`6.27 GiB`) | 89.1 | 181.2 | **87.1** | 1,556.2 |
| `UD-Q2_K_XL` + `RadixArk` DFlash2 `s8/0.45` | `0.1.96-rdna2-hotfix` | `DFlash2` (`511 MiB`) | Own (6 traces) | `5,078` (`6.12 GiB`) | 94.3 | 176.0 | 82.6 | 1,544.6 |
| `UD-Q2_K_XL` + `Universal` DF2 S1 `s8/0.45` | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | Own (6 traces) | `5,041` (`6.08 GiB`) | 96.2 | 182.9 | 80.8 | 1,545.9 |
| `UD-Q2_K_XL` + `Universal` DF2 S2 `s8/0.45` | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | Own (6 traces) | `5,038` (`6.07 GiB`) | **97.2** | 182.1 | 79.4 | 1,531.6 |
| **`UD-Q2_K_XL` + `Universal` DF2 S1 `s6/0.6`** *(daily pick — lower KLD)* | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | Own (6 traces) | `5,079` (`6.12 GiB`) | 96.2 | 185.7 | 82.4 | 1,543.3 |
| `UD-Q2_K_XL` + `Universal` DF2 S1 `s6/0.55` | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | Own (6 traces) | `5,104` (`6.15 GiB`) | 93.4 | **188.4** | 84.4 | 1,550.9 |
| **`UD-Q2_K_XL` + `Universal` DF2 S1 `s8/0.60`** *(new all-round best)* | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | Own (6 traces) | `5,079` (`6.12 GiB`) | **96.7** | 187.5 | 83.8 | 1,551.8 |
| `UD-Q2_K_XL` + `Universal` DF2 S2 `s6/0.6` | `0.1.96-rdna2-hotfix` | `DFlash2` (`521 MiB`) | Own (6 traces) | `5,020` (`6.05 GiB`) | 92.1 | 184.4 | 80.2 | 1,524.9 |
| **`UD-Q2_K_XL` + `mtp-rt-q4k` `s6/0.6` + `PAL_DISABLE_SDMA=1`** | **`main-phase1` (`k=8`, `16 MiB` stack)** | Native `Q4_K` MTP (`527 MiB`) | Own (6 traces) | `5,199` (`6.27 GiB`) | **97.2** | 180.5 | 84.7 | **1,618.9** |
| `UD-Q2_K_XL` + `Universal` DF2 S1 `s8/0.60` + `PAL_DISABLE_SDMA=1` | **`main-phase1` (`k=8`, unlocked `drafting.py`)** | `DFlash2` (`593 MiB`, 106K vocab) | Own (6 traces) | `5,199` (`6.27 GiB`) | 94.0 | 184.2 | 78.9 | 1,617.9 |

## Experiment Logs

- **[Phase 1 Wins & Master Reference](2027-01-01-phase1-wins-summary.md)** — consolidated list of every Phase 1 win, clean audits, and `fork/main` merge map.
- **[`PAL_DISABLE_SDMA=1` & `GPU_MAX_HW_QUEUES=3`](2027-01-01-pal-disable-sdma-and-hwq.md)** — 6-pair interleaved repeatability matrix across `UD-Q2_K_XL` (`mtp-rt-q4k` + `DF2 S1`) and `GSQ-RCO-IQ3_XXS` (`MTP 1207`).

- [UD-Q2_K_XL vs GSQ-RCO-IQ3_XXS](2026-12-30-ud-q2-k-xl-vs-iq3-xxs.md) — quant layout audit, `STRATA_EXP_IQ2S` / `EXP_DOWN_EXPDEC=2` code check, own 6-trace expert profile, compact vs `Q8_0` MTP isolation, and hotfix launcher setup.
- [Doubling Active Experts (`k=8 → k=16`)](2026-12-30-qwen4-k16-active-experts.md) — EMNLP 2026 router norm scaling (`STRATA_TOPK_NORM_BASE=8`), `STRATA_PREFILL_MMQ=ON` fix (`+59.5%` prefill, `+50%` `struct`), and thinking-suite proof (`−15.2%` tokens overall, `−32% to −36%` & faster wall-clock on math).
- [Titus `v2.2` Zero-LoRA Loop](2026-12-31-titus-v22-loop-attempt.md) — **fixed & working**: ported `s_hat_rms` / `delta_rms` / `tanh` + nested `loop_config` JSON, bisected `#879` NaN to `PF_Q*` prompt tiles, hit **6/6** at **`47.39s` (`T=2`) / `67.75s` (`T=3`)** with `DEFAULTS=1, FAST=1, pf_tiles_off` + MTP.
- [Universal-Qwen4-35B-A3B-DFlash2](2026-12-30-universal-dflash2.md) — Stage 1 & Stage 2 D-REAL pre-packed drafters (`396.6 MiB`) vs `Q4_K` MTP.
- [NoTensorStrata `release-20261229` & NemoChonk IQ2_XXS](2026-12-30-nemochonk-and-notensor-20261229.md) — Windows/`gfx1031` bugs found, fresh `gfx1031` V2 rocBLAS table, and NemoChonk 95B-A7B test notes (paused).
- [Interesting Findings to Try Out](2026-12-30-interesting-findings-to-try.md) — prioritized backlog including `RDNA2-AgenticMemory.cpp` audit notes, `Q4_K` MTP packing, and thinking-mode `k=16` wall-time tests.

## Raw Benchmark Artifacts

Stored under `work/bench-experiments/` (fork & `experiment` runs) and `work/notensor-20261229/` (`NoTensorStrata 20261229` runs only):
- `work/notensor-20261229/bench_qwen4_ud_q2_k_xl.json` (`NoTensorStrata` `20261229`)
- `work/bench-experiments/bench_qwen4_ud_q2_k_xl_fork.json` (hotfix fork, `IQ3_XXS` sidecars)
- `work/bench-experiments/bench_qwen4_ud_q2_k_xl_pure.json` (hotfix fork, own profile + own `Q8_0` MTP)
- `work/bench-experiments/bench_qwen4_ud_q2_k_xl_q2prof_q4mtp.json` (hotfix fork, own profile + compact `Q4_K` MTP)
- `work/bench-experiments/bench_qwen4_ud_q2_k_xl_k16_norm8.json` (`experiment` build, `k=16`, `STRATA_TOPK_NORM_BASE=8`)
- `work/bench-experiments/bench_qwen4_ud_q2_k_xl_mtp_{s6p06,s6p055}.json` (hotfix fork, `Q4_K` MTP `--spec 6` with `--spec-min-p 0.6` / `0.55`)
- `work/bench-experiments/bench_qwen4_ud_q2_k_xl_df2real_{stage1,stage2,radixark}.json` (DFlash2 `--spec 8 --draft-conf 0.45`)
- `work/bench-experiments/bench_qwen4_ud_q2_k_xl_df2_{stage1,stage2}_s6c06.json` (Universal DFlash2 `--spec 6 --draft-conf 0.6`)
- `work/bench-experiments/bench_iq3xxs_learned_{mtp_s6p06,df2_stage1_s6c06,df2_stage2_s6c06,df2_radixark_s6c06,mtp_s5p055,df2_stage2_s5c055}.json` (`IQ3_XXS` learned profile, `s6/0.6` & `s5/0.55`)
- `work/bench-experiments/bench_iq3xxs_learned_mtp1207_s6p06.json` (`IQ3_XXS` learned profile, Qwen 2026-12-07 MTP `q4s`, `s6/0.6`)
- `work/bench-experiments/bench_ud_q2_k_xl_mtp1207_s6p055.json` (`UD-Q2_K_XL` own profile, Qwen 2026-12-07 MTP `q4s`, `s6/0.55`)
- `work/bench-experiments/bench_ud_q2_k_xl_nativeq4k_{s6p055,s6p06,minb2,minblk400}.json` (`UD-Q2_K_XL` own profile, native `Q4_K/Q4_K` MTP from `mtp-blk40.gguf`, `s6/0.55`, `s6/0.6`, `MINB=2`, `MINBLK=400`)
- `work/bench-experiments/bench_ud_q2_k_xl_df2s1_{s6c035,s6c045,s6c055,s8c060}.json` (`UD-Q2_K_XL` own profile, `Universal DF2 S1` conf/spec sweep)
- `work/bench-experiments/bench_udq2_k16_mmq_norm8.json`, `work/bench-experiments/think_udq2_{k8_baseline,k16_mmq_norm8,k16_mmq_norm0,loop_t2,loop_t3,loop_v22_clean_t2,v22fix_clean_t2,v22fix_clean_t3,v22fix_fast_mtp_t2,v22fix_fast_mtp_t3}.json` (`k=16` MMQ + thinking suite + Titus `v2.2` loop before/after fix)
- `work/bench-experiments/bench_udq2_{minblk800,minblk400,smalliq3_0,smalliq3_4,smalliq3_10,smalliq3_24,smalliq3_999,prof6t,prof18t,hwq_default,hwq_3,pal_nosdma,hwq3_nosdma}_s4950.json` (matched-slot `5,199` A/Bs for `MINBLK`, `STRATA_SMALL_IQ3_XXS`, `6t` vs `18t` profile, and `GPU_MAX_HW_QUEUES=3` / `PAL_DISABLE_SDMA=1`)
- `work/bench-experiments/bench_q2_mtp_sdma_{on_r2,off_r2,on_r3,off_r3}.json`, `work/bench-experiments/bench_iq3_mtp1207_sdma_{on_r1,off_r1,on_r2,off_r2}.json`, `work/bench-experiments/bench_q2_df2s1_sdma_{on,off}.json` (6-pair interleaved `PAL_DISABLE_SDMA=1` repeatability matrix)
- `work/bench-experiments/bench_mp1_q2_mtp.json`, `work/bench-experiments/bench_mp1_q2_df2.json`, `work/bench-experiments/think_mp1_v22_nowiden1.json` (`fork/main` `1497df055` Phase 1 live GPU sanity checks)

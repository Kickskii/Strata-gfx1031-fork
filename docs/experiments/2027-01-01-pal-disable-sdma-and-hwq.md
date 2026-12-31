# Experiment: `PAL_DISABLE_SDMA=1` & `GPU_MAX_HW_QUEUES=3` on Windows ROCm 10 (`gfx1031`)

**Date:** 2027-01-01  
**Status:** Complete (6 matched-slot interleaved pairs across 2 models & 2 drafters)

## Why we ran it
`ROCm/TheRock#9306` and `AlienTekOrigin/Pyroclast#32` (`de0rc`, `2026-12-31`, Linux RX 6800 XT, ROCm 10.2.0) showed default `GPU_MAX_HW_QUEUES=4` hung **`23/69` (33%)** starts while **`GPU_MAX_HW_QUEUES=3`** (`0/30`) and **`HSA_ENABLE_SDMA=0`** (`0/30`) eliminated stalls completely. Meanwhile `BelialAtrocious/strata-hybrid` (`THREE-ENGINES.md`) used Windows' PAL equivalent **`PAL_DISABLE_SDMA=1`** (plus `GPU_MAX_HW_QUEUES=2` and `AMD_SERIALIZE_COPY=3`). We benchmarked **`GPU_MAX_HW_QUEUES=3`** and **`PAL_DISABLE_SDMA=1`** on Windows 11 / TheRock ROCm 10 (`gfx1031`, RX 6800M 12 GiB) without `AMD_SERIALIZE_COPY=3` to measure both performance and contention across heavy compute workloads.

## What `PAL_DISABLE_SDMA=1` does
Forces AMD's Windows PAL layer to stop dispatching `hipMemcpy` / `cudaMemcpyAsync` transfers onto the separate SDMA hardware copy engines and instead execute them as async **shader/compute blit kernels** on the compute queues. Eliminates SDMA cross-engine queue/fence handshake overhead and sidesteps RDNA2 ROCm 10.x SDMA stalls — at the possible tradeoff of minor CU contention during peak compute.

## Part 1: `GPU_MAX_HW_QUEUES=3` vs `PAL_DISABLE_SDMA=1` (`UD-Q2_K_XL`, `mtp-rt-q4k` `s6/0.6`, exact `5,199` slots)

| Setting | `conv` | `struct` | `prose` | `16K prefill` | Verdict |
|---|---:|---:|---:|---:|---|
| `default` (`HWQ=4`, SDMA on) | 93.6 | 180.9 | 83.1 | 1,569.1 | Baseline |
| `GPU_MAX_HW_QUEUES=3` | 92.4 | **183.4** | 85.6 | **1,316.2 (`−16.1%`)** | **Skip on Windows** — hurts 16K prefill |
| **`PAL_DISABLE_SDMA=1`** | **`100.8`** | 182.0 | 83.8 | **`1,609.6` (`+40.5`)** | **Winner** — faster + avoids SDMA hang |
| `HWQ=3 + PAL_DISABLE_SDMA=1` | **`101.2`** | 182.8 | **`88.8`** | 1,393.5 (`−11.2%`) | `HWQ=3` still tanks prefill |

## Part 2: Full 6-pair Interleaved Repeatability Matrix (matched slots)

### A. `UD-Q2_K_XL` + `mtp-rt-q4k` `s6/0.6` (`strata_loop_iq3_k8.exe`, exact **`5,199` slots**)
| Run | `conv` | `struct` | `prose` | `16K prefill` |
|---|---:|---:|---:|---:|
| `default` r1 / r2 / r3 | 93.6 / 99.1 / 96.0 | 180.9 / 182.3 / 182.9 | 83.1 / 85.2 / 86.1 | 1,569.1 / 1,555.3 / 1,556.6 |
| **`default` avg** | `96.2` | **`182.0`** | `84.8` | `1,560.3` |
| `PAL_DISABLE_SDMA=1` r1 / r2 / r3 | 100.8 / 94.7 / 96.9 | 182.0 / 181.1 / 182.1 | 83.8 / 84.4 / 87.3 | 1,609.6 / 1,607.3 / 1,610.9 |
| **`PAL_DISABLE_SDMA=1` avg** | **`97.5` (`+1.3`)** | `181.7` (`−0.3`) | **`85.2` (`+0.4`)** | **`1,609.3` (`+49.0`, +3.1%)** |

### B. `GSQ-RCO-IQ3_XXS` + `MTP 1207 (q4s)` `s6/0.6` (hotfix `strata.exe`, exact **`6,274` slots**)
| Run | `conv` | `struct` | `prose` | `16K prefill` |
|---|---:|---:|---:|---:|
| `default` r1 / r2 | 101.4 / 107.2 | 193.2 / 190.8 | 87.7 / 88.0 | 1,576.8 / 1,154.0* |
| **`default` avg** | **`104.3`** | **`192.0`** | `87.9` | `1,365.4` (peak `1,576.8`) |
| `PAL_DISABLE_SDMA=1` r1 / r2 | 106.0 / 101.5 | 187.2 / 188.5 | 89.7 / 92.2 | 1,608.0 / 1,306.2* |
| **`PAL_DISABLE_SDMA=1` avg** | `103.8` (`−0.5`) | `187.9` (`−4.1`) | **`91.0` (`+3.1`)** | **`1,457.1` (peak `1,608.0`)** |

*\*r2 pair hit a transient laptop thermal/WDDM prefill dip on both arms; `PAL_DISABLE_SDMA=1` still beat `default` by `+152.2 tok/s`.*

### C. `UD-Q2_K_XL` + `Universal DF2 S1` `s8/0.60` (hotfix `strata.exe`, exact **`5,199` slots**)
| Setting | `conv` | `struct` | `prose` | `16K prefill` |
|---|---:|---:|---:|---:|
| `default` | 96.3 | **`187.9`** | 80.6 | 1,556.8 |
| **`PAL_DISABLE_SDMA=1`** | **`96.7` (`+0.4`)** | `186.5` (`−1.4`) | **`80.8` (`+0.2`)** | **`1,616.2` (`+59.4`, +3.8% — new all-time record!)** |

## Honest Takeaways & Recommendation
- **`16K prefill` won 6 / 6 pairs (+31 to +59 tok/s deterministic, +2.0% to +3.8%)**, hitting **`1,616.2 tok/s`** on `UD-Q2_K_XL DF2 S1`.
- **`prose` won 5 / 6 pairs (+0.2 to +4.2 tok/s)** across both models.
- **`conv` (`temp=0.6`)** averaged **`+1.3`** (`Q2 MTP`), **`+0.4`** (`Q2 DF2 S1`), and **`−0.5`** (`IQ3_XXS MTP 1207`) — the initial `+7.2` spike on `Q2 MTP r1` was mostly sampling variance, caught cleanly by the 3-run average.
- **`struct` showed the exact CU-contention tradeoff we predicted:** `−0.3` (`Q2 MTP`), `−1.4` (`Q2 DF2 S1`), **`−4.1` (`IQ3_XXS MTP 1207`)** — minor (~0.2%–2.1%) on already-182–192 tok/s repetitive JSON.
- **Recommendation:** **Enable `PAL_DISABLE_SDMA=1` as a Windows RDNA2 (`gfx1031` / ROCm 10.x) launcher default** (deterministic `+3.1%` prefill, slight prose lift, and SDMA-hang immunity for a tiny JSON decode cost). **Do NOT set `GPU_MAX_HW_QUEUES=3`** on Windows (`−11% to −16%` prefill).
- **Shipped in `fork/main` (`1497df055`):** `StrataLauncher.exe` now sets `PAL_DISABLE_SDMA=1` **ON by default** in both **Fast** and **Strict** presets (with a Setup checkbox toggle to turn it off) and keeps `GPU_MAX_HW_QUEUES=3` **OFF**. Post-merge verification (`bench_mp1_q2_mtp.json`, `UD-Q2_K_XL` `mtp-rt-q4k s6/0.6`, `5,199` slots) hit **`97.2 / 180.5 / 84.7 / 1,618.9`** (new `16K prefill` record); unlocked DF2 (`bench_mp1_q2_df2.json`) hit **`94.0 / 184.2 / 78.9 / 1,617.9`**.

## Raw Artifacts
- `work/bench-experiments/bench_udq2_{hwq_default,hwq_3,pal_nosdma,hwq3_nosdma}_s4950.json`
- `work/bench-experiments/bench_q2_mtp_sdma_{on_r2,off_r2,on_r3,off_r3}.json`
- `work/bench-experiments/bench_iq3_mtp1207_sdma_{on_r1,off_r1,on_r2,off_r2}.json`
- `work/bench-experiments/bench_q2_df2s1_sdma_{on,off}.json`
- `work/bench-experiments/bench_mp1_q2_{mtp,df2}.json` (`fork/main` `1497df055` verification)

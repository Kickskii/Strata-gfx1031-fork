# Experiments Index (`experiment` worktree)

Branch: `experiment` (branched off `fork/main` at `3e75d9a10`).  
Hardware: AMD Ryzen 9 5980HX (8C/16T AVX2), 31.4 GiB RAM, AMD Radeon RX 6800M 12 GiB VRAM (`gfx1031`, WDDM budget 11,474 MiB), Windows 11, TheRock ROCm 10 (fork `rocBLAS 5.8.0.efafc1c1` / NoTensorStrata `rocBLAS 5.10.0.cd3e9b1-dirty`).

## Scoreboard (`Qwen4-35B-A3B`, 4-workload ShareCard benchmark)

| Model / Experiment | Engine | Drafter (`VRAM`) | Profile | Slots (`VRAM`) | `conv` | `struct` | `prose` | `16K prefill` |
|---|---|---|---|---|---:|---:|---:|---:|
| `GSQ-RCO-IQ3_XXS` (baseline) | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | `IQ3_XXS` | `5,827` | **105.2** | **154.6** | **95.8** | 1,491 |
| `UD-Q2_K_XL` + `IQ3_XXS` sidecars | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | `IQ3_XXS` | `5,070` (`6.12 GiB`) | 86.3 | 139.8 | 87.2 | **1,557.6** |
| `UD-Q2_K_XL` (pure, own sidecars) | `0.1.96-rdna2-hotfix` | `Q8_0` MTP (`1,940 MiB`) | Own (6 traces) | `3,928` (`4.73 GiB`) | 78.4 | 127.4 | 83.0 | 1,462.2 |
| `UD-Q2_K_XL` (own profile + compact MTP) | `0.1.96-rdna2-hotfix` | `Q4_K` MTP (`526 MiB`) | Own (6 traces) | `5,113` (`6.16 GiB`) | 89.1 | 138.2 | 88.8 | 1,552.8 |
| `UD-Q2_K_XL` (`k=16`, `norm_base=8`) | `experiment` (`gfx1031`) | `Q4_K` MTP (`526 MiB`) | Own (6 traces) | `4,994` (`6.02 GiB`) | 55.9 | 95.8 | 58.2 | 753.1 |
| `UD-Q2_K_XL` (bonus) | `NoTensorStrata` `20261229` | `Q8_0` MTP (`1,940 MiB`) | `IQ3_XXS` | `4,113` (`4.96 GiB`) | 70.3 | 111.5 | 72.6 | 1,313.6 |
| `UD-Q2_K_XL` + `Universal-DFlash2` Stage 1 | `0.1.96-rdna2-hotfix` | `DFlash2` (`396.6 MiB`) | Own (6 traces) | *running* | *pending* | *pending* | *pending* | *pending* |
| `UD-Q2_K_XL` + `Universal-DFlash2` Stage 2 | `0.1.96-rdna2-hotfix` | `DFlash2` (`396.6 MiB`) | Own (6 traces) | *running* | *pending* | *pending* | *pending* | *pending* |

## Experiment Logs

- [UD-Q2_K_XL vs GSQ-RCO-IQ3_XXS](2026-12-30-ud-q2-k-xl-vs-iq3-xxs.md) — quant layout audit, `STRATA_EXP_IQ2S` / `EXP_DOWN_EXPDEC=2` code check, own 6-trace expert profile, compact vs `Q8_0` MTP isolation, and hotfix launcher setup.
- [Doubling Active Experts (`k=8 → k=16`)](2026-12-30-qwen4-k16-active-experts.md) — EMNLP 2026 router norm scaling (`STRATA_TOPK_NORM_BASE=8`), 6-file engine patch, `gfx1031` build, and RX 6800M results.
- [Universal-Qwen4-35B-A3B-DFlash2](2026-12-30-universal-dflash2.md) — Stage 1 & Stage 2 D-REAL pre-packed drafters (`396.6 MiB`) vs `Q4_K` MTP.
- [NoTensorStrata `release-20261229` & NemoChonk IQ2_XXS](2026-12-30-nemochonk-and-notensor-20261229.md) — Windows/`gfx1031` bugs found, fresh `gfx1031` V2 rocBLAS table, and NemoChonk 95B-A7B test notes (paused).
- [Interesting Findings to Try Out](2026-12-30-interesting-findings-to-try.md) — prioritized backlog including `RDNA2-AgenticMemory.cpp` audit notes, `Q4_K` MTP packing, and thinking-mode `k=16` wall-time tests.

## Raw Benchmark Artifacts

Stored under `work/notensor-20261229/`:
- `bench_qwen4_ud_q2_k_xl.json` (`NoTensorStrata` `20261229`)
- `bench_qwen4_ud_q2_k_xl_fork.json` (hotfix fork, `IQ3_XXS` sidecars)
- `bench_qwen4_ud_q2_k_xl_pure.json` (hotfix fork, own profile + own `Q8_0` MTP)
- `bench_qwen4_ud_q2_k_xl_q2prof_q4mtp.json` (hotfix fork, own profile + compact `Q4_K` MTP)
- `bench_qwen4_ud_q2_k_xl_k16_norm8.json` (`experiment` build, `k=16`, `STRATA_TOPK_NORM_BASE=8`)
- `bench_qwen4_ud_q2_k_xl_dflash2_stage1.json` / `stage2.json` (*in progress*)

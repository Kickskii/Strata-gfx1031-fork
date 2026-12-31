# Experiment: `Qwen4-35B-A3B-UD-Q2_K_XL` vs `GSQ-RCO-IQ3_XXS`

**Date:** 2026-12-30  
**Status:** Complete (installed as active model in hotfix launcher)

## Why we ran it
To test Unsloth's `Qwen4-35B-A3B-UD-Q2_K_XL-00001-of-00002.gguf` (claimed lower KLD than `GSQ-RCO-IQ3_XXS`) on the RX 6800M 12 GiB (`gfx1031`), understand why initial decode looked slower despite similar file sizes, and set up its own clean expert profile.

## Pack preparation
- Shard 1 had `n_tensors=911` of `split.tensors.count=912`, `blocks=0..40` (including `blk.40` MTP). The only missing tensor from shard 2 is the PLE/n-gram table, already available locally as `Qwen4-35B-A3B-ngram-BF16.gguf`.
- Converted into `C:\Strata-local\packs\qwen4-ud-q2_k_xl\`:
  - `qwen4_split_gguf.py` → `trunk40.gguf` (`14.60 GiB`, 1,021 tensors, 320 splits) + `mtp-blk40.gguf` (`1.19 GB`, 32 tensors)
  - `iq_pack.py --compat-bf16` → `pack/` (`dense.bin` `772.1 MiB`, 382 conversions: 80 exact, 302 `Q8_0 → BF16` rounded with max `|err| 0.00781`; expert & PLE bytes untouched)
  - `mtp_qwen4_rt.py` → `mtp-rt/` (`dense.bin` `1.15 GB`, `experts.bin` `855 MB`, **`Q8_0/Q8_0`** = `1,940 MiB` VRAM!)
  - `qwen4_mtp_rt.py --experts native` → **`mtp-rt-q4k/`** (`dense.bin` `67,713,024 B`, `experts.bin` `452,984,832 B`, **native lossless `Q4_K/Q4_K`** = `~526 MiB` VRAM — built 2026-12-31, replaces reusing `IQ3_XXS`'s `mtp-rt-blk40`!)
- Generated `UD-Q2_K_XL`'s **own** `expert-profile-40x256.bin` (`81,944 B`) via `qwen4_neutral_profile.py` + 6 `--dump-routing` traces (`systems`, `code`, `json`, `math`, `prose`, `multi`, 300 tokens greedy each) + `make_profile.py --no-base --n-layer 40 --n-expert 256`: **9,641 / 10,240** `(layer, expert)` pairs directly observed, **0** from base.

## Why `UD-Q2_K_XL` is slower on decode (and why KLD is plausibly lower)

| Property | `GSQ-RCO-IQ3_XXS` | `UD-Q2_K_XL` |
|---|---:|---:|
| `trunk40.gguf` | `14.02 GiB` | `14.60 GiB` (+0.58 GiB) |
| `token_embd.weight` | `BF16` (`970 MiB` mapped) | `IQ4_NL` (`273 MiB` mapped) |
| **Routed experts total** | **`12.11 GB`** (`1,154.8 KiB` avg) | **`13.27 GB`** (`1,265.6 KiB` avg, **+9.6%**) |
| Gate/up expert mix | 19× `IQ1_M`/`IQ2_*`, 18× `IQ3_S`, 3× `IQ3_XXS` | **40× `IQ3_XXS`** (zero `IQ1`/`IQ2`) |
| Down expert mix | 6× `IQ2_*`, 30× `IQ3_S`, 4× `IQ3_XXS` | 24× `IQ3_S`, **16× `IQ4_XS`** |
| Non-expert `Q5_K` / `Q8_0` | `51` / `360` | **`180` / `372`** |
| VRAM expert slots (526 MiB `Q4_K` MTP) | **`5,827`** | **`5,113`** (−714 slots) |
| Pinned non-resident experts | `4.81 GiB` | `5.97 GiB` (+1.16 GiB) |

### Fast-path code audit (`iq_kernels.cu`)
Both fast paths in the `0.1.96` fork **already fire** on `UD-Q2_K_XL`:
- `STRATA_EXP_IQ2S=1` (`iq_kernels.cu:10223-10231`) dispatches `native_gu_iq2s_kernel` for types **`18` (`IQ3_XXS`), `21` (`IQ3_S`), and `22` (`IQ2_S`)** whenever `cap_entries > 10` (`IQ3_XXS`) / `> 20` (`IQ3_S`). All 40/40 gate/up layers hit it.
- `STRATA_EXP_DOWN_EXPDEC=2` (`iq_kernels.cu:10437`) skips the slower LDS down kernel for types `12, 16, 17, 18, 21, 22, 23`. All 40/40 down layers (`24× IQ3_S` + `16× IQ4_XS`) hit `expdec` down.

## Results (isolation of profile vs MTP)

| Run | MTP (`VRAM`) | Expert profile | Slots (`VRAM`) | `conv` (hit) | `struct` (hit) | `prose` (hit) | `16K prefill` (post hit) |
|---|---|---|---:|---:|---:|---:|---:|
| `GSQ-RCO-IQ3_XXS` (ref) | `Q4_K` (`526 MiB`) | `IQ3_XXS` | `5,827` | **105.2** | **154.6** | **95.8** | 1,491 |
| `UD-Q2_K_XL` (hotfix, old sidecars) | `Q4_K` (`526 MiB`) | `IQ3_XXS` | `5,070` (`6.12 GiB`) | 86.3 (91.3%) | **139.8** (97.4%) | 87.2 (95.8%) | **1,557.6** (67.0%) |
| `UD-Q2_K_XL` (hotfix, pure) | `Q8_0` (`1,940 MiB`) | Own | `3,928` (`4.73 GiB`) | 78.4 (89.9%) | 127.4 (94.9%) | 83.0 (94.7%) | 1,462.2 (56.9%) |
| **`UD-Q2_K_XL` (hotfix, best)** | **`Q4_K` (`526 MiB`)** | **Own** | **`5,113` (`6.16 GiB`)** | **89.1 (94.2%)** | 138.2 (97.3%) | **88.8 (96.4%)** | 1,552.8 (69.4%) |
| `UD-Q2_K_XL` (`NoTensorStrata 20261229`) | `Q8_0` (`1,940 MiB`) | `IQ3_XXS` | `4,113` (`4.96 GiB`) | 70.3 (90.7%) | 111.5 (94.9%) | 72.6 (94.7%) | 1,313.6 (74.1%) |

## Outcome & Conclusion
- **Own profile helped:** `+2.9%` hit rate (`+2.8 tok/s`) on `conv`, `+0.6%` (`+1.6 tok/s`) on `prose`, `+2.4%` post-prefill hit rate.
- **Own `Q8_0` MTP (`1,940 MiB`) was the real penalty:** cost **`−1,185` VRAM slots** (`−10.7` `conv`, `−10.8` `struct`, `−5.8` `prose`, `−90.6` `16K pp`) with no acceptance win.
- **Installed config (not yet updated for `mtp-rt-q4k` / `s6`):** hotfix launcher (`active_launch_config.json` + `launcher_state.json`, `.iq3xxs.bak` backups preserved) still points to `UD-Q2_K_XL` + own `expert-profile-40x256.bin` + `IQ3_XXS`'s `mtp-rt-blk40` (`s3/0.5`) until the current round of experiments wraps up.
- **Standing default for all future `UD-Q2_K_XL` experiments:**
  - Expert profile: `C:\Strata-local\packs\qwen4-ud-q2_k_xl\expert-profile-40x256.bin` (6t; matched-slot `5,199`/`5,200` A/B beat `expert-profile-18t.bin` on `conv` `94.8 vs 89.1` and `struct` `182.7 vs 181.2`; `18t` kept on disk for broader multilingual/creative/systems work at `87.1` `prose` / `1,556.2` `pp`)
  - MTP drafter: **`C:\Strata-local\packs\qwen4-ud-q2_k_xl\mtp-rt-q4k`** (native `Q4_K/Q4_K`, `--spec 6 --spec-min-p 0.6` → **`95.0 / 180.6 / 84.7 / 1,526.9`**, `+6.1` `conv`, `+3.1` `struct`, `+1.9` `prose` vs `IQ3_XXS`'s `mtp-rt-blk40` at `s6/0.6`)
  - Preferred DFlash2 / daily-use baseline (lower KLD): `Universal DF2 S1` `--spec 8 --draft-conf 0.60` (**`96.7 / 187.5 / 83.8 / 1,551.8`** — beats `s6/0.60` `96.2 / 185.7 / 82.4 / 1,543.3` on every workload; `s6/0.55` hits `188.4` `struct`)
  - Matched-slot (`5,199`) kernel/env checks: keep `STRATA_EXPDEC_MINB=4`, **`STRATA_EXPDEC_MINBLK=800`** (`94.1 / 187.1 / 82.1 / 1,576.8` vs `400` `84.1 / 183.3 / 85.1 / 1,561.8`), and **`STRATA_SMALL_IQ3_XXS=10`** (`94.6 / 182.4 / 84.9 / 1,532.5` vs `999` `86.3 / 179.3 / 83.4 / 1,517.0`).

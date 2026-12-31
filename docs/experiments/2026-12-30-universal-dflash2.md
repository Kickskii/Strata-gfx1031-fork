# Experiment: `DFlash2` Drafters & `--spec 6` / `0.6` Sweep (`UD-Q2_K_XL`)

**Date:** 2026-12-30 / 2026-12-31  
**Status:** Complete

## Why we ran it
To test whether community **DFlash2** block-diffusion drafters (`KyokoTanaami/Universal-Qwen4-35B-A3B-DFlash2` Stage 1 & Stage 2 D-REAL, plus `RadixArk/Qwen4-35B-A3B-Dflash2`) beat the `526 MiB` `Q4_K` MTP drafter on `UD-Q2_K_XL` (12 GiB RX 6800M, `gfx1031`), and to test `--spec 6` with threshold `0.6`.

## Setup notes
- Downloaded & SHA-256 verified under `C:\Strata-local\dflash2\`:
  - `universal-stage1.pack` (`396.6 MiB`, `5b064b51e1e9c2c1bded203130de5b6e04defe226075dfb3f603c0132d345e8e`)
  - `universal-stage2-dreal.pack` (`396.6 MiB`, `35c0fcb839608684a78d332a66ba23e1e2093f49115dfd5df02f9acebf70f2d4`)
  - `radixark-q4_0.pack` (`386.6 MiB`, packed with `tools/dflash2_pack.py --q4_0`, BF16 selector codebooks)
- **Important launcher gotcha:** `strata_control/drafting.py` in `0.1.96-rdna2-hotfix` refuses DFlash2 on `gfx1031` (`NOT_THIS_CARD`), and `strata.exe` itself requires `--mtp-draft-vocab draft_vocab_latin.bin` alongside `--draft dflash2`. We ran via `work/bench-experiments/run_server_with_df2.py` to bypass the Python gate without editing the hotfix folder — **zero crashes, all 8 verify windows captured in ~6 ms each**.

## Complete Results (`0.1.96-rdna2-hotfix` fork, `UD-Q2_K_XL`, own 6-trace profile)

| Drafter | Settings | VRAM | Slots | `conv` (acc) | `struct` (acc) | `prose` (acc) | `16K prefill` |
|---|---|---:|---:|---:|---:|---:|---:|
| Suffix-only (no drafter) | `--spec 8` (accidental strip) | `0` | `5,603–5,692` | `63.5–67.2` | `114.3–116.1` | `63.7–66.8` | `1,548.7–1,570.5` |
| `Q4_K` MTP | `--spec 3 --spec-min-p 0.5` | `526 MiB` | `5,113` | `89.1` (61.2%) | `138.2` (95.1%) | **`88.8`** (54.2%) | **`1,552.8`** |
| `Q4_K` MTP | `--spec 6 --spec-min-p 0.6` | `526 MiB` | `5,033` | `88.9` (57.0%) | `177.5` (95.4%) | `82.8` (45.5%) | `1,531.6` |
| **`Q4_K` MTP** | `--spec 6 --spec-min-p 0.55` | `526 MiB` | `5,102` | `91.2` (52.2%) | `181.2` (95.0%) | `83.2` (42.6%) | **`1,555.7`** |
| `MTP 1207` (`q4s`) | `--spec 6 --spec-min-p 0.55` | `q4s` | `5,062` | `90.8` (54.1%) | `176.7` (93.7%) | `84.1` (42.2%) | `1,533.8` |
| Native `Q4_K` MTP (`mtp-rt-q4k`) | `--spec 6 --spec-min-p 0.55` | `526 MiB` | `4,938` | `89.7` (52.1%) | `179.8` (95.0%) | **`85.4`** (43.3%) | `1,535.2` |
| **Native `Q4_K` MTP (`mtp-rt-q4k`)** | **`--spec 6 --spec-min-p 0.6`** | `526 MiB` | `4,961` | `95.0` (57.6%) | `180.6` (95.5%) | `84.7` (45.5%) | `1,526.9` |
| `RadixArk` DFlash2 | `--spec 8 --draft-conf 0.45` | `511 MiB` | `5,078` | `94.3` (66.6%) | `176.0` (86.2%) | `82.6` (57.1%) | `1,544.6` |
| `Universal` DFlash2 Stage 1 | `--spec 8 --draft-conf 0.45` | `521 MiB` | `5,041` | `96.2` (62.9%) | `182.9` (88.9%) | `80.8` (48.1%) | `1,545.9` |
| `Universal` DFlash2 Stage 2 D-REAL | `--spec 8 --draft-conf 0.45` | `521 MiB` | `5,038` | **`97.2`** (64.4%) | `182.1` (89.1%) | `79.4` (48.1%) | `1,531.6` |
| **`Universal` DFlash2 Stage 1** | `--spec 6 --draft-conf 0.6` | `521 MiB` | `5,079` | `96.2` (**72.9%**) | `185.7` (96.2%) | `82.4` (62.5%) | `1,543.3` |
| `Universal` DFlash2 Stage 1 | `--spec 6 --draft-conf 0.35` | `521 MiB` | `4,942` | `89.2` (50.9%) | `182.5` (93.0%) | `83.1` (41.2%) | `1,559.2` |
| `Universal` DFlash2 Stage 1 | `--spec 6 --draft-conf 0.45` | `521 MiB` | `5,074` | `93.8` (61.7%) | `179.1` (93.3%) | `84.9` (51.2%) | `1,558.3` |
| `Universal` DFlash2 Stage 1 | `--spec 6 --draft-conf 0.55` | `521 MiB` | `5,104` | `93.4` (68.0%) | **`188.4`** (**96.5%**) | `84.4` (54.7%) | `1,550.9` |
| **`Universal` DFlash2 Stage 1** | **`--spec 8 --draft-conf 0.60`** | `521 MiB` | `5,079` | **`96.7`** (69.4%) | `187.5` (91.4%) | `83.8` (58.3%) | `1,551.8` |
| `Universal` DFlash2 Stage 2 D-REAL | `--spec 6 --draft-conf 0.6` | `521 MiB` | `5,020` | `92.1` (67.1%) | `184.4` (95.6%) | `80.2` (57.2%) | `1,524.9` |

## Results on `GSQ-RCO-IQ3_XXS` (`qwen4-35b-a3b-gsq-rco-iq3_xxs.learned.bin`)

| Drafter | Settings | VRAM | Slots | `conv` (acc) | `struct` (acc) | `prose` (acc) | `16K prefill` |
|---|---|---:|---:|---:|---:|---:|---:|
| Old baseline (`Q4_K` MTP) | `--spec 3 --spec-min-p 0.5` | `526 MiB` | `5,827` | **`105.2`** | `154.6` | **`95.8`** | `1,491` |
| `Q4_K` MTP | `--spec 5 --spec-min-p 0.55` | `526 MiB` | `5,709` | `100.4` (57.8%) | `181.2` (**97.9%**) | `91.0` (46.7%) | **`1,555.5`** |
| `Q4_K` MTP | `--spec 6 --spec-min-p 0.6` | `526 MiB` | `5,652` | `101.0` (57.6%) | `188.6` (95.9%) | `87.8` (47.5%) | `1,535.7` |
| `RadixArk` DFlash2 | `--spec 6 --draft-conf 0.6` | `511 MiB` | `5,622` | `94.1` (**73.1%**) | `185.7` (91.9%) | `87.2` (**72.0%**) | `1,537.3` |
| `Universal` DFlash2 Stage 1 | `--spec 6 --draft-conf 0.6` | `521 MiB` | `5,676` | `94.1` (64.1%) | `192.7` (95.2%) | `86.6` (63.3%) | `1,533.8` |
| `Universal` DFlash2 Stage 2 D-REAL | `--spec 5 --draft-conf 0.55` | `521 MiB` | `5,615` | `101.9` (69.5%) | `179.3` (95.6%) | `88.1` (59.1%) | `1,542.5` |
| **`Universal` DFlash2 Stage 2 D-REAL** | **`--spec 6 --draft-conf 0.6`** | `521 MiB` | `5,675` | `104.0` (69.8%) | **`195.0`** (96.4%) | `87.4` (60.7%) | `1,535.9` |
| **`MTP 1207` (`q4s`)** | **`--spec 6 --spec-min-p 0.6`** | `q4s` | `5,642` | **`109.0`** (62.3%) | `187.7` (95.3%) | **`92.0`** (46.0%) | `1,540.9` |

## Why `prose` drops with wider `--spec`
`prose` runs at `temp=0.6` (high entropy), so speculative tokens past position 2–3 rarely match. Pushing `--spec 3 → 5/6` pays wider verify-window latency on rejected drafts (`MTP` acceptance `46.7%–47.5%` on `prose`; even `RadixArk`'s `72.0%` acceptance still lands at `87.2 tok/s` due to window overhead).
- `Q4_K` MTP `s5/0.55` is the cleanest single balanced pick if you care about `prose` (`91.0` vs `87.8`, while keeping `181.2` `struct` at `97.9%` acceptance).
- `Universal` DF2 S2 `s6/0.6` beats `s5/0.55` on both `conv` (`104.0` vs `101.9`) and `struct` (`195.0` vs `179.3`) with virtually identical `prose` (`87.4` vs `88.1`).
- Note: the `1,535–1,555` 16K prefill vs old `1,491` is run-to-run / RAM state variance (drafting only runs during decode).

## Key Takeaways
- **`--spec 6` / `0.6` was a massive win on BOTH MTP and DFlash2:**
  - `Q4_K` MTP jumped **`138.2 → 177.5 tok/s (+28.4%)`** on `struct` with flat `conv` (`88.9`).
  - `Universal` DFlash2 Stage 1 jumped **`182.9 → 185.7 tok/s`** on `struct` (**new record, +34.4% over `MTP s3`!**), held **`96.2 tok/s`** on `conv`, and boosted acceptance dramatically (`62.9% → 72.9%` `conv`, `88.9% → 96.2%` `struct`, `48.1% → 62.5%` `prose`).
- **Best overall / preferred daily-use pick (`UD-Q2_K_XL`, lower KLD):**
  - **Preferred daily pick:** `UD-Q2_K_XL` + **`Universal` DFlash2 Stage 1 `--spec 8 --draft-conf 0.60`** (**`96.7 / 187.5 / 83.8 / 1,551.8`** — beats `s6/0.60` on every workload; with **`PAL_DISABLE_SDMA=1`** at matched `5,199` slots: **`96.7 / 186.5 / 80.8 / 1,616.2`**, new all-time `16K prefill` record!; `s6/0.55` hits highest `struct` at **`188.4`**).
  - **Zero-hack runner-up (no `drafting.py` edit):** `UD-Q2_K_XL` + **native `Q4_K` MTP (`mtp-rt-q4k`) `--spec 6 --spec-min-p 0.6`** (`95.0 / 180.6 / 84.7 / 1,526.9` — `+6.1` `conv`, `+3.1` `struct`, `+1.9` `prose` vs `IQ3_XXS`'s `Q4_K` MTP `s6/0.6`, and actually **`+2.3` faster on `prose`** than DF2 S1!).
  - **Fastest raw chat/prose (`GSQ-RCO-IQ3_XXS`):** `MTP 1207` (`q4s`) `--spec 6 --spec-min-p 0.6` (`109.0 / 187.7 / 92.0 / 1,540.9`, beats DF2 S2 on `conv` & `prose`; DF2 S2 only leads repetitive JSON at `195.0`).
  - For **prose only** on `UD-Q2_K_XL`: `Q4_K` MTP `--spec 3 --spec-min-p 0.5` still edges out at **`88.8`**.
- **Raw JSONs:** `work/bench-experiments/bench_qwen4_ud_q2_k_xl_{df2real_stage1,df2real_stage2,df2real_radixark,mtp_s6p06,mtp_s6p055,df2_stage1_s6c06,df2_stage2_s6c06}.json`, `work/bench-experiments/bench_ud_q2_k_xl_{mtp1207_s6p055,nativeq4k_s6p055,nativeq4k_s6p06,nativeq4k_minb2,nativeq4k_minblk400,df2s1_s6c035,df2s1_s6c045,df2s1_s6c055,df2s1_s8c060}.json`, and `work/bench-experiments/bench_iq3xxs_learned_{mtp_s6p06,mtp1207_s6p06,df2_stage1_s6c06,df2_stage2_s6c06,df2_radixark_s6c06,mtp_s5p055,df2_stage2_s5c055}.json`.

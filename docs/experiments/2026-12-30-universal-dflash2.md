# Experiment: `KyokoTanaami/Universal-Qwen4-35B-A3B-DFlash2`

**Date:** 2026-12-30 / 2026-12-31  
**Status:** Downloaded & SHA-256 verified; benchmark **in progress** (`task-12465`)

## Why we ran it
To test whether KyokoTanaami's newly trained universal **DFlash2** block-diffusion drafter (`stage1_bf16.pack` & online D-REAL `stage2_dreal_bf16.pack`) can beat the `526 MiB` `Q4_K` MTP drafter (`--spec 3`) on `UD-Q2_K_XL` (12 GiB RX 6800M, `gfx1031`). Notably, each DFlash2 pack is only **`396.6 MiB`** — **`130 MiB` smaller** than `mtp-rt-blk40`, freeing extra VRAM for expert cache slots.

## Downloaded files (`C:\Strata-local\dflash2\`)
All hashes verified against repo `README.md`:
- `universal-stage1.pack` (`396.6 MiB`): `5b064b51e1e9c2c1bded203130de5b6e04defe226075dfb3f603c0132d345e8e`
- `universal-stage2-dreal.pack` (`396.6 MiB`): `35c0fcb839608684a78d332a66ba23e1e2093f49115dfd5df02f9acebf70f2d4`
- `config.json`: `a4c2da2f9d899b8c67761200f10ec2bd51e571e10bd1734207c6fa411cdc1288`

## Strata CLI flags (from author's README)
```text
--draft dflash2 --draft-model <pack> --draft-conf 0.45 --draft-tap block-input --draft-fallback none --spec 8
```

## Results (`0.1.96-rdna2-hotfix` fork, `UD-Q2_K_XL`, own profile)

| Drafter | Size | Slots (`VRAM`) | `conv` | `struct` | `prose` | `16K prefill` |
|---|---|---|---:|---:|---:|---:|
| `Q4_K` MTP (`--spec 3`, ref) | `526 MiB` | `5,113` (`6.16 GiB`) | 89.1 | 138.2 | 88.8 | 1,552.8 |
| `DFlash2` Stage 1 (`--spec 8`, `conf=0.45`) | `396.6 MiB` | *pending* | *pending* | *pending* | *pending* | *pending* |
| `DFlash2` Stage 2 D-REAL (`--spec 8`, `conf=0.45`) | `396.6 MiB` | *pending* | *pending* | *pending* | *pending* | *pending* |

*Updated automatically once `task-12465` completes.*

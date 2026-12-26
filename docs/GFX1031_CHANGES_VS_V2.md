# Changes vs Fork V2 (`0.1.75.2`) & `0.1.89` (`gfx1031-port-0189`)

Branch `gfx1031-port-0196` rebases the `gfx1031` Windows HIP port onto **upstream `Niko1221/Strata@464a7bde8` (`v0.2.44` / engine `0.1.96`)**. Both `main` (`273191b5b`, Fork V2 daily driver) and `gfx1031-port-0189` (`37302126d`) are untouched.

---

## Headline Performance (`Pack2`, `262144` ctx, `--kv nvfp4`, `--vram-reserve-mib 1024`, 2K pre-warm)
| Metric | Fork V2 (`0.1.75.2`, `S19` ctrl) | `0.1.89` (`S20`) | `0.1.96` (`S23`, cap `@16K`) | **`0.1.96` (`S27`, uncapped LM, `2 MiB` LP)** | vs Fork V2 |
|---|---:|---:|---:|---:|---:|
| **Avg Uncached Prefill** | `1218.25 tok/s` | `1277.60 tok/s` | `1274.17 tok/s` | **`1303.72 tok/s`** | **`+85.47` (`+7.0%`)** |
| **Avg Decode** | `92.45 tok/s` | `93.15 tok/s` | **`94.52 tok/s`** | `93.67 tok/s` | **`+1.22` (`+1.3%`)** |
| Resident Expert Slots | `5885` | `5534` (`6.09 GiB`) | **`5730` (`6.31 GiB`)** | `5997` pin pairs (`2 MiB` LP) | — |
| `p3_code_8k` PP | `1636.3 tok/s` | `1782.9 tok/s` | **`1781.9 tok/s`** | `1771.4 tok/s` | **`+135.1 tok/s`** |
| `p4_cached_followup` Dec | `93.2 tok/s` | `92.7 tok/s` | **`99.4 tok/s`** | `97.7 tok/s` | **`+4.5 tok/s`** |
| `p5_thinking_low` Dec | `110.5 tok/s` | `112.1 tok/s` | `114.4 tok/s` | **`117.7 tok/s`** | **`+7.2 tok/s`** |
| `p6_ram_kv_24k` Dec | `91.6 tok/s` | `95.0 tok/s` | **`96.1 tok/s`** | `83.6 tok/s` *(S24: `96.3`)* | — |

- Follow-up `0.1.96` sweeps (`2 MiB` Large Pages verified active in `S23–S27`): `S24` uncapped LM `1279.80 / 91.93`, `S25` legacy V2 `EXPDEC R=2, MINB=2` `1303.30 / 90.55` (decode regression vs `R=1, MINB=4`), `S26` `--vram-reserve-mib 512` (clamped to `960 MiB` by `terminal/serve/qwen4_kind.py:621`) `1287.88 / 93.92`, `S27` elevated Admin `1303.72 / 93.67`.
- The gap vs. the historical `Fork V2` `1347.50 / 104.98` table row is explained by `0.1.96`'s `960 MiB` Windows WDDM reserve floor (`wddm_reserve_floor_mib`) vs `512 MiB` in V2 (`~500–580` extra VRAM expert slots).

---

## Commit Lineage (on top of `Niko1221/Strata@464a7bde8` = `v0.2.44` / `0.1.96`)
1. `40154a3f9` — Strata `0.1.89` RDNA2 Windows port, WDDM stability fixes, `nvfp4_kdec_lean.cuh`, multi-block argmax, `strata_mmq` + `dense_i8`, `spill_lm_auto` cap, and baked defaults (rebased cleanly onto `0.1.96`; resolved 2 files / 3 hunks in `gfx103_extra.hpp` and `prefill.cpp`).
2. `48a7c2f19` — `z_side` GDN gate overlap + `STRATA_TOPK_AUTO=1`.
3. `346774ad9` — `STRATA_GR_Q32_G=1`, lazy `EXPDEC` env init + `Q4_K`/`IQ4_XS` `expdec_down16_kernel` (`R=1, MINB=4`), `STRATA_HC_DOWNSK=8`, and `STRATA_HC_UPMIX16=1`.
4. `cb1ca26c0` — `STRATA_DEQUANT_WIDE=1` + `STRATA_PF_IQ_TJ=20` / `STRATA_PF_NL_TJ=20`.
5. `da3a6159e` — Wired `STRATA_PF_NOWIDEN=1` (`keep_f16_next()` / `kept_f16()` + direct FP16 GDN/HC readers).
6. `43c7bf3c8` — Kept `spill_lm_auto()` layer-major enabled on `_WIN32` (capped at `n <= 16384`), keeping upstream's `lm_hip` guard on non-Windows.
7. `7af2c5ab5` — Removed the obsolete `_WIN32` `n > 16384` cap in `spill_lm_auto()` (with `0.1.96`'s `8192`-token super-chunks, `p6_ram_kv_24k` jumped to **`1769.4` PP / `96.3` dec** and avg PP hit **`1279.80 tok/s`** in `S24`).

---

## New Upstream `0.1.96` (`v0.2.44`) Changes Picked Up vs `0.1.89`
333 upstream commits from `7c98495` (`0.1.89`) → `464a7bde8` (`v0.2.44` / `0.1.96`), including:
- **`0193e793e`** — `gfx103x: Q4_K down on the int8 prompt experts for Qwen4 (#10914)`
- **`b9ed8d218`** — `hip(win): submit the verify graph as soon as the launch helper has launched it (#11268)`
- **`74b5ae982`** — `prefill: cap layer-major max_grp_staged by staging ring and guard non-resident slots (#10724, #10780)` (with `_WIN32` `spill_lm_auto()` restored in `43c7bf3c8`)
- **`d79700b21`** — `prefill: restore every lent expert slot after a prompt in the partial layout (#11210)`
- **`da489eee1`** — `prefill: account for ple_raw_dev in bytes_needed_impl and sync ple_copy on relayout/idle`
- **`4cca98245`** — `unified startup pass: one whole-layer read feeds GPU cache and RAM complement (#11036)`
- **`1080bd06f`** — `spec/draft_policy: retry lookup window size overpriced by cold first rounds after 16 rounds (#11211)`
- **`974e0ff52`** — `core: fix CpuMoeMissPool mid-PCIe 10-20 GB/s DMA-only threshold (#11104)`
- **`5eedc4a7a`** — `core/kernels: PLE read-ahead, DFlash2 stream fallback, KV overflow bounds, and fatal GPU exit (#10560, #10735, #10587, #10775, #10738)`
- **`d9725c33f`** — `hip(rdna2): remove STRATA_PCIE_SIDE, VERIFY_ASYNC_LAUNCH, PAL_SDMA from gfx103 defaults (#10752, #10720)`

### Merge Conflict & Regression Notes (`0.1.89` → `0.1.96`)
- **`gfx103_extra.hpp`:** Kept our baked defaults + Windows `STRATA_VERIFY_ASYNC_LAUNCH=0` / `STRATA_VERIFY_DEVICE_HITS=1`, and dropped `STRATA_PCIE_SIDE` from defaults on all OSes to match `d9725c33f`.
- **`prefill.cpp` (`Prefill::idle()`):** Kept both `(m.ple_copy && ...)` (upstream) and `(m.sh_s && ...)` (our `z_side` stream).
- **`prefill.cpp` (`spill_lm_auto()`):** Upstream `74b5ae982` added `lm_hip ||`, which dropped `p3_code_8k` prefill from `1782 → 1687 tok/s`. Restored on `_WIN32` (`43c7bf3c8`) where `n <= 16384` prevents 24K WDDM thrash (`S22: 1236.62` → `S23: 1274.17` PP).
- **CMake build flag:** Must pass `-DSTRATA_PREFILL_MMQ=ON` explicitly (without it, `strata.exe` shrinks from `88.8 MB` → `72.7 MB` and falls back to the FP16 prompt path at `744.8 tok/s` PP).

---

## Ported Optimizations Carried Over from `0.1.89` (vs Fork V2 `0.1.75.2`)

### Decode Wins
- **`nvfp4_kdec_lean.cuh`** (`v_perm` NVFP4 unpack integrated into `qsa_decode_attn.cu`, bit-exact fp16).
- **Multi-block argmax** on `gfx1030`/`gfx1031`/`gfx1032` (`verify_kernels.cu`, MTP `argmax+prob` `0.115 → 0.021 ms`).
- **`STRATA_EXPDEC_R=1` + `STRATA_EXPDEC_MINB=4`** with lazy `expdec_ensure_env()` and `type 12` (`Q4_K`) / `type 23` (`IQ4_XS`) `expdec_down16_kernel`.
- **`STRATA_GR_Q32_G=1`** (vs upstream `2`), **`STRATA_EXP_MODE=0`**, **`STRATA_MMVQ_ROW=1`**, **`STRATA_HC_Q8=1`**, **`STRATA_TOPK_AUTO=1`**, and Windows **`STRATA_VERIFY_DEVICE_HITS=1`** (auto `pcie_frac = 0.00`).

### Prefill Wins
- **`STRATA_DEQUANT_WIDE=1`** (`Q4_K`, `Q5_K`, `Q6_K`, `IQ4_XS` 16-byte coalesced stores in `dequant_bf16.cu`).
- **`STRATA_PF_IQ_TJ=20` / `STRATA_PF_NL_TJ=20`**.
- **`STRATA_PF_NOWIDEN=1`** (`keep_f16_next()` / `kept_f16()` + direct FP16 GDN/HC readers).
- **`z_side` GDN gate overlap** on `m.sh_s`.
- **`STRATA_HC_DOWNSK=8` + `STRATA_HC_UPMIX16=1`** (`hcd_sk_kernel`, `gr_silu_inj_sk`, `gr_upmix16_kernel`).
- **Windows `spill_lm_auto()` cap** (`if (n > 16384) return false;`).

### Stability & Safety (Windows WDDM)
- `STRATA_VERIFY_ASYNC_LAUNCH=0` on Windows (avoids `0x119 VIDEO_SCHEDULER_INTERNAL_ERROR` on RX 6800M; left untested even after `b9ed8d218` until explicitly requested).
- `STRATA_ATTN_V3` removed from defaults (`--kv int8` unsupported; use `--kv nvfp4`).
- `STRATA_PCIE_SIDE`, `GPU_ENABLE_PAL_SDMA`, `STRATA_SH_STREAM`, and `STRATA_SIDE_MIXER` kept off on Windows.
- Null-checked `um.mixed` in `dense_i8.cu` and `mixed` in `gr_upmix16_kernel`.
- Tested with `--vram-reserve-mib 1024`, 2K pre-warm, and graceful `CTRL_BREAK_EVENT` shutdowns (`rc=0`, zero crashes).

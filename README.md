<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="bin/assets/notensorstrata-lockup-dark.svg">
    <img src="bin/assets/notensorstrata-lockup-light.svg" alt="NoTensorStrata (fork gfx1031)" width="420">
  </picture>
</p>

<h2 align="center">Engine <code>0.1.96</code> (<code>v0.2.44</code>) Windows / AMD RDNA2 Fork</h2>

<p align="center">
  <a href="https://github.com/Kickskii/Strata-gfx1031-fork/releases/tag/v0.1.96-rdna2"><b>Latest Release (<code>v0.1.96-rdna2</code>)</b></a> ·
  <a href="#how-to-run">How to Run</a> ·
  <a href="#branches">Branches</a> ·
  <a href="#benchmarks">Benchmarks</a> ·
  <a href="#what-this-fork-changes">What Changed</a> ·
  <a href="#credits--lineage">Credits</a> ·
  <a href="docs/GFX1031_WINDOWS_PORT.md">0.1.96 Guide</a> ·
  <a href="docs/GFX1031_CHANGES_VS_V2.md">Changes vs V2</a> ·
  <a href="docs/experiments/README.md">Phase 1 Experiments</a> ·
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue.svg" alt="MIT license" align="center"></a>
</p>

Windows 11 (`WDDM`) RDNA2 fork of Strata rebased onto **upstream [`Niko1221/Strata@464a7bde8`](https://github.com/Niko1221/Strata) (`v0.2.44` / engine `0.1.96`)**, tuned for **AMD Radeon RX 6800M (`gfx1031`, 12 GiB VRAM)** and **256K (`262144`) context with system-RAM 4-bit KV streaming (`--kv nvfp4`)**. All verified RDNA2 decode, prefill, and WDDM stability optimizations are baked in as defaults (zero manual kernel flags required).

> [!WARNING]
> **Do NOT use root `START-HERE.bat`, `UPDATE.bat`, or `setup.sh`!** Those inherited root scripts pull upstream stock release builds and do **not** run this fork's `0.1.96` `gfx1031` engine, `EXPDEC`, `--kv nvfp4`, or baked RDNA2 defaults.
>
> **Launch via [`bin/launch_fork.bat`](bin/launch_fork.bat)** (CLI) or [`Launch Strata (GUI).bat`](Launch%20Strata%20%28GUI%29.bat) / [`bin/StrataLauncher.exe`](bin/StrataLauncher.exe) *(in the pre-unpacked [`v0.1.96-rdna2`](https://github.com/Kickskii/Strata-gfx1031-fork/releases/tag/v0.1.96-rdna2) release zip, use the single unified `launch.bat`)*. Always pass **`--vram-reserve-mib 1024`** and **`--kv nvfp4`**. Do **not** use `--kv int8` (`STRATA_ATTN_V3` disabled; hung layer 1 on RX 6800M) or `STRATA_VERIFY_ASYNC_LAUNCH=1` (previously caused `0x119 VIDEO_SCHEDULER_INTERNAL_ERROR` BSODs on RX 6800M Windows WDDM).

---

## Branches

| Branch | Engine Base | Purpose |
|---|---|---|
| **`main`** | **`0.1.96` (`v0.2.44`) + Phase 1 (`1497df055`)** | Current tree (`k=8` default): `0.1.96` + Titus `v2.2` loop + `!loop_on` `#879` fix + `16 MiB` Windows HIP stack + unlocked `hip/gfx1031` DFlash2 + `PAL_DISABLE_SDMA=1` default + upgraded `StrataLauncher.exe` (`Phase1Setup.cs`) + [`docs/experiments/`](docs/experiments/README.md) *(no new Release cut after `v0.1.96-rdna2` yet)* |
| `experiment` | `0.1.96` (`v0.2.44`) + `k=16` (`736e701a9`) | Research branch preserving `q4_lite.hpp` `n_expert_used = 16` experiments & Phase 1 logs |
| `gfx1031-port-0196` | `0.1.96` (`v0.2.44`) | Clean `0.1.96` source-only port (no bundled binaries) |
| `gfx1031-port-0189` | `0.1.89` | Previous `0.1.89` port (`S20`: `1277.60` PP / `93.15` dec) |
| [`v2-0.1.75.2`](https://github.com/Kickskii/Strata-gfx1031-fork/tree/v2-0.1.75.2) | `0.1.75.2` | Legacy Fork V2 (`273191b5b`) preserved intact (includes multi-arch `gfx1030;gfx1031;gfx1032` binaries and legacy `engine/src` files) |

---

## Credits & Lineage

| Project | Contribution & Role |
|---|---|
| **[`Niko1221/Strata`](https://github.com/Niko1221/Strata)** | Core Strata engine (`v0.2.44` / `0.1.96`), QSA attention, pinned host-RAM expert & KV streaming, PLE streaming, MTP speculative decoding, `gfx103x` `Q4_K` down on `native_expert_i8` (`#10914`), unified startup pass (`#11036`), and Windows HIP verify graph submit (`#11268`) |
| **[`jstamagal/Strata-gfx1030`](https://github.com/jstamagal/Strata-gfx1030)** | RDNA2 (`gfx103x`) fork lineage: RDNA2 kernel switches, `STRATA_PREFILL_MMQ`, `STRATA_DENSE_I8`, and community RDNA2 PR stack ([`docs/RDNA2.md`](docs/RDNA2.md), [`docs/UPSTREAM_PRS.md`](docs/UPSTREAM_PRS.md)) |
| **[`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata)** | **`EXPDEC 2048x512`** fused MoE decode kernels (`expdec_gu_kernel`, `expdec_down16_kernel`), **`--kv nvfp4`** (unrotated E2M1 + UE4M3FN group-16 RDNA2 KV cache & gather kernels), and **`nvfp4_kdec_lean.cuh`** (`v_perm` unpack) |
| **`Kickskii/Strata-gfx1031-fork`** | Rebased the full Windows `gfx1031` port onto `0.1.89` → `0.1.96` (`v0.2.44`), wired `STRATA_DEQUANT_WIDE=1`, `STRATA_PF_NOWIDEN=1`, `z_side` GDN gate overlap, `STRATA_TOPK_AUTO=1`, `STRATA_HC_DOWNSK=8`, `STRATA_HC_UPMIX16=1`, multi-block argmax on `gfx103x`, WDDM safety fixes, Windows `spill_lm_auto()` cap, baked defaults in `gfx103_extra.hpp`, prebuilt `bin/` runtime, and `StrataLauncher.exe` |
| **[`Basalt`](https://github.com/jesdga95/basalt)** & **[`Caldera`](https://github.com/yassinsolim/caldera)** | Launcher UI layout reference and Share/Bench card inspiration; bundled SIL OFL fonts (`Onest`, `JetBrains Mono`, `Doto`) |

---

## How to Run

### Download Release (Recommended — Pre-unpacked)
Grab **[`v0.1.96-rdna2`](https://github.com/Kickskii/Strata-gfx1031-fork/releases/tag/v0.1.96-rdna2)** (`strata-0.1.96-rdna2-windows-x64-hip.zip`, `285.43 MiB`, multi-arch `gfx1030;gfx1031;gfx1032`):
- **Double-click `launch.bat`** to open **`NoTensorStrata (fork)`** (`bin\StrataLauncher.exe`), or run `launch.bat my_config.json 8179` for headless CLI mode.
- Bundled with pre-unpacked `strata.exe`, `strata-device.exe`, ROCm `10.2.0a20260930` / rocBLAS `5.8.0.efafc1c1` DLLs, `gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt` (80 rows / 63 solutions), `tune_rocblas.exe`, `enable_large_pages.*`, `strata-vision*.exe`, `bin\tests\`, and SIL OFL fonts (`Onest`, `JetBrains Mono`, `Doto`).
- **SHA-256 (`strata-0.1.96-rdna2-windows-x64-hip.zip`):** `25df9f7e68e157815b47d5aed0f39e9da18416105f55a5d9503a9bfca05c46a4`
- **SHA-256 (`bin/StrataLauncher.exe`, `372,224 B`):** `34af69dc0f2511802a66b54044ba793ee03e579ffb355548f7138e633f4c7d0f` (full list in `strata-0.1.96-rdna2-SHA256SUMS.txt`).

### From a Git Clone (`bin/`)
Everything needed to run is inside **[`bin/`](bin/)** (`0.1.96` `gfx1031` `strata.exe.zip` & `strata-device.exe`, ROCm `10.2.0a20260930` / rocBLAS `5.8.0.efafc1c1` DLLs, `gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt`, `tune_rocblas.exe`, `enable_large_pages.*`, parity tests, and carried-over `strata-vision*.exe` & `StrataLauncher.exe`).

### CLI Launch (`bin/launch_fork.bat`)
1. Clone this repository (or unpack a release archive). On first run, `launch_fork.bat` automatically extracts `bin\amd_comgr.dll.zip` and `bin\strata.exe.zip` (or run `bin\unpack_comgr.bat` manually).
2. Ensure Python 3.10+ with `terminal\requirements.txt` packages is available (or set `STRATA_PYTHON`).
3. Create a config JSON with your model paths and **recommended Windows WDDM args**:
   - `--vram-reserve-mib 1024`
   - `--kv nvfp4`
   - `--max-context 262144`
   - `--kv-resident 20480`
   - `--prefill 4096`
4. Launch:
   ```bat
   bin\launch_fork.bat my_config.json 8179
   ```
   `launch_fork.bat` automatically sets `STRATA_NO_PRESET=1`, `PYTHONUTF8=1`, and points `STRATA_ROCBLAS_TUNING` at `bin\gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt`. OpenAI-compatible API serves at `http://127.0.0.1:8179/v1`.

*(GUI launcher note: [`Launch Strata (GUI).bat`](Launch%20Strata%20%28GUI%29.bat) and [`bin/StrataLauncher.exe`](bin/StrataLauncher.exe) launch the redesigned **`NoTensorStrata (fork)`** 3-screen GUI (`Getting Started`, `Setup`, `Launched`) — featuring live GPU/VRAM/RAM detection, live per-item Path A folder check pills, always-visible `N-GRAM / PLE TABLE` selection (`Browse…` or **Run without n-gram**), `/codepage:65001` UTF-8 typography, `STRATA_GFX103_DEFAULTS` / `STRATA_PREFILL_LAYER_MAJOR` toggles, auto-YaRN at `512K`, WDDM safety guards, 2-pass Stop wipe animation, and built-in **Benchmark** + `1200×630` **Share Cards** (`SESSION PEAK`, `BENCHMARK`, and 6-edition Die Spec Card) with `Kickskii/Strata-gfx1031-fork` footer attribution. User walkthrough: [`docs/LAUNCHER_GUIDE.md`](docs/LAUNCHER_GUIDE.md); maintainer docs: [`tools/win_launcher/README.md`](tools/win_launcher/README.md). Hardware parity tests: `bin\tests\run_tests.bat`. Tuning for other cards: `bin\tune_rocblas.bat --to-cache`.)*

> **Compressed binaries in Git:** Because GitHub rejects files over `100 MiB`, [`bin/strata.exe.zip`](bin/strata.exe.zip) (`63.22 MiB` zip / `225,866,752 B` raw, multi-arch `gfx1030;gfx1031;gfx1032`), [`bin/amd_comgr.dll.zip`](bin/amd_comgr.dll.zip) (`42.25 MiB`), and [`bin/tests/hip_prefill_rocblas_gemm.exe.zip`](bin/tests/hip_prefill_rocblas_gemm.exe.zip) (`34.59 MiB`) are stored zipped and extracted automatically by `bin\launch_fork.bat`, `StrataLauncher.exe`, and `bin\unpack_comgr.bat`. SHA-256 checksums are recorded in [`bin/BUILD.json`](bin/BUILD.json).

---

## Test System Specs & Memory Bandwidth

All benchmarks in this repository were measured directly on the following laptop hardware (clean OS boot, Windows 11 IoT Enterprise LTSC Build `26300`, AMD Adrenalin `32.0.21045.29003`, AMD TheRock ROCm `10.2.0a20260930` / rocBLAS `5.8.0.efafc1c1`):

| Component | Spec & Directly Measured Bandwidth |
|---|---|
| **GPU (`gfx1031`)** | **AMD Radeon RX 6800M** — 20 WGPs (40 CUs), 12 GiB GDDR6 (`11,474 MiB` Windows WDDM budget), 192-bit bus; **Measured VRAM `hipMemcpyDtoD`: `321.46 GB/s`** *(96 MiB Infinity Cache on chip)* |
| **PCIe Link** | **Measured pinned `hipMemcpy` H→D / D→H:** **`7.03 GB/s` / `7.13 GB/s`** *(engine PCIe probe: `6.9–7.0 GB/s` → `pcie_frac 0.00` via `STRATA_VERIFY_DEVICE_HITS=1`)* |
| **CPU** | **AMD Ryzen 9 5980HX** — 8 physical cores / 16 logical threads, `16 MiB` L3 cache, AVX2 |
| **System RAM** | **32 GiB Dual-Channel DDR4 SO-DIMM (`2× Crucial CT16G4SFD832A.C16FN`, `31.4 GiB` usable)** — SMBIOS rated `3200 MT/s` / configured `3600 MT/s`; **Measured 8-thread AVX2 Read: `46.24 GB/s` · `memcpy` Copy: `42.40 GB/s` · STREAM Triad: `29.58 GB/s`** |
| **Model Under Test** | **`Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS`** (`Pack2`, `q4_lite` geometry, `trunk40`, 160M-row BF16 PLE ngram table, `mtp-rt-blk40` `--spec 3 --spec-min-p 0.5`, `--max-context 262144`) |

---

## Benchmarks

### Current `0.1.96` (`v0.2.44`) Bare-Config Comparison (`Pack2`, `262K` ctx, `--kv nvfp4`, `--vram-reserve-mib 1024`, 2K pre-warm)

Apples-to-apples runs using bare configs (no manual kernel flags; only `STRATA_RAM_KEEP_GIB=4`, `STRATA_ARENA_PIN_GIB=11`, and `STRATA_ROCBLAS_TUNING`):

| Engine / Run | Avg Uncached PP | Avg Decode | Resident Expert Cache | Notes |
|---|---:|---:|---|---|
| `Fork V2` (`0.1.75.2`, `S19` ctrl) | `1218.25 tok/s` | `92.45 tok/s` | `5885` slots | Control on same reserve/config |
| `0.1.89` (`S20`, yesterday) | **`1277.60 tok/s`** | `93.15 tok/s` | `5534` slots (`6.09 GiB`) | Previous port branch |
| `0.1.89` (`S21`, today) | `1265.47 tok/s` | `92.97 tok/s` | `5534` slots (`6.09 GiB`) | Same-day noise check |
| `0.1.96` (`S22`, MMQ, no LM) | `1236.62 tok/s` | `92.27 tok/s` | `5623` slots (`6.19 GiB`) | Before restoring `_WIN32` `spill_lm_auto()` |
| `0.1.96` (`S23`, MMQ + LM capped `@16K`) | `1274.17 tok/s` | **`94.52 tok/s`** | **`5730` slots (`6.31 GiB`)** | Best decode (`+196` slots vs `0.1.89`, `2 MiB` LP) |
| `0.1.96` (`S24`, MMQ + uncapped LM) | `1279.80 tok/s` | `91.93 tok/s` | `5704` slots (`6.28 GiB`) | Current `main` binary · `p6 24K`: **`1769.4` PP / `96.3` dec** |
| `0.1.96` (`S25`, uncapped LM, V2 `EXPDEC R=2/MINB=2`) | `1303.30 tok/s` | `90.55 tok/s` | `5997` pin pairs | Legacy V2 `EXPDEC` regressed decode (`p6` `82.0`); kept `R=1/MINB=4` |
| `0.1.96` (`S26`, `--vram-reserve-mib 512` → `960`*) | `1287.88 tok/s` | `93.92 tok/s` | `6054` pin pairs | `qwen4_kind.py:621` WDDM floor clamped `512 → 960` · `p4` dec **`104.1`** |
| **`0.1.96` (`S27`, uncapped LM, Admin / `2 MiB` LP)** | **`1303.72 tok/s`** | `93.67 tok/s` | `5997` pin pairs | **Peak `0.1.96` avg PP (`+7.0%` vs V2 `S19`) · `p5` `706.1 / 117.7`** |

*\*`0.1.96`'s `terminal/serve/qwen4_kind.py:621` enforces a `960 MiB` Windows WDDM reserve floor (`wddm_reserve_floor_mib`) on 12 GB discrete GPUs, clamping `--vram-reserve-mib 512` up to `960` (`+57` ranked pairs vs `1024 MiB`). All `S23–S27` logs confirmed `large pages (2097152 B, 22 pieces)` active.*

| Case | `0.1.96 S23` PP / Dec | `0.1.96 S24` PP / Dec | `0.1.96 S25` (`R=2`) PP / Dec | `0.1.96 S26` (`960`*) PP / Dec | `0.1.96 S27` (`LP`) PP / Dec | `Fork V2 S19` PP / Dec |
|---|---:|---:|---:|---:|---:|---:|
| `p1_short_direct` | **`103.7`** / `72.7` | `102.0` / `75.3` | `97.2` / `77.8` | `99.2` / `72.3` | `100.7` / **`81.1`** | `97.6` / `71.8` |
| `p2_prose_2k` | `975.8` / `91.4` | `924.5` / `93.8` | **`994.8`** / `90.3` | `963.7` / **`95.3`** | `991.1` / `88.8` | `933.6` / `90.6` |
| `p3_code_8k` | **`1781.9`** / `93.1` | `1780.6` / **`96.6`** | `1777.3` / `94.9` | `1764.7` / `90.5` | `1771.4` / `93.1` | `1636.3` / `97.0` |
| `p4_cached_followup` | **`155.9`** / `99.4` | `152.2` / `93.8` | `144.9` / `88.1` | `147.7` / **`104.1`** | `154.2` / `97.7` | `151.0` / `93.2` |
| `p5_thinking_low` | `675.6` / `114.4` | `644.7` / `95.8` | `688.3` / `110.2` | `682.1` / `109.1` | **`706.1`** / **`117.7`** | `646.8` / `110.5` |
| `p6_ram_kv_24k` | `1663.4` / `96.1` | **`1769.4`** / **`96.3`** | `1752.8` / `82.0` | `1741.1` / `92.2` | `1746.3` / `83.6` | `1656.4` / `91.6` |
| **Average** | `1274.17` / **`94.52`** | `1279.80` / `91.93` | `1303.30` / `90.55` | `1287.88` / `93.92` | **`1303.72`** / `93.67` | `1218.25` / `92.45` |

- Zero driver crashes / BSODs; clean graceful shutdown (`rc=0`).
- `S23` layer-major prefill (`p3_code_8k`): `11811 tokens in 1 super-chunk(s)`, `5731 expert blobs streamed (6785.2 MB)`, `3801 resident`.

### `32K → 512K` Needle Recall & Output Cleanliness (`0.1.96`, YaRN `2×`, `--kv nvfp4`)

*(Tested with `--max-context 524288 --rope-scaling yarn --rope-scale 2.0 --yarn-orig-ctx 262144 --kv nvfp4 --kv-resident 20480 --vram-reserve-mib 1024`, Turn 1 `max_tokens=128` asking for the passphrase only; Turn 2 confirmed the passphrase again in a follow-up question. See the optimized uncapped layer-major prefill/decode table below.)*

| Target | Prompt Tokens | Needle Depth | Found | Exact-Only | Lines | Words | Chars | Extra Chars / Lines | Gen Tok | Finish | Raw Output |
|---|---:|---:|---|---|---:|---:|---:|---:|---:|---|---|
| `32K` | `30,265` | `50%` | **True** | **True** | `1/1` | `1` | `27` | `0 / 0` | `13` | `stop` | `VERIFICATION-TAG-ALPHA-3107` |
| `64K` | `61,122` | `50%` | **True** | **True** | `1/1` | `1` | `27` | `0 / 0` | `13` | `stop` | `VERIFICATION-TAG-OMEGA-4917` |
| `128K` | `126,423` | `35%` | **True** | **True** | `1/1` | `1` | `27` | `0 / 0` | `13` | `stop` | `VERIFICATION-TAG-SIGMA-8324` |
| `256K` | `253,866` | `65%` | **True** | **True** | `1/1` | `1` | `27` | `0 / 0` | `13` | `stop` | `VERIFICATION-TAG-KAPPA-7159` |
| `512K` | `497,333` | `55%` | **True** | **True** | `1/1` | `1` | `27` | `0 / 0` | `13` | `stop` | `VERIFICATION-TAG-DELTA-6283` |

- **5/5 (`10/10` across both turns)** exact needle hits up to `497,333` tokens (`2×` YaRN).
- **Spotless output cleanliness at every depth:** no backticks, no preamble, no reasoning text (`reasoning_chars=0`), no leading/trailing whitespace or extra newlines — clean single-line `stop`.

#### Long-Context Prefill & Decode with Uncapped Layer-Major (`0.1.96`, `8,192`-tok super-chunks)

*(All runs use `--vram-reserve-mib 1024 --kv nvfp4 --kv-resident 20480` on RX 6800M. `32K–256K` ran at `--max-context 262144` comparing capped `@16K` default, `STRATA_SELECT_SIMT=2`, and uncapped `LM=1`; `512K` ran at `--max-context 524288 --rope-scaling yarn --rope-scale 2.0 --yarn-orig-ctx 262144` with a 200-token Turn 2 decode probe. The `n > 16384` `_WIN32` cap was removed in `7af2c5ab5`, so `LM` is now enabled automatically with zero env flags.)*

| Depth (Tokens) | Ctx Mode | Capped `@16K` PP | `SIMT=2` PP | **Uncapped `LM` PP** | **Δ PP vs Capped** | **Uncapped `LM` Decode** | Exact |
|---|---:|---:|---:|---:|---:|---:|---|
| `32K` (`30,265`) | `262K` | `1627.3` (`18.6s`) | `1613.8` | **`1692.0`** (`17.9s`) | **`+64.7` (`+4.0%`)** | `72.1 tok/s` *(13-tok T1)* | **True** |
| `64K` (`61,122`) | `262K` | **`1672.8`** (`36.5s`) | `1658.4` | `1653.4` (`37.0s`) | `-19.4` (`-1.2%`) | `74.2 tok/s` *(13-tok T1)* | **True** |
| `128K` (`126,423`) | `262K` | `1402.5` (`90.1s`) | `1396.9` | **`1597.5`** (`79.1s`) | **`+195.0` (`+13.9%`)** | `65.1 tok/s` *(13-tok T1)* | **True** |
| `256K` (`244,993`) | `262K` | `1136.1` (`215.6s`) | `1133.3` | **`1507.1`** (`162.6s`) | **`+371.0` (`+32.7%`)** | `67.6 tok/s` *(13-tok T1)* | **True** |
| **`512K` (`497,333`)** | **`512K` YaRN `2×`** | `801.7` (`620.4s`) | — | **`1322.6`** (`376.0s`) | **`+520.9` (`+65.0%`, `-4m 04s`!)** | **`58.6 tok/s`** *(200-tok T2; 13-tok T1: `42.4`)* | **True** |

- `STRATA_SELECT_SIMT=2` was slightly slower than `SIMT=1` at every depth (`-2.8` to `-14.4 tok/s`), so `STRATA_SELECT_SIMT=1` stays default.
- At `512K` (`497,333` tokens), Turn 2 cached `200`-token decode read `971.2 MiB` from pinned host RAM (`86.55%` KV VRAM hit, `80.3%` expert hit, `100/165` drafts accepted) and still hit `needle_ok=True` (`58.6 tok/s` vs `60.9 tok/s` before `LM=1`, within draft/hit variance).

### Historical `v2-0.1.75.2` Baseline (`0.1.79` Upstream vs V2 & 243K Needle Recall)

*(Measured on the legacy `v2-0.1.75.2` branch before `--vram-reserve-mib 1024` / bare-config standardization; `Fast` runs below used `MTP_HEAD_PROXY`, 2 MiB Large Pages, and a smaller VRAM reserve. Full raw logs: [`docs/bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/`](docs/bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/).)*

| Engine / Preset (`v2-0.1.75.2` study) | KV Mode | Avg Uncached PP | `p2` (2.1K) | `p3` (11.8K) | `p6` (24.1K) | Avg Decode | `p4` | `p5` | `p6` |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `Strata main` (`0.1.79`) default | `q4_0` | `623.67` | `546.0` | `758.0` | `787.0` | `84.68` | `84.8` | `103.6` | `85.9` |
| `Strata main` (`0.1.79`) `RDNA23` strict | `q4_0` | `657.23` | `589.8` | `813.1` | `817.2` | `83.33` | `95.4` | `94.9` | `80.1` |
| `Fork V2` (`Strict`) | `nvfp4` | `1088.17` | `865.1` | `1427.6` | `1384.4` | `97.42` | `100.5` | `118.6` | `104.0` |
| `Fork V2` (`MMQ+I8+nvfp4`) | `nvfp4` | `1182.72` | `964.4` | `1544.6` | `1517.2` | `101.13` | `100.4` | `126.0` | `108.7` |
| `Fork V2` (`Fast` + `EXPDEC_DOWN` + Large Pages) | `nvfp4` | `1347.50` | `1053.5` | `1809.5` | `1798.8` | `104.98` | `108.8` | `125.6` | `112.0` |

| 243K Needle-in-a-Haystack (`--kv-resident 20480`, `v2-0.1.75.2`) | `long_64k` | `long_128k` | `long_243k` | `long_243k_decode` | Exact Recall |
|---|---:|---:|---:|---:|---|
| `Strata main` (`0.1.79`, `q4_0`, 4 KB pages) | `764.8 / 68.3` | `752.1 / 59.7` | `713.0 / 71.6` | `66.0 tok/s` | **4 / 4** |
| `Fork V2` (`Fast`, `nvfp4`, 4 KB pages, `MTP_HEAD_PROXY=0`) | `1741.9 / 68.4` | `1680.4 / 66.5` | `1522.6 / 62.3` | `77.7 tok/s` | **4 / 4** |
| `Fork V2` (`Fast`, `nvfp4`, 2 MiB Large Pages) | `1742.8 / 69.3` | `1650.0 / 66.9` | `1506.3 / 65.9` | `77.5 tok/s` | **4 / 4** |

---

## What This Fork Changes

### Rebased onto `0.1.96` (`v0.2.44`) — Key Upstream Gains Included
333 upstream commits (`7c98495` → `464a7bde8`), including:
- `0193e793e` — `Q4_K` down on `native_expert_i8` for `gfx103x` (`#10914`)
- `b9ed8d218` — Windows HIP verify graph submit immediately after launch (`#11268`)
- `74b5ae982` — Layer-major `max_grp_staged` cap + non-resident slot guards (`#10724`, `#10780`), with `_WIN32` `spill_lm_auto()` restored (`n <= 16384`)
- `d79700b21` & `da489eee1` — Lent expert slot restoration (`#11210`) + `ple_raw_dev` accounting & `ple_copy` sync
- `4cca98245` — Unified startup pass (`#11036`)
- `1080bd06f`, `974e0ff52`, `5eedc4a7a` — Draft policy lookup retry, `CpuMoeMissPool` DMA threshold, PLE read-ahead, DFlash2 fallback, KV overflow bounds, fatal GPU exit
- `d9725c33f` — Removed `STRATA_PCIE_SIDE`, `STRATA_VERIFY_ASYNC_LAUNCH`, and `GPU_ENABLE_PAL_SDMA` from `gfx103` defaults

### Baked `gfx1031` Optimizations & WDDM Fixes (vs Fork V2 `0.1.75.2`)
- **Decode:** `nvfp4_kdec_lean.cuh` (`v_perm` NVFP4 unpack in `qsa_decode_attn.cu`), multi-block argmax on `gfx103x` (`0.115 → 0.021 ms`), `STRATA_EXPDEC_R=1` / `STRATA_EXPDEC_MINB=4` with lazy `expdec_ensure_env()` and `Q4_K`/`IQ4_XS` `expdec_down16_kernel`, `STRATA_GR_Q32_G=1`, `STRATA_EXP_MODE=0`, `STRATA_MMVQ_ROW=1`, `STRATA_HC_Q8=1`, `STRATA_TOPK_AUTO=1`, and Windows `STRATA_VERIFY_DEVICE_HITS=1` (auto `pcie_frac = 0.00`).
- **Prefill:** `STRATA_DEQUANT_WIDE=1` (16-byte coalesced stores for `Q4_K`/`Q5_K`/`Q6_K`/`IQ4_XS`), `STRATA_PF_IQ_TJ=20` / `STRATA_PF_NL_TJ=20`, `STRATA_PF_NOWIDEN=1` (`keep_f16_next()` / `kept_f16()` + direct FP16 GDN/HC readers), `z_side` GDN gate overlap on `m.sh_s`, `STRATA_HC_DOWNSK=8` + `STRATA_HC_UPMIX16=1`, and uncapped Windows `spill_lm_auto()` (uses `0.1.96`'s `8192`-token super-chunks across all long prompts).
- **Stability:** `STRATA_VERIFY_ASYNC_LAUNCH=0` on Windows, `STRATA_ATTN_V3` removed from defaults (`--kv nvfp4` only), `STRATA_PCIE_SIDE` / `GPU_ENABLE_PAL_SDMA` / `STRATA_SH_STREAM` / `STRATA_SIDE_MIXER` kept off on Windows, null-checks for `um.mixed` (`dense_i8.cu`) and `mixed` (`gr_upmix16_kernel`).

Full commit lineage and technical breakdown: **[`docs/GFX1031_CHANGES_VS_V2.md`](docs/GFX1031_CHANGES_VS_V2.md)**.

---

## Building from Source (`gfx1031`, Windows)

Requires Visual Studio Build Tools (`Desktop development with C++`), `CMake >= 3.24`, `Ninja`, `Git`, `Python >= 3.10`, and AMD TheRock ROCm (`10.2.0a20260930`).

> **Important:** Always pass **`-DSTRATA_PREFILL_MMQ=ON`** — leaving it `OFF` omits `moe_mmq.cu` / `moe_q4.cu` (`72.7 MB` vs `88.8 MB` binary) and falls back to the FP16 prompt path (`744.8 tok/s` avg PP).

```bat
cmake -G Ninja -S engine -B build-0196-gfx1031 -DCMAKE_BUILD_TYPE=Release ^
  -DSTRATA_GEOMETRY=q4_lite -DSTRATA_PREFILL_MMQ=ON ^
  -DSTRATA_ENABLE_HIP=ON -DSTRATA_ENABLE_CUDA=OFF -DSTRATA_BUILD_TESTS=OFF ^
  -DSTRATA_BUILD_SPLIT=OFF ^
  -DSTRATA_NATIVE_EXPERTS=ON -DSTRATA_PORTABLE=ON -DCMAKE_HIP_ARCHITECTURES=gfx1031 ^
  -DCMAKE_C_COMPILER=%ROCM_F%/lib/llvm/bin/clang.exe ^
  -DCMAKE_CXX_COMPILER=%ROCM_F%/lib/llvm/bin/clang++.exe ^
  -DCMAKE_HIP_COMPILER=%ROCM_F%/lib/llvm/bin/clang++.exe ^
  -DCMAKE_HIP_COMPILER_ROCM_ROOT=%ROCM_F% ^
  -DCMAKE_PREFIX_PATH=%ROCM_F% ^
  -DCMAKE_HIP_FLAGS="\"--rocm-path=%ROCM_F%\" \"--rocm-device-lib-path=%ROCM_F%/lib/llvm/amdgcn/bitcode\""
cmake --build build-0196-gfx1031 --target strata strata-device
```

---

## Documentation

- **[docs/GFX1031_WINDOWS_PORT.md](docs/GFX1031_WINDOWS_PORT.md)** — `0.1.96` (`v0.2.44`) quick start, build flags, and `S23` benchmarks
- **[docs/GFX1031_CHANGES_VS_V2.md](docs/GFX1031_CHANGES_VS_V2.md)** — Full changelog vs Fork V2 (`0.1.75.2`) and `0.1.89`
- **[bin/README.md](bin/README.md)** — Prebuilt runtime layout, SHA-256 notes, and CLI launch guide
- **[docs/GFX1031_FORK.md](docs/GFX1031_FORK.md)**, **[docs/LAUNCHER_GUIDE.md](docs/LAUNCHER_GUIDE.md)**, & **[tools/win_launcher/README.md](tools/win_launcher/README.md)** — Legacy `v2-0.1.75.2` deep dive, launcher user guide, and launcher maintainer docs
- **[docs/RDNA2.md](docs/RDNA2.md)**, **[docs/RDNA2_DEAD_ENDS.md](docs/RDNA2_DEAD_ENDS.md)**, & **[docs/UPSTREAM_PRS.md](docs/UPSTREAM_PRS.md)** — RDNA2 switch notes, dead ends, and community PR credits
- **[docs/](docs/README.md)** — General Strata architecture and model documentation ([MIT License](LICENSE))

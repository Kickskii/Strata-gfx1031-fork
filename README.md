<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="app/host/public/brand/strata-lockup-dark.svg">
    <img src="app/host/public/brand/strata-lockup-light.svg" alt="Strata" width="320">
  </picture>
</p>

<h2 align="center">Strata-gfx1031-fork (Windows / AMD RDNA2 Hybrid Fork)</h2>

<p align="center">
  <a href="#how-to-run"><b>How to Run (`StrataLauncher.exe`)</b></a> ·
  <a href="#test-system-specs--memory-bandwidth">System Specs</a> ·
  <a href="#benchmarks">Benchmarks</a> ·
  <a href="#what-this-fork-changes">What Changed</a> ·
  <a href="#credits--lineage">Credits &amp; Lineage</a> ·
  <a href="docs/GFX1031_FORK.md">Full Technical Docs</a> ·
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue.svg" alt="MIT license" align="center"></a>
</p>

Standalone RDNA2 (`gfx1030` / `gfx1031` / `gfx1032`) fork of Strata tuned for **Windows 11 (`WDDM`), AMD Radeon RX 6000 GPUs (prebuilt for `RX 6800 / 6800 XT / 6900 XT`, `RX 6700 XT / 6750 XT / 6800M`, and `RX 6600 / 6650 XT`; tested on `RX 6800M` `gfx1031`), and 256K (`262144`) context with system-RAM 4-bit KV streaming**.

> [!WARNING]
> **Do NOT use root `START-HERE.bat`, `UPDATE.bat`, or `setup.sh`!** Those inherited root scripts pull upstream release builds and do **not** run this fork's multi-arch RDNA2 engine, `EXPDEC`, `--kv nvfp4`, or RDNA2 settings.
>
> **Launch directly from [`bin/`](bin/) using [`bin/StrataLauncher.exe`](bin/StrataLauncher.exe)** (or [`bin/launch_fork.bat`](bin/launch_fork.bat) for CLI). Do not manually open `amd_comgr.dll.zip` / `strata.exe.zip` or run `strata.exe` standalone — `StrataLauncher.exe` unpacks compressed runtime binaries, auto-installs missing Python packages, and configures everything automatically.

This fork builds directly on [`jstamagal/Strata-gfx1030`](https://github.com/jstamagal/Strata-gfx1030)'s RDNA2 kernel work and integrates **`EXPDEC 2048x512`** and **`--kv nvfp4`** from [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata), alongside Windows `GSQ-RCO` fixes, prebuilt Windows HIP binaries in [`bin/`](bin/), and the native GUI launcher **`bin/StrataLauncher.exe`**. It is maintained independently for Windows/RDNA2 experiments and is not intended to be merged upstream into `Strata-gfx1030`.

---

---

## Current Release on `main`: **`0.1.96` (`v0.2.44`)** — `gfx1031` Windows HIP

`main` is now rebased onto upstream **`Niko1221/Strata@464a7bde8` (`v0.2.44` / engine `0.1.96`)** with all verified RDNA2 decode, prefill, and WDDM stability optimizations baked in as defaults (zero manual kernel flags required). The legacy Fork V2 (`0.1.75.2`) tree is preserved intact on branch [**`v2-0.1.75.2`**](https://github.com/Kickskii/Strata-gfx1031-fork/tree/v2-0.1.75.2) (`273191b5b`), and the clean source-only port lives on `gfx1031-port-0196` (`892e928ca`).

- **Prebuilt `0.1.96` binaries in `bin/`:** `strata.exe.zip` (`25.85 MB` zip / `88.8 MB` raw, `gfx1031`, `-DSTRATA_PREFILL_MMQ=ON`) and `strata-device.exe`. `StrataLauncher.exe`, `strata-vision*.exe`, `bin/rocm/`, and `bin/tests/` are carried over from `v2-0.1.75.2` while the launcher redesign is in progress.
- **Recommended Windows WDDM flags:** `--vram-reserve-mib 1024`, `--kv nvfp4`. Do **not** use `--kv int8` or `STRATA_VERIFY_ASYNC_LAUNCH=1` on RX 6800M.
- **Rebuild flag note:** Always pass `-DSTRATA_PREFILL_MMQ=ON` to CMake when building from source.
- **New docs:** [**`docs/GFX1031_WINDOWS_PORT.md`**](docs/GFX1031_WINDOWS_PORT.md) · [**`docs/GFX1031_CHANGES_VS_V2.md`**](docs/GFX1031_CHANGES_VS_V2.md)

### Verified Bare-Config `Pack2` Benchmark (`262K` ctx, `--kv nvfp4`, `--vram-reserve-mib 1024`, 2K pre-warm)

| Engine / Run | Avg Uncached PP | Avg Decode | Resident Expert Cache |
|---|---:|---:|---|
| `Fork V2` (`0.1.75.2`, `S19` ctrl) | `1218.25 tok/s` | `92.45 tok/s` | `5885` slots |
| `0.1.89` (`S20`, bare config) | **`1277.60 tok/s`** | `93.15 tok/s` | `5534` slots (`6.09 GiB`) |
| **`0.1.96` (`S23`, MMQ + Windows LM)** | **`1274.17 tok/s`** | **`94.52 tok/s`** | **`5730` slots (`6.31 GiB`)** |

*(The sections below document the full Fork V2 `0.1.75.2` lineage, hardware specs, historical `0.1.79` vs V2 comparisons, and 243K needle-in-a-haystack verification — kept intact for reference.)*

## Credits & Lineage

| Project | Contribution & Role |
|---|---|
| **[`Niko1221/Strata`](https://github.com/Niko1221/Strata)** | Core Strata engine (`0.1.75.2`), QSA attention, pinned host-RAM expert & KV streaming, PLE table streaming, MTP speculative decoding |
| **[`jstamagal/Strata-gfx1030`](https://github.com/jstamagal/Strata-gfx1030)** | RDNA2 (`gfx103x`) fork base: 59 RDNA2 kernel switches, `STRATA_PREFILL_MMQ`, `STRATA_DENSE_I8`, and community RDNA2 PR stack ([`docs/RDNA2.md`](docs/RDNA2.md), [`docs/UPSTREAM_PRS.md`](docs/UPSTREAM_PRS.md)) |
| **[`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata)** | **`EXPDEC 2048x512`** fused MoE decode kernels (`expdec_gu_kernel`, `expdec_down16_kernel`) and **`--kv nvfp4`** (unrotated E2M1 + UE4M3FN group-16 RDNA2 KV compression & gather kernels) |
| **`Kickskii/Strata-gfx1031-fork`** | Ported `fgroo/NoTensorStrata` `EXPDEC` & `--kv nvfp4` (with `STRATA_MTP_KV=nvfp4`) onto the `Strata-gfx1030` RDNA2 stack, added `GSQ-RCO` mixed-quant decode support, fixed Windows build/runtime bugs, validated 243K RAM-KV needle recall, and added **`bin/StrataLauncher.exe`** + prebuilt `gfx1031` runtime in **`bin/`** |

---

## How to Run

Everything you need to run is inside **[`bin/`](bin/)** (multi-arch `gfx1030;gfx1031;gfx1032` `strata.exe`, `strata-device.exe`, `tune_rocblas.exe`, `strata-vision.exe`, `strata-vision-hip.exe`, ROCm `10.2.0a20260930` / hipBLASLt `1.5.0` DLLs, `gfx1030/gfx1031/gfx1032` `.kpack` + Tensile libraries, parity tests, and `StrataLauncher.exe`). **Just double-click [`Launch Strata (GUI).bat`](Launch%20Strata%20(GUI).bat) or `bin\StrataLauncher.exe`:**

1. Clone this repository (or download the ready-to-run archive from **[Releases](https://github.com/Kickskii/Strata-gfx1031-fork/releases)**) and double-click **[`Launch Strata (GUI).bat`](Launch%20Strata%20(GUI).bat)** (or **[`bin\StrataLauncher.exe`](bin/StrataLauncher.exe)**).
2. **Select a preset:** `Fast (RDNA2 Hybrid Default)` for maximum throughput or `Strict (No Experimental / Exact)`, plus any individual KV / kernel / host-pinning toggles.
3. **Prepare or auto-fill your model files:** Click **`Prepare GGUF...`** if starting from a raw HuggingFace `*-00001-of-00002.gguf` shard, or click **`Auto-Detect...`** on an already-prepared folder to populate `--pack`, Trunk GGUF (`--native` / `--native-dense-gguf`), `--expert-profile`, and `--mtp` draft folder (then set `--ple-gguf` to your `ngram` shard-2 file).
4. **Automatic Python dependency check:** `strata.exe --serve` talks over stdio while [`terminal/serve/server.py`](terminal/serve/server.py) serves the Web UI and `/v1/chat/completions`. As long as Python 3.10+ is installed on Windows, **`StrataLauncher.exe` automatically checks and installs any missing `terminal\requirements.txt` packages** (`jinja2`, `numpy`, `pyyaml`, `regex`, `pillow`, `psutil`, `zstandard`, `requests`, `tqdm`, `colorama`) when clicking **`Start Server`** or **`Prepare GGUF...`** (falling back cleanly to `terminal\.venv` if system Python isn't writable), or you can click **`Setup .venv`** upfront.
5. Click **`Start Server`** (`amd_comgr.dll.zip` and `strata.exe.zip` are extracted automatically on first run if cloned from Git). When status turns **`READY http://127.0.0.1:8179/v1`**, click **`Open Chat UI`** or connect any OpenAI-compatible client to `http://127.0.0.1:8179/v1`.

*(CLI alternative once Python is configured: `bin\launch_fork.bat my_config.json 8179`. For `gfx1030` / `gfx1032` GPUs without a shipped `bin\gfx*-rocblas-*.txt` table, **`StrataLauncher.exe`** warns automatically and offers a one-click **`Tune rocBLAS`** button — or run `bin\tune_rocblas.bat --to-cache` from CLI. Hardware parity tests: `bin\tests\run_tests.bat`. Full walkthrough: **[docs/LAUNCHER_GUIDE.md](docs/LAUNCHER_GUIDE.md)**.)*

> **Note on compressed binaries in Git:** Because GitHub rejects files over `100 MiB`, Git-checked-in [`bin/amd_comgr.dll.zip`](bin/amd_comgr.dll.zip) (`42.25 MiB`), [`bin/strata.exe.zip`](bin/strata.exe.zip) (`48.26 MiB`), and [`bin/tests/hip_prefill_rocblas_gemm.exe.zip`](bin/tests/hip_prefill_rocblas_gemm.exe.zip) (`34.59 MiB`) are stored zipped and extracted automatically by `StrataLauncher.exe`, `launch_fork.bat`, `tests\run_tests.bat`, and [`bin/unpack_comgr.bat`](bin/unpack_comgr.bat). The **[GitHub Release](https://github.com/Kickskii/Strata-gfx1031-fork/releases)** zip contains all binaries already unpacked and ready to run.

---

## Test System Specs & Memory Bandwidth

All benchmarks in this repository were measured directly on the following laptop hardware (clean OS boot, Windows 11 IoT Enterprise LTSC Build `26300`, AMD Adrenalin `32.0.21045.29003`):

| Component | Spec & Directly Measured Bandwidth |
|---|---|
| **GPU (`gfx1031`)** | **AMD Radeon RX 6800M** — 20 WGPs (40 CUs), 12 GiB GDDR6 (`11,474 MiB` Windows WDDM budget), 192-bit bus; **Measured VRAM `hipMemcpyDtoD` bandwidth: `321.46 GB/s`** *(96 MiB Infinity Cache on chip)* |
| **PCIe Link** | **Measured pinned `hipMemcpy` H->D / D->H:** **`7.03 GB/s` / `7.13 GB/s`** *(engine PCIe probe: `7.0 GB/s` -> `pcie_frac 0.19`)* |
| **CPU** | **AMD Ryzen 9 5980HX** — 8 physical cores / 16 logical threads, `16 MiB` L3 cache, AVX2 |
| **System RAM** | **32 GiB Dual-Channel DDR4 SO-DIMM (`2x Crucial CT16G4SFD832A.C16FN`, `31.4 GiB` usable)** — SMBIOS rated **`3200 MT/s`** / configured **`3600 MT/s`** (`51.2 GB/s` / `57.6 GB/s` theoretical 128-bit dual-channel peak); **Measured 8-thread AVX2 Read: `46.24 GB/s` · `memcpy` Copy: `42.40 GB/s` · STREAM Triad: `29.58 GB/s`** |
| **Model Under Test** | **`Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS`** (`q4_lite` geometry, `trunk40-GSQ-RCO-IQ3_XXS.gguf`, 160M-row BF16 PLE ngram table, `mtp-rt-blk40` draft head `--spec 3 --spec-min-p 0.5`, `--max-context 262144`) |

---

## Benchmarks

### Upstream `Strata main` (`0.1.79`) vs `Strata-gfx1031-fork`

*(Upstream `0.1.79` `STRATA_RDNA23` was locally unlocked to recognize `RX 6800M` / `gfx1031` for `RDNA23` modes; `main0179_fast` also sets `KEEP_PCIE=1` and `NO_PF_SHARE=1` because upstream `RDNA23` without them halved 8-core RX 6800M prefill.)*

| Engine / Preset | KV Mode | Avg Uncached Prefill | `p2` (2.1K) | `p3` (11.8K) | `p6` (24.1K RAM KV) | Avg Decode | `p4` (12K Cached) | `p5` (Thinking Low) | `p6` (24K RAM KV) |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| **`Strata main` (`0.1.79`)** default | `q4_0` | 623.67 tok/s | 546.0 | 758.0 | 787.0 | 84.68 tok/s | 84.8 | 103.6 | 85.9 |
| **`Strata main` (`0.1.79`)** `RDNA23` strict | `q4_0` | 657.23 tok/s | 589.8 | 813.1 | 817.2 | 83.33 tok/s | 95.4 | 94.9 | 80.1 |
| **`Strata main` (`0.1.79`)** `RDNA23` tuned | `q4_0` | 641.92 tok/s | 567.7 | 785.4 | 809.5 | 82.28 tok/s | 84.4 | 93.8 | 87.9 |
| **`Strata-gfx1031-fork` (`Strict`)** | **`nvfp4`** | **1088.17 tok/s** | 865.1 | 1427.6 | 1384.4 | **97.42 tok/s** | 100.5 | 118.6 | 104.0 |
| **`Strata-gfx1031-fork` (`nvfp4` base)** | **`nvfp4`** | **1102.50 tok/s** | 936.2 | 1423.6 | 1377.8 | **102.67 tok/s** | 105.9 | 122.5 | **112.6** |
| **`Strata-gfx1031-fork` (`MMQ+I8+nvfp4`)** | **`nvfp4`** | **1182.72 tok/s** | 964.4 | **1544.6** | **1517.2** | **101.13 tok/s** | 100.4 | **126.0** | 108.7 |
| **`Strata-gfx1031-fork` (`Fast` initial)** | **`nvfp4`** | 1178.80 tok/s | 967.2 | 1540.9 | 1512.4 | 97.95 tok/s | 102.3 | 124.8 | 92.5 |
| **`Strata-gfx1031-fork` (`Fast` + `EXPDEC_DOWN`, `MTP_HEAD_PROXY=0`, Large Pages)** | **`nvfp4`** | **1347.50 tok/s** | 1053.5 | **1809.5** | **1798.8** | **104.98 tok/s** | **108.8** | **125.6** | 112.0 |
| **`Strata-gfx1031-fork` (`Fast` Default: `EXPDEC_DOWN` + 2-bit MTP Proxy + Large Pages)** | **`nvfp4`** | **1345.17 tok/s** | **1081.1** | 1798.2 | 1780.6 | **106.05 tok/s** | 108.3 | 120.7 | **117.8** |

- **Up to `+116.1%` (`2.16x`) faster average uncached prefill** vs upstream `Strata main` (`623.67 -> 1347.50 tok/s`, peaking at **`1809.5 tok/s`** at 11.8K tokens and **`1798.8 tok/s`** at 24.1K) and **`+74.5%`** even under non-experimental `Strict` mode.
- **Up to `+25.2%` faster average decode** (`84.68 -> 106.05 tok/s` in the default `Fast` preset; `104.98 tok/s` with `MTP_HEAD_PROXY=0`), **`+37.1%`** faster 24K RAM-KV decode (`85.9 -> 117.8 tok/s`), and **`126.0 tok/s`** peak thinking decode.
- **Exact verified output:** `STRATA_ROUTE_TAIL_SKIP=0` (no skipped tail experts), no verifier head screening, and uniform expert profile; MTP speculative decoding verifies every candidate draft token against the exact full verifier head.

### 243K Context & System-RAM KV Needle-in-a-Haystack (`--kv-resident 20480`)

| Configuration | `long_64k` (61.5K) | `long_128k` (127.1K) | `long_243k` (242.8K) | `long_243k_decode` (+200 gen) | KV VRAM Hit / RAM Read | Exact Needle Recall |
|---|---:|---:|---:|---:|---:|---|
| **`Strata main` (`0.1.79` default `q4_0`, 4 KB pages)** | 764.8 / 68.3 | 752.1 / 59.7 | 713.0 / 71.6 | 66.0 tok/s | 88.76% / 785.7 MiB | **4 / 4 (`True`)** |
| **`Fast` + `EXPDEC_DOWN` (`MTP_HEAD_PROXY=0`, 4 KB pages)** (`nvfp4`) | 1741.9 / 68.4 | **1680.4** / 66.5 | **1522.6** / 62.3 | **77.7 tok/s** | 89.06% / 744.6 MiB | **4 / 4 (`True`)** |
| **`Fast` + `EXPDEC_DOWN` (`MTP_HEAD_PROXY=0`, 2 MiB Large Pages)** (`nvfp4`) | **1758.2 / 73.1** | 1673.0 / 66.1 | 1518.5 / 65.1 | 75.1 tok/s | 89.05% / 781.3 MiB | **4 / 4 (`True`)** |
| **`Fast` Default (`2 MiB Large Pages` + `EXPDEC_DOWN` + 2-bit MTP Proxy)** (`nvfp4`) | 1742.8 / 69.3 | 1650.0 / 66.9 | 1506.3 / 65.9 | 77.5 tok/s | 88.71% / 770.5 MiB | **4 / 4 (`True`)** |

- **Long-context (`64K–243K`) vs upstream `0.1.79`:** Uncached prefill averages **`1633.03–1649.9 tok/s` vs `743.3 tok/s`** (**`2.22x`**, cutting 243K prefill time from `341.0s` down to `160.4s`), and `+200` 243K decode improves from `66.0` to **`77.5–77.7 tok/s` (`+17.4%`)**.

Raw JSON captures, `bench_ab.py`, and sanitized example configs: [`docs/bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/`](docs/bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/).

---

## What This Fork Changes

1. **Ported `--kv nvfp4` from [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata) (`fdb619f`, `2cb002e`):** Unrotated E2M1 + UE4M3FN group-16 RDNA2 KV compression (`144 B/head`, `576 B/cell`), skipping `fwht256_inplace_cuda`, plus `STRATA_MTP_KV=nvfp4` speculative draft support and `qsa_prompt_attn_rdna2` guard. Verified `0 / 4096` quantizer row diffs and `0 / 40960` gather diffs vs CPU reference.
2. **Ported `EXPDEC 2048x512` from [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata) (`fdb619f`):** Fused RDNA2 sparse MoE decode kernels (`Split<23>::apply_u`, `S27<12>::apply_u`, `EdGrid`, `expdec_gu_kernel`, `expdec_down16_kernel`) in [`iq_kernels.cu`](engine/src/kernels/cuda/iq_kernels.cu). Verified `0` differing outputs via `expdec_bench.exe`.
3. **Windows + `GSQ-RCO-IQ3_XXS` Fixes (`c90232d`):** Expanded `STRATA_D_FMTS` (`16, 17, 22, 29`) for mixed `GSQ-RCO` down-quants, defaulted `STRATA_SH_STREAM=0` on Windows for `--kv-resident` WDDM safety, parenthesized `(std::min)` in `pool.cpp` against Windows SDK `min` macro collisions, and quoted ROCm flags in [`build_windows.bat`](terminal/tools/hip/build_windows.bat).
4. **Native GUI Launcher (`bin/StrataLauncher.exe`) & 2 MiB Large Pages Helper (`641a9ff`):** Added [`tools/win_launcher/StrataLauncher.cs`](tools/win_launcher/StrataLauncher.cs) for one-click presets (`Fast` / `Strict`), model preparation (`Prepare GGUF...`) & auto-detect, all KV/kernel toggles, `.venv` setup helper, live logs, and a one-click **`Large Pages (Admin)`** helper ([`bin/enable_large_pages.bat`](bin/enable_large_pages.bat) / [`bin/enable_large_pages.ps1`](bin/enable_large_pages.ps1)) that grants `SeLockMemoryPrivilege` without needing `lanmanserver`.
5. **RDNA2 Wave32 Prompt Attention, DPP Reductions, 80-Row rocBLAS, `EXPDEC_DOWN`, & 2-bit MTP Draft Proxy (`440861b`..`641a9ff`):** Added Wave32 NVFP4 FDOT2 prompt attention (`qsa_prompt_attn_w32.cu`), DPP warp reductions in `native_mmvq.cu`, 80-row calibrated `gfx1031` rocBLAS tuning (`bin/gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt`), refactored `expdec_down16_kernel` (`EXPDEC_DOWN=1`, `DR=4`), parameterized the 2-bit MTP draft head proxy for `n_in=2048` + `gfx1031`, and empirically confirmed `--kv-resident 20480` outperforms `36864` on 12 GiB cards.

Full file-by-file breakdown & all environment toggles: **[`docs/GFX1031_FORK.md`](docs/GFX1031_FORK.md)**.

---

## Building from Source

Requires Visual Studio 2022 Build Tools (`Desktop development with C++`), `CMake >= 3.24`, `Ninja`, `Git`, and `Python >= 3.10` (`build_windows.bat` defaults to `gfx1030;gfx1031;gfx1032` and fetches AMD TheRock ROCm `10.2.0a20260930` wheels automatically into `.rocm-win`):

```bat
:: Defaults to STRATA_HIP_ARCHS=gfx1030;gfx1031;gfx1032 (override for single-arch build)
set STRATA_NO_VISION=1
set STRATA_NO_SPLIT=1
set STRATA_CMAKE_EXTRA=-DSTRATA_GEOMETRY=q4_lite -DSTRATA_PREFILL_MMQ=ON
terminal\tools\hip\build_windows.bat
```

To rebuild `bin\StrataLauncher.exe`: run `tools\win_launcher\build_launcher.bat`.

---

## Additional Documentation

- **[bin/README.md](bin/README.md)** & **[docs/LAUNCHER_GUIDE.md](docs/LAUNCHER_GUIDE.md)** — `StrataLauncher.exe` setup, persistent settings, model file selector, and verification tests
- **[docs/GFX1031_FORK.md](docs/GFX1031_FORK.md)** — Complete changes, strict vs fast toggles, Windows build & large-page setup
- **[docs/RDNA2.md](docs/RDNA2.md)** & **[docs/UPSTREAM_PRS.md](docs/UPSTREAM_PRS.md)** — Base RDNA2 switch breakdown & community PR credits
- **[docs/](docs/README.md)** — General Strata architecture and model documentation ([MIT License](LICENSE))

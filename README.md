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

Standalone RDNA2 (`gfx1031` / `gfx1030` / `gfx1032`) fork of Strata tuned for **Windows 11 (`WDDM`), 12 GiB RX 6000 GPUs (tested on RX 6800M), and 256K (`262144`) context with system-RAM 4-bit KV streaming**.

> [!WARNING]
> **Do NOT use root `START-HERE.bat`, `UPDATE.bat`, or `setup.sh`!** Those inherited root scripts pull upstream release builds and do **not** run this fork's `gfx1031` engine, `EXPDEC`, `--kv nvfp4`, or RDNA2 settings.
>
> **Launch directly from [`bin/`](bin/) using [`bin/StrataLauncher.exe`](bin/StrataLauncher.exe)** (or [`bin/launch_fork.bat`](bin/launch_fork.bat) for CLI). Do not manually open `amd_comgr.dll.zip` or run `strata.exe` standalone — `StrataLauncher.exe` unpacks `amd_comgr.dll.zip` and configures everything automatically.

This fork builds directly on [`jstamagal/Strata-gfx1030`](https://github.com/jstamagal/Strata-gfx1030)'s RDNA2 kernel work and integrates **`EXPDEC 2048x512`** and **`--kv nvfp4`** from [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata), alongside Windows `GSQ-RCO` fixes, prebuilt Windows HIP binaries in [`bin/`](bin/), and the native GUI launcher **`bin/StrataLauncher.exe`**. It is maintained independently for Windows/RDNA2 experiments and is not intended to be merged upstream into `Strata-gfx1030`.

---

## Credits & Lineage

| Project | Contribution & Role |
|---|---|
| **[`Niko1221/Strata`](https://github.com/Niko1221/Strata)** | Core Strata engine (`0.1.75.2`), QSA attention, pinned host-RAM expert & KV streaming, PLE table streaming, MTP speculative decoding |
| **[`jstamagal/Strata-gfx1030`](https://github.com/jstamagal/Strata-gfx1030)** | RDNA2 (`gfx103x`) fork base: 59 RDNA2 kernel switches, `STRATA_PREFILL_MMQ`, `STRATA_DENSE_I8`, and community RDNA2 PR stack ([`docs/RDNA2.md`](docs/RDNA2.md), [`docs/UPSTREAM_PRS.md`](docs/UPSTREAM_PRS.md)) |
| **[`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata)** | **`EXPDEC 2048x512`** fused MoE decode kernels (`expdec_gu_kernel`, `expdec_down16_kernel`) and **`--kv nvfp4`** (unrotated E2M1 + UE4M3FN group-16 RDNA2 KV compression & gather kernels) |
| **`Kickskii/Strata-gfx1031-fork`** | Ported `fgroo/NoTensorStrata` `EXPDEC` & `--kv nvfp4` (with `STRATA_MTP_KV=nvfp4`) onto the `Strata-gfx1030` RDNA2 stack, added `GSQ-RCO` mixed-quant decode support, fixed Windows build/runtime bugs, validated 243K RAM-KV needle recall, and added **`bin/StrataLauncher.exe`** + prebuilt `gfx1031` runtime in **`bin/`** |

---

## How to Run

Everything you need to run is inside **[`bin/`](bin/)** (`strata.exe`, `strata-device.exe`, ROCm `10.2.0a20260930` / hipBLASLt `1.5.0` DLLs, `gfx1031` Tensile libraries, parity tests, and `StrataLauncher.exe`). **Just use `bin\StrataLauncher.exe`:**

1. Clone this repository (or download and extract it) and double-click **[`bin\StrataLauncher.exe`](bin/StrataLauncher.exe)**.
2. **Select a preset:** `Fast (RDNA2 Hybrid Default)` for maximum throughput or `Strict (No Experimental / Exact)`, plus any individual KV / kernel / host-pinning toggles.
3. **Prepare or auto-fill your model files:** Click **`Prepare GGUF...`** if starting from a raw HuggingFace `*-00001-of-00002.gguf` shard, or click **`Auto-Detect...`** on an already-prepared folder to populate `--pack`, Trunk GGUF (`--native` / `--native-dense-gguf`), `--expert-profile`, and `--mtp` draft folder (then set `--ple-gguf` to your `ngram` shard-2 file).
4. **First-time Python setup for the HTTP / Web Chat Server:**
   `strata.exe --serve` talks over stdio while [`terminal/serve/server.py`](terminal/serve/server.py) serves the Web UI and `/v1/chat/completions`. If `terminal\.venv` is not set up yet (you only need Python 3.10+ installed on Windows), click **`Setup .venv`** inside `StrataLauncher.exe`.
5. Click **`Start Server`** (`amd_comgr.dll.zip` is extracted automatically the first time). When status turns **`READY http://127.0.0.1:8179/v1`**, click **`Open Chat UI`** or connect any OpenAI-compatible client to `http://127.0.0.1:8179/v1`.

*(CLI alternative once Python is configured: `bin\launch_fork.bat my_config.json 8179`. Hardware parity tests: `bin\tests\run_tests.bat`. Full walkthrough: **[docs/LAUNCHER_GUIDE.md](docs/LAUNCHER_GUIDE.md)**.)*

> **Note on `amd_comgr.dll` (`118.37 MiB`):** Because raw files over `100 MiB` cannot be pushed to GitHub and GitHub blocks Git LFS uploads on public forks, `amd_comgr.dll` is stored compressed once as [`bin/amd_comgr.dll.zip`](bin/amd_comgr.dll.zip) (`42.25 MiB`). `StrataLauncher.exe`, `launch_fork.bat`, `tests\run_tests.bat`, and [`bin/unpack_comgr.bat`](bin/unpack_comgr.bat) extract it automatically on first run.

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
| **`Strata-gfx1031-fork` (`Fast` preset)** | **`nvfp4`** | **1178.80 tok/s** | **967.2** | **1540.9** | **1512.4** | **97.95 tok/s** | **102.3** | **124.8** | 92.5 |

- **Up to `+89.6%` (`1.90x`) faster average uncached prefill** vs upstream `Strata main` (`623.67 -> 1182.72 tok/s`, peaking at **`1544.6 tok/s`**) and **`+65.6%`** even under non-experimental `Strict` mode.
- **Up to `+21.2%` faster average decode** (`84.68 -> 102.67 tok/s`), **`+31.1%`** faster 24K RAM-KV decode (`85.9 -> 112.6 tok/s`), and **`126.0 tok/s`** peak thinking decode.

### 243K Context & System-RAM KV Needle-in-a-Haystack (`--kv nvfp4 --kv-resident 20480`)

| Context Tier | Read / Reused Tokens | Prefill | Decode | KV VRAM Hit / RAM Read | Exact Needle Recall |
|---|---:|---:|---:|---:|---|
| `long_64k` | 61,500 / 0 | **1494.0 tok/s** | 70.4 tok/s | 84.29% / 61.7 MiB | `True` (`VERIFICATION-TAG-OMEGA-4917`) |
| `long_128k` | 127,113 / 0 | **1423.0 tok/s** | 67.0 tok/s | 81.5% / 80.4 MiB | `True` (`VERIFICATION-TAG-SIGMA-8324`) |
| `long_243k` | 242,832 / 0 | **1332.2 tok/s** | **75.9 tok/s** | 78.86% / 91.8 MiB | `True` (`VERIFICATION-TAG-KAPPA-7159`) |
| `long_243k_decode` | 63 / 242,844 | — | **75.5 tok/s** | 89.1% / 761.8 MiB | `True` (`VERIFICATION-TAG-KAPPA-7159`) |

Raw JSON captures, `bench_ab.py`, and sanitized example configs: [`docs/bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/`](docs/bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/).

---

## What This Fork Changes

1. **Ported `--kv nvfp4` from [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata) (`fdb619f`, `2cb002e`):** Unrotated E2M1 + UE4M3FN group-16 RDNA2 KV compression (`144 B/head`, `576 B/cell`), skipping `fwht256_inplace_cuda`, plus `STRATA_MTP_KV=nvfp4` speculative draft support and `qsa_prompt_attn_rdna2` guard. Verified `0 / 4096` quantizer row diffs and `0 / 40960` gather diffs vs CPU reference.
2. **Ported `EXPDEC 2048x512` from [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata) (`fdb619f`):** Fused RDNA2 sparse MoE decode kernels (`Split<23>::apply_u`, `S27<12>::apply_u`, `EdGrid`, `expdec_gu_kernel`, `expdec_down16_kernel`) in [`iq_kernels.cu`](engine/src/kernels/cuda/iq_kernels.cu). Verified `0` differing outputs via `expdec_bench.exe`.
3. **Windows + `GSQ-RCO-IQ3_XXS` Fixes (`c90232d`):** Expanded `STRATA_D_FMTS` (`16, 17, 22, 29`) for mixed `GSQ-RCO` down-quants, defaulted `STRATA_SH_STREAM=0` on Windows for `--kv-resident` WDDM safety, parenthesized `(std::min)` in `pool.cpp` against Windows SDK `min` macro collisions, and quoted ROCm flags in [`build_windows.bat`](terminal/tools/hip/build_windows.bat).
4. **Native GUI Launcher (`bin/StrataLauncher.exe`):** Added [`tools/win_launcher/StrataLauncher.cs`](tools/win_launcher/StrataLauncher.cs) for one-click presets (`Fast` / `Strict`), model file pickers & auto-detect, all KV/kernel toggles, `.venv` setup helper, and live server logs.
5. **12 GiB WDDM Tuning:** Empirically confirmed `--kv-resident 20480` outperforms `36864` (`72.2` vs `68.67 tok/s` avg across 64K–243K) by preserving `6,207` vs `6,119` VRAM expert cache slots.

Full file-by-file breakdown & all environment toggles: **[`docs/GFX1031_FORK.md`](docs/GFX1031_FORK.md)**.

---

## Building from Source

Requires Visual Studio 2022 Build Tools (`Desktop development with C++`), `CMake >= 3.24`, `Ninja`, `Git`, and `Python >= 3.10` (`build_windows.bat` automatically fetches AMD TheRock ROCm `10.2.0a20260930` wheels into `.rocm-win`):

```bat
set STRATA_HIP_ARCHS=gfx1031
:: Or target both RX 6800/6900 XT (gfx1030) and RX 6800M/6700 XT (gfx1031):
:: set STRATA_HIP_ARCHS=gfx1030;gfx1031
set STRATA_NO_VISION=1
set STRATA_NO_SPLIT=1
set STRATA_CMAKE_EXTRA=-DSTRATA_GEOMETRY=q4_lite -DSTRATA_PREFILL_MMQ=ON
terminal\tools\hip\build_windows.bat tests
```

To rebuild `bin\StrataLauncher.exe`: run `tools\win_launcher\build_launcher.bat`.

---

## Additional Documentation

- **[bin/README.md](bin/README.md)** & **[docs/LAUNCHER_GUIDE.md](docs/LAUNCHER_GUIDE.md)** — `StrataLauncher.exe` setup, persistent settings, model file selector, and verification tests
- **[docs/GFX1031_FORK.md](docs/GFX1031_FORK.md)** — Complete changes, strict vs fast toggles, Windows build & large-page setup
- **[docs/RDNA2.md](docs/RDNA2.md)** & **[docs/UPSTREAM_PRS.md](docs/UPSTREAM_PRS.md)** — Base RDNA2 switch breakdown & community PR credits
- **[docs/](docs/README.md)** — General Strata architecture and model documentation ([MIT License](LICENSE))

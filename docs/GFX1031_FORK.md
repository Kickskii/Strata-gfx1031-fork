# Strata on Windows RDNA2 (`gfx1031` Hybrid Fork)

This guide documents every change, kernel port, build fix, runtime toggle, and measured speedup in **`Kickskii/Strata-gfx1031-fork`** (`0.1.75.2` fork base + `GSQ-RCO` bring-up + [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata) `EXPDEC 2048x512` & `--kv nvfp4` ports + Windows HIP prebuilt runtime) for single-GPU RDNA2 laptops/desktops (`gfx1031` / `gfx1030` / `gfx1032`) on Windows 11 with 256K (`262144`) system-RAM KV streaming.

This repository is maintained independently for Windows/RDNA2 and does not target upstreaming back to `Strata-gfx1030`. Credits:

- **[`Niko1221/Strata`](https://github.com/Niko1221/Strata):** Core Strata engine, host-RAM KV/expert streaming, PLE streaming, MTP speculative decoding.
- **[`jstamagal/Strata-gfx1030`](https://github.com/jstamagal/Strata-gfx1030):** RDNA2 (`gfx103x`) fork base with 59 RDNA2 default/experimental kernel switches, MMQ prefill, `STRATA_DENSE_I8`, and community RDNA2 PRs ([`UPSTREAM_PRS.md`](UPSTREAM_PRS.md)).
- **[`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata):** **`EXPDEC 2048x512`** sparse MoE decode kernels and **`--kv nvfp4`** (unrotated E2M1 + UE4M3FN group-16 KV cache & gather kernels).

> **Measured on:** 1x AMD Radeon RX 6800M (`gfx1031`, 20 WGPs / 40 CUs, 192-bit GDDR6, 12 GiB VRAM / `11,474 MiB` Windows WDDM budget, measured **`321.46 GB/s`** VRAM copy `hipMemcpyDtoD`, **`7.03 / 7.13 GB/s`** pinned PCIe H->D / D->H), AMD Ryzen 9 5980HX (8c/16t AVX2, 16 MiB L3), **32 GiB Dual-Channel DDR4 SO-DIMM (`2x Crucial CT16G4SFD832A.C16FN`, `31.4 GiB` usable; SMBIOS rated `3200 MT/s`, configured `3600 MT/s`; measured 8-thread AVX2 Read `46.24 GB/s`, `memcpy` Copy `42.40 GB/s`, STREAM Triad `29.58 GB/s`)**, Windows 11 Build `26300`, Adrenalin `32.0.21045.29003`, AMD TheRock ROCm `10.2.0a20260930` (Clang `24.0.0git`, hipBLASLt `1.5.0`); model: **`Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS`** (`q4_lite` geometry, 160M-row BF16 PLE ngram table, `mtp-rt-blk40` speculative head `--spec 3 --spec-min-p 0.5`, `--max-context 262144`); workload: 6-prompt A/B suite + 64K/128K/243K needle-in-a-haystack (`docs/bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/`).

---

## 1. Benchmark Comparison: Upstream `Strata main` vs `Strata-gfx1031-fork`

All runs below compare **upstream `Niko1221/Strata` (`0.1.79` `main`)** against **`Kickskii/Strata-gfx1031-fork`** on the exact same model (**`Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS`**) on the same RX 6800M (`gfx1031`) Windows 11 machine cleanly post-reboot.

> **Upstream `Strata main` measurement note:** Stock upstream `0.1.79` restricts `STRATA_RDNA23` behind a hardware guard that excluded `RX 6800M` (`gfx1031`). For an apples-to-apples test of upstream's RDNA2/3 path, the hardware check in `0.1.79` was locally unlocked to recognize `RX 6800M` (`main0179_strict` and `main0179_fast`). Note also that enabling `STRATA_RDNA23=1` on upstream without `STRATA_RDNA23_KEEP_PCIE=1` and `STRATA_RDNA23_NO_PF_SHARE=1` dropped prefill on an 8-core AVX2 host (`364 tok/s`) and zeroed `pcie_frac`; those flags were set for `main0179_fast`.

### 6-Prompt Suite (`p1..p6`, `--max-context 262144`)

| Engine / Mode | KV Mode | Avg Uncached Prefill | `p2` (2.1K) Prefill | `p3` (11.8K) Prefill | `p6` (24.1K RAM KV) Prefill | Avg Decode | `p4` (12K Cached) Decode | `p5` (Thinking Low) Decode | `p6` (24K RAM KV) Decode |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| **`Strata main` (`0.1.79`)** default | `q4_0` | 623.67 tok/s | 546.0 | 758.0 | 787.0 | 84.68 tok/s | 84.8 | 103.6 | 85.9 |
| **`Strata main` (`0.1.79`)** `RDNA23` strict | `q4_0` | 657.23 tok/s | 589.8 | 813.1 | 817.2 | 83.33 tok/s | 95.4 | 94.9 | 80.1 |
| **`Strata main` (`0.1.79`)** `RDNA23` tuned | `q4_0` | 641.92 tok/s | 567.7 | 785.4 | 809.5 | 82.28 tok/s | 84.4 | 93.8 | 87.9 |
| **`Strata-gfx1031-fork` (`Strict`)** | **`nvfp4`** | **1088.17 tok/s** | 865.1 | 1427.6 | 1384.4 | **97.42 tok/s** | 100.5 | 118.6 | 104.0 |
| **`Strata-gfx1031-fork` (`nvfp4` base)** | **`nvfp4`** | **1102.50 tok/s** | 936.2 | 1423.6 | 1377.8 | **102.67 tok/s** | 105.9 | 122.5 | **112.6** |
| **`Strata-gfx1031-fork` (`MMQ+I8+nvfp4`)** | **`nvfp4`** | **1182.72 tok/s** | 964.4 | **1544.6** | **1517.2** | **101.13 tok/s** | 100.4 | **126.0** | 108.7 |
| **`Strata-gfx1031-fork` (`Fast` preset)** | **`nvfp4`** | **1178.80 tok/s** | **967.2** | **1540.9** | **1512.4** | **97.95 tok/s** | **102.3** | **124.8** | 92.5 |

**Net Improvement (`Strata main` `0.1.79` default -> `Strata-gfx1031-fork`):**
- **Average Uncached Prefill:** `623.67` -> **`1182.72 tok/s` (`+89.6%` / `1.90x`)**; **`+89.0%`** in the packaged `Fast` preset (`1178.80 tok/s`), peaking at **`1544.6 tok/s`** at 11.8K tokens and **`1517.2 tok/s`** at 24.1K tokens (`2.04x` on `p3_code_8k`).
- **Exact/Non-Experimental Strict Prefill:** `657.23` -> **`1088.17 tok/s` (`+65.6%`)**.
- **Decode Throughput:** `84.68` -> **`102.67 tok/s` (`+21.2%`)** on `nvfp4` base (`+19.4%` with `MMQ+I8+nvfp4`), peaking at **`126.0 tok/s`** on `p5_thinking_low` and **`112.6 tok/s`** during 24K host-RAM KV streaming (`+31.1%` over upstream `85.9 tok/s`).

### 243K Context (`262144` Max) & System-RAM KV Needle-in-a-Haystack

> **Measured on:** `Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS`, `--kv nvfp4 --max-context 262144 --kv-resident 20480` (`1.41 GiB` pinned host RAM KV store, `6,207` resident VRAM expert slots).

| Test Tier | Read / Reused Tokens | Prefill | Decode | KV VRAM Hit / RAM Read | Needle Recall (`exact passphrase`) |
|---|---:|---:|---:|---:|---|
| `long_64k` | 61,500 / 0 | **1494.0 tok/s** | 70.4 tok/s | 84.29% / 61.7 MiB | `True` (`VERIFICATION-TAG-OMEGA-4917`) |
| `long_128k` | 127,113 / 0 | **1423.0 tok/s** | 67.0 tok/s | 81.5% / 80.4 MiB | `True` (`VERIFICATION-TAG-SIGMA-8324`) |
| `long_243k` | 242,832 / 0 | **1332.2 tok/s** | **75.9 tok/s** | 78.86% / 91.8 MiB | `True` (`VERIFICATION-TAG-KAPPA-7159`) |
| `long_243k_decode` | 63 / 242,844 | — | **75.5 tok/s** | 89.1% / 761.8 MiB | `True` (`VERIFICATION-TAG-KAPPA-7159`) |

---

## 2. What Was Changed, Why, and What It Did

### A. Inherited `Strata-gfx1030` RDNA2 Foundation ([RDNA2.md](RDNA2.md))
Carries the 59 default RDNA2 (`gfx103x`) switches, `STRATA_PREFILL_MMQ` (RDNA2 matrix-less MMQ prefill tiling), and `STRATA_DENSE_I8` (`v_dot4_i32_i8` dense W8A8 prompt projections). Without these, `Strata main` falls back to generic scalar/FP16 paths that saturate around `~624 tok/s` prefill on RX 6800M.

### B. Windows + `GSQ-RCO-IQ3_XXS` Bring-up Fixes (`c90232d`)
| File | Change | Why It Was Needed | Effect |
|---|---|---|---|
| [`engine/src/kernels/cuda/iq_kernels.cu`](../engine/src/kernels/cuda/iq_kernels.cu) | Added `X(16) X(17) X(22) X(29)` (`IQ2_XXS`, `IQ2_XS`, `IQ2_S`, `IQ1_M`) to `STRATA_D_FMTS` | `Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS` mixes down-projection quant formats across layers not listed in `Strata-gfx1030`'s `STRATA_D_FMTS` macro | Eliminated missing-format failures on mixed `GSQ-RCO` checkpoints |
| [`engine/src/core/arch_defaults.cpp`](../engine/src/core/arch_defaults.cpp) | Set `STRATA_SH_STREAM` default to `"0"` on Windows (`windows ? "0" : "1"`) | Keeping the shared expert on a separate async stream on Windows WDDM interacts poorly with `--kv-resident` + pinned host-RAM KV initialization | Stable WDDM startup & CUDA/HIP graph capture with `--kv-resident` |
| [`engine/src/kernels/cpu/pool.cpp`](../engine/src/kernels/cpu/pool.cpp) | Changed `std::min(i, n)` -> `(std::min)(i, n)` | Windows SDK `<minwindef.h>` defines `min` as a C preprocessor macro unless parenthesized | Clean Windows Clang-CL / MSVC header compilation |
| [`terminal/tools/hip/build_windows.bat`](../terminal/tools/hip/build_windows.bat) | Quoted `--rocm-path=...` and `--rocm-device-lib-path=...` inside `-DCMAKE_HIP_FLAGS` | Unquoted CMake HIP flags broke compilation when the repo path contained spaces | Clean Ninja + ROCm Clang builds in any directory |

### C. Ported `--kv nvfp4`: Unrotated RDNA2 4-Bit KV Cache (`fdb619f`, `2cb002e`)
*Ported from [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata) onto the [`jstamagal/Strata-gfx1030`](https://github.com/jstamagal/Strata-gfx1030) base across 17 files (`+1,232 / -74` lines).*

- **Why:** Standard `--kv q4_0` runs a Fast Walsh-Hadamard transform (`fwht256_inplace_cuda`) on K/V states prior to quantization/dequantization. On RDNA2 (`gfx1031`), unrotated **E2M1 + UE4M3FN group-16** KV encoding (`144 B/head`, `576 B/cell` for `head_dim=256, kv_heads=2`) stores 4-bit KV in the exact same memory footprint while eliminating rotation work on both prefill writes and streamed decode reads.
- **Files:**
  - New: [`kv_nvfp4.hpp`](../engine/include/strata/kernels/kv_nvfp4.hpp), [`nvfp4_rdna2.cuh`](../engine/src/kernels/cuda/nvfp4_rdna2.cuh), [`kv_nvfp4.cu`](../engine/src/kernels/cuda/kv_nvfp4.cu), [`tests/hip/nvfp4_rdna2.cpp`](../engine/tests/hip/nvfp4_rdna2.cpp) (`LANGUAGE HIP` property set in [`strata_gpu_engine.cmake`](../engine/cmake/strata_gpu_engine.cmake))
  - Wired: `kKvNvfp4 = 4` across [`kv_stream.hpp`](../engine/include/strata/kernels/kv_stream.hpp), [`kv_stream.cu`](../engine/src/kernels/cuda/kv_stream.cu), [`qsa_decode_attn.hpp`](../engine/include/strata/kernels/qsa_decode_attn.hpp), [`qsa_decode_attn.cu`](../engine/src/kernels/cuda/qsa_decode_attn.cu) (`load8_nvfp4`, `KV_MODE == 4`, `qsa_prompt_attn_rdna2` fallback guard), [`layer.hpp`](../engine/include/strata/core/layer.hpp), [`layer.cpp`](../engine/src/core/layer.cpp), [`conversation_snapshot.cpp`](../engine/src/core/conversation_snapshot.cpp), [`verify.cpp`](../engine/src/core/verify.cpp), [`mtp.cpp`](../engine/src/core/mtp.cpp) (including `STRATA_MTP_KV=nvfp4`), [`prefill.cpp`](../engine/src/prefill/prefill.cpp) (`stage` alloc + `kv_append_nvfp4`), and [`generate.cpp`](../engine/src/program/generate.cpp) (`--kv nvfp4` / `--kv fp4`).
- **Parity Verification (`bin/tests/hip_nvfp4_rdna2.exe` on RX 6800M):**
  - `E2M1 256/256 bit-exact errors: 0`, `E4M3 254/254 bit-exact errors: 0`
  - `dot8 kernel vs scalar reference: 0 / 64 cells off, worst rel 1.79e-06`
  - `quantizer: 0 of 4096 K/V rows differ from the nearest-table reference (0 bytes)`
  - `gather: 0 of 40960 values differ from the CPU decode`
- **Measured Effect:** Pushed 24K (`p6_ram_kv_24k`) decode to **`112.6 tok/s`** and enabled **4/4 needle recall at 243K context (`75.5 tok/s` decode)**.

### D. Ported `EXPDEC 2048x512`: Fused Decode MoE Expert GEMV (`fdb619f`)
- **Why:** `Qwen4-35B-A3B` (`n_embd=2048, n_ff=512`) decodes small batches of active sparse experts per token. Porting [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata)'s fused `EXPDEC` kernels (`Split<23>::apply_u`, `S27<12>::apply_u`, `EdGrid<12>/<23>`, `ed_gu_rows<..., XB>`, `expdec_gu_kernel`, `ed_down16_rows`, `expdec_down16_kernel`, and dispatchers in [`iq_kernels.cu`](../engine/src/kernels/cuda/iq_kernels.cu)) cuts launch overhead and improves RDNA2 memory coalescing on gate/up and down expert matrices.
- **Measured Effect:**
  - Verified bit-identical choices via `expdec_bench.exe` (`ok (0 choice comparisons differ)`).
  - Under **Strict** mode, `STRATA_EXPDEC=1` + `STRATA_EXPDEC_DOWN=1` gives clean decode uplift (`100.5 tok/s` cached, `118.6 tok/s` thinking, `104.0 tok/s` at 24K).
  - Under **Fast** mode (`STRATA_PREFILL_MMQ=1` + `STRATA_DENSE_I8=1`), `STRATA_EXPDEC=1`, `STRATA_EXPDEC_DOWN=0`, `STRATA_EXPDEC_R=2`, `STRATA_EXPDEC_MINB=2` achieved peak thinking decode (**`124.8–126.0 tok/s`**) and **`1540.9–1544.6 tok/s`** prefill.

### E. `--kv-resident 20480` vs `36864` on a 12 GiB WDDM Card
On `RX 6800M` (`11,474 MiB` WDDM budget), reserving extra VRAM for resident KV cells (`--kv-resident 36864` vs `20480`) steals VRAM from the GPU expert cache (`6207` slots -> `6119` slots, **`-88` resident experts**). Even though KV VRAM hit rate at 243K rose from `89.1%` to `92.18%`, decoding slowed from **`72.2` -> `68.67 tok/s`** average (`75.5 -> 71.1 tok/s` at 243K). **`--kv-resident 20480` is optimal on 12 GiB cards.**

---

## 3. Recommended Presets (`Fast / Experimental` vs `Strict`)

Example configs and the A/B runner live in [`bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/`](bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/).

| Setting | `Strict` (No experimental / int8 approx) | `Fast` (Maximum RX 6800M throughput) |
|---|---|---|
| CLI KV flags | `--kv nvfp4 --kv-resident 20480 --max-context 262144 --vram-reserve-mib 256` | Same |
| `STRATA_GFX103X_EXPERIMENTAL` | `0` | unset (enabled) |
| `STRATA_PREFILL_MMQ` | off | `1` |
| `STRATA_DENSE_I8` / `_UPMIX` / `_F32O` | `0` | `1` / `1` / `1` |
| `STRATA_EXPDEC` / `_DOWN` | `1` / `1` | `1` / `0` (`STRATA_EXPDEC_R=2`, `STRATA_EXPDEC_MINB=2`) |
| Always-on safe flags | `STRATA_ROUTE_WIN=1`, `STRATA_HC_Q8=1`, `STRATA_TSUM=1`, `STRATA_CVEC_FUSE=1`, `STRATA_ROUTE_TAIL_SKIP=0`, `STRATA_RAM_KEEP_GIB=4`, `STRATA_ARENA_PIN_GIB=11` | Same |

---

## 4. How to Run (`bin\`) & Rebuilding on Windows

### Recommended: GUI Launcher (`bin\StrataLauncher.exe`)
[`bin/`](../bin/) contains the compiled Windows HIP runtime (`strata.exe`, `strata-device.exe`, `amdhip64_7.dll`, compressed `amd_comgr.dll.zip`, `rocm/bin/*`, parity tests, and [`StrataLauncher.exe`](../bin/StrataLauncher.exe)). Full setup walkthrough: **[`LAUNCHER_GUIDE.md`](LAUNCHER_GUIDE.md)**. **Double-click `bin\StrataLauncher.exe` to configure and launch:**

1. Pick **`Fast (RDNA2 Hybrid Default)`** or **`Strict (No Experimental / Exact)`** (or adjust any KV / kernel toggle individually).
2. Click **`Auto-Detect Folder...`** or **`Browse...`** to pick `--pack`, Trunk GGUF (`--native` / `--native-dense-gguf`), `--ple-gguf`, optional `--expert-profile`, and optional `--mtp`.
3. Click **`Setup .venv`** once if you have not yet installed [`terminal/requirements.txt`](../terminal/requirements.txt) packages for `terminal/serve/server.py`.
4. Click **`Start Server`** (`amd_comgr.dll.zip` is extracted automatically if missing), then click **`Open Chat UI`** when ready at `http://127.0.0.1:8179/v1`.

CLI alternative (with a saved JSON config):
```bat
bin\launch_fork.bat my_config.json 8179
```

Hardware kernel parity suite:
```bat
cd bin\tests
run_tests.bat
```

To rebuild `bin\StrataLauncher.exe`:
```bat
tools\win_launcher\build_launcher.bat
```

### Building from Source (`gfx1031` or `gfx1030;gfx1031`)
Requires Visual Studio 2022 Build Tools (`Desktop development with C++`), `CMake >= 3.24`, `Ninja`, `Git`, and `Python >= 3.10` (`build_windows.bat` downloads AMD's TheRock ROCm `10.2.0a20260930` wheels automatically into `.rocm-win`):

```bat
set STRATA_HIP_ARCHS=gfx1031
:: Or include desktop RDNA2 GPUs (RX 6800 / 6900 XT): set STRATA_HIP_ARCHS=gfx1030;gfx1031
set STRATA_NO_VISION=1
set STRATA_NO_SPLIT=1
set STRATA_CMAKE_EXTRA=-DSTRATA_GEOMETRY=q4_lite -DSTRATA_PREFILL_MMQ=ON
terminal\tools\hip\build_windows.bat tests
```

### Optional Windows Large Pages (`SeLockMemoryPrivilege`)
If startup logs show `large pages refused ... VirtualAlloc error 1314`, granting your Windows account **"Lock pages in memory"** (`secpol.msc` -> `Local Policies -> User Rights Assignment`) and rebooting lets Strata back the pinned `~11.3 GiB` host expert arena with 2 MiB large pages instead of 4 KB pages.

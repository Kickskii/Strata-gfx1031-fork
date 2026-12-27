> [!NOTE]
> This document covers the **Fork V2 (`0.1.75.2`)** baseline, preserved on branch `v2-0.1.75.2` (`273191b5b`). For the current **`0.1.96` (`v0.2.44`)** port on `main`, see [`GFX1031_WINDOWS_PORT.md`](GFX1031_WINDOWS_PORT.md) and [`GFX1031_CHANGES_VS_V2.md`](GFX1031_CHANGES_VS_V2.md).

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
| **`Strata-gfx1031-fork` (`Fast` initial)** | **`nvfp4`** | **1178.80 tok/s** | 967.2 | 1540.9 | 1512.4 | 97.95 tok/s | 102.3 | 124.8 | 92.5 |
| **`Strata-gfx1031-fork` (`Fast` + W32 FDOT2 + DPP + 80-row rocBLAS)** | **`nvfp4`** | **1313.55 tok/s** | 1032.1 | 1790.0 | 1743.3 | 100.65 tok/s | 107.4 | 118.9 | 105.5 |
| **`Strata-gfx1031-fork` (`Fast` + `EXPDEC_DOWN`, `MTP_HEAD_PROXY=0`, Large Pages)** | **`nvfp4`** | **1347.50 tok/s** | 1053.5 | **1809.5** | **1798.8** | **104.98 tok/s** | **108.8** | **125.6** | 112.0 |
| **`Strata-gfx1031-fork` (`Fast` Default: `EXPDEC_DOWN` + 2-bit MTP Proxy + Large Pages)** | **`nvfp4`** | **1345.17 tok/s** | **1081.1** | 1798.2 | 1780.6 | **106.05 tok/s** | 108.3 | 120.7 | **117.8** |

**Net Improvement (`Strata main` `0.1.79` default -> `Strata-gfx1031-fork`):**
- **Average Uncached Prefill:** `623.67` -> **`1347.50 tok/s` (`+116.1%` / `2.16x`)** (`1345.17 tok/s` in default `Fast`), peaking at **`1809.5 tok/s`** at 11.8K tokens (`2.39x` on `p3_code_8k`) and **`1798.8 tok/s`** at 24.1K tokens.
- **Exact/Non-Experimental Strict Prefill:** `657.23` -> **`1088.17 tok/s` (`+65.6%`)**.
- **Decode Throughput:** `84.68` -> **`106.05 tok/s` (`+25.2%`)** in default `Fast` (`+24.0%` at `104.98 tok/s` with `MTP_HEAD_PROXY=0`), peaking at **`125.6–126.0 tok/s`** on `p5_thinking_low` and **`117.8 tok/s`** during 24K host-RAM KV streaming (`+37.1%` over upstream `85.9 tok/s`).

### 243K Context (`262144` Max) & System-RAM KV Needle-in-a-Haystack

> **Measured on:** `Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS`, `--max-context 262144 --kv-resident 20480` (`1.41 GiB` pinned host RAM KV store, `~6,226–6,287` resident VRAM expert slots). Upstream `0.1.79` (`q4_0`) vs Fork `4 KB` / `2 MiB` Large Pages:

| Configuration | `long_64k` (61.5K) | `long_128k` (127.1K) | `long_243k` (242.8K) | `long_243k_decode` (+200 gen) | Needles Recalled |
|---|---:|---:|---:|---:|---|
| **`Strata main` (`0.1.79` default `q4_0`, 4 KB pages)** | 764.8 / 68.3 | 752.1 / 59.7 | 713.0 / 71.6 | 66.0 tok/s (88.76% / 785.7 MiB) | **4 / 4 (`True`)** |
| **Fork Base (`nvfp4`, 4 KB pages)** | 1494.0 / 70.4 | 1423.0 / **67.0** | 1332.2 / **75.9** | 75.5 tok/s (89.1% / 761.8 MiB) | **4 / 4 (`True`)** |
| **Fork Fast + `EXPDEC_DOWN` (`MTP_HEAD_PROXY=0`, 4 KB pages)** | 1741.9 / 68.4 | **1680.4** / 66.5 | **1522.6** / 62.3 | **77.7 tok/s** (89.06% / 744.6 MiB) | **4 / 4 (`True`)** |
| **Fork Fast + `EXPDEC_DOWN` (`MTP_HEAD_PROXY=0`, 2 MiB Large Pages)** | **1758.2 / 73.1** | 1673.0 / 66.1 | 1518.5 / 65.1 | 75.1 tok/s (89.05% / 781.3 MiB) | **4 / 4 (`True`)** |
| **Fork Fast Default (`2 MiB Large Pages` + `EXPDEC_DOWN` + 2-bit MTP Proxy)** | 1742.8 / 69.3 | 1650.0 / 66.9 | 1506.3 / 65.9 | 77.5 tok/s (88.71% / 770.5 MiB) | **4 / 4 (`True`)** |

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
  - Verified bit-identical choices via `expdec_bench.exe` (`ok (0 choice comparisons differ)`), and refactored `expdec_down16_kernel` (`565d765`: `__launch_bounds__(256, 3)`, `s26ts::tplain<8>`, `n == 1` fast path) cut `IQ3_XXS` down-projection microbench latency from `38.6 -> 14.3 us` (`T=1`), `71.9 -> 30.0 us` (`T=2`), `78.6 -> 33.7 us` (`T=3`), `85.9 -> 35.9 us` (`T=4`).
  - Now enabled by default in **both** `Strict` (`R=1, DR=4, MINB=4`) and `Fast` (`R=2, DR=4, MINB=2`), lifting `EXPDEC_DOWN` decode from `101.17 -> 102.95 tok/s` (`4 KB` pages) and **`104.98–106.05 tok/s`** with 2 MiB Large Pages.

### E. Wave32 NVFP4 Prompt Attention, DPP MMVQ, 80-Row rocBLAS, & 2-Bit MTP Draft Proxy (`440861b`, `8de2b43`, `565d765`)
- **Wave32 FDOT2 Prompt Attn + DPP + 80-Row rocBLAS (`qsa_prompt_attn_w32.cu`, `native_mmvq.cu`, `bin/gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt`):** Eliminated `ds_bpermute` stalls in warp reductions and added calibrated `gfx1031` rocBLAS solutions, boosting average prefill from `1178.80 -> 1313.55 tok/s` and 64K–243K long prefill up to `1742.8 / 1650.0 / 1506.3 tok/s`.
- **2-Bit MTP Draft Head Proxy (`head_proxy.cu`, `mtp.cpp`):** Parameterized over `n_in in {2048, 2560}` and enabled for `gfx1031` (`39.8 MB` vs `99.5 MB` exact draft head; `hip_head_screen_parity.exe --rows 8192 --bench` `0` mismatches, cold latency `36.0 -> 8.1 us` at `n_in=2048`). Speculative verification remains exact against the verifier head (`106.05 tok/s` decode default vs `104.98 tok/s` with `STRATA_MTP_HEAD_PROXY=0`).
- **Kept Opt-In (`OFF` by default):** `STRATA_HEAD_Q6_SCREEN=1` (`98.42 tok/s` due to 12 GB expert eviction) and `STRATA_Q8_DP4A_SET=1` (`102.70 tok/s`, neutral) remain disabled by default. `STRATA_ROUTE_TAIL_SKIP=0` and uniform `expert-profile-40x256.bin` remain non-lossy defaults.

### F. `--kv-resident 20480` vs `36864` on a 12 GiB WDDM Card
On `RX 6800M` (`11,474 MiB` WDDM budget), reserving extra VRAM for resident KV cells (`--kv-resident 36864` vs `20480`) steals VRAM from the GPU expert cache (`6207` slots -> `6119` slots, **`-88` resident experts**). Even though KV VRAM hit rate at 243K rose from `89.1%` to `92.18%`, decoding slowed from **`72.2` -> `68.67 tok/s`** average (`75.5 -> 71.1 tok/s` at 243K). **`--kv-resident 20480` is optimal on 12 GiB cards.**

### G. Multi-Arch RDNA2 Build (`gfx1030;gfx1031;gfx1032`) & Launcher Auto-Deps
- **Kernel & target expansion (`gfx1032` alongside `gfx1030` / `gfx1031`):** Added `__gfx1032__` / `"gfx1032"` support across [`fused_gr.cu`](../engine/src/kernels/cuda/fused_gr.cu), [`head_proxy.cu`](https://github.com/Kickskii/Strata-gfx1031-fork/blob/v2-0.1.75.2/engine/src/kernels/cuda/head_proxy.cu), [`iq_kernels.cu`](../engine/src/kernels/cuda/iq_kernels.cu), [`native_mmvq.cu`](../engine/src/kernels/cuda/native_mmvq.cu), [`rdna_mmvq.cu`](../engine/src/kernels/cuda/rdna_mmvq.cu), [`verify_kernels.cu`](../engine/src/kernels/cuda/verify_kernels.cu), and [`mtp.cpp`](../engine/src/core/mtp.cpp), packaged with all three `.kpack` + Tensile libraries (`gfx1030`, `gfx1031`, `gfx1032`) and verified on RX 6800M (`1330.33 tok/s` avg uncached prefill, `105.32 tok/s` avg decode, `ALL_HYBRID_TESTS_PASSED=1`).
- **Automatic Python dependency check/install:** `StrataLauncher.exe` now checks all `terminal\requirements.txt` packages (`jinja2`, `numpy`, `pyyaml`, `regex`, `pillow`, `psutil`, `zstandard`, `requests`, `tqdm`, `colorama`) on `Start Server` / `Prepare GGUF...` and auto-installs missing ones (falling back to `terminal\.venv` if the selected Python isn't writable).
- **Compressed >100 MiB binaries in Git:** Multi-arch `strata.exe` (`164.68 MiB`), `amd_comgr.dll` (`118.37 MiB`), and `tests/hip_prefill_rocblas_gemm.exe` (`116.71 MiB`) ship as `.zip` archives in Git (`48.26 / 42.25 / 34.59 MiB`) and extract automatically via `StrataLauncher.exe`, `launch_fork.bat`, `tests\run_tests.bat`, and `unpack_comgr.bat` (the GitHub Release archive contains them pre-unpacked).
- **Prebuilt `bin/tune_rocblas.exe` (`+ bin/tune_rocblas.bat`) & Auto-Check:** Ships `tune_rocblas.exe` with `--probe`, `--qwen4`, and `--to-cache` (default calibration covers both Qwen4-35B-A3B `q4_lite` and Qwen3.8 shapes). `StrataLauncher.exe` probes your card at startup, warns with a yellow badge and pre-launch prompt when no matching table exists (e.g., on `gfx1030` / `gfx1032`), and lets you click **`Tune rocBLAS`** to generate the card cache and copy it to `bin\`.

---

## 3. Recommended Presets (`Fast / Experimental` vs `Strict`)

Example configs and the A/B runner live in [`bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/`](bench-results/2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco/).

| Setting | `Strict` (No experimental / int8 approx) | `Fast` (Maximum RX 6800M throughput) |
|---|---|---|
| CLI KV flags | `--kv nvfp4 --kv-resident 20480 --max-context 262144 --vram-reserve-mib 256` | Same |
| `STRATA_GFX103X_EXPERIMENTAL` | `0` | unset (enabled) |
| `STRATA_PREFILL_MMQ` | off (`0`) | `1` |
| `STRATA_DENSE_I8` / `_UPMIX` / `_F32O` | `0` | `1` / `1` / `1` |
| `STRATA_EXPDEC` / `_DOWN` | `1` / `1` (`R=1`, `DR=4`, `MINB=4`) | `1` / `1` (`R=2`, `DR=4`, `MINB=2`) |
| `STRATA_MTP_HEAD_PROXY` | `0` (exact draft head) | unset (2-bit draft proxy; exact verifier) |
| `STRATA_ROCBLAS_TUNING` | off | `bin` (`gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt`) |
| Always-on safe flags | `STRATA_ROUTE_WIN=1`, `STRATA_HC_Q8=1`, `STRATA_TSUM=1`, `STRATA_CVEC_FUSE=1`, `STRATA_SH_STREAM=0`, `STRATA_ROUTE_TAIL_SKIP=0`, `STRATA_RAM_KEEP_GIB=4`, `STRATA_ARENA_PIN_GIB=11` | Same |

---

## 4. How to Run (`bin\`) & Rebuilding on Windows

### Recommended: GUI Launcher (`bin\StrataLauncher.exe`)
[`bin/`](../bin/) contains the compiled multi-arch Windows HIP runtime (`strata.exe`, `strata-device.exe`, `amdhip64_7.dll`, compressed `amd_comgr.dll.zip` + `strata.exe.zip` in Git, `rocm/bin/*` + `gfx1030/1031/1032` `.kpack`s, parity tests, and [`StrataLauncher.exe`](../bin/StrataLauncher.exe)). Full setup walkthrough: **[`LAUNCHER_GUIDE.md`](LAUNCHER_GUIDE.md)**. **Double-click `bin\StrataLauncher.exe` to configure and launch:**

1. Pick **`Fast (RDNA2 Hybrid Default)`** or **`Strict (No Experimental / Exact)`** (or adjust any KV / kernel toggle individually).
2. Click **`Auto-Detect Folder...`** or **`Browse...`** to pick `--pack`, Trunk GGUF (`--native` / `--native-dense-gguf`), `--ple-gguf`, optional `--expert-profile`, and optional `--mtp`.
3. `StrataLauncher.exe` automatically checks and installs any missing [`terminal/requirements.txt`](../terminal/requirements.txt) packages when starting (or click **`Setup .venv`** upfront).
4. Click **`Start Server`** (`amd_comgr.dll.zip` and `strata.exe.zip` extract automatically on first run if missing), then click **`Open Chat UI`** when ready at `http://127.0.0.1:8179/v1`.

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

### Building from Source (`gfx1030;gfx1031;gfx1032`)
Requires Visual Studio 2022 Build Tools (`Desktop development with C++`), `CMake >= 3.24`, `Ninja`, `Git`, and `Python >= 3.10` (`build_windows.bat` defaults to `gfx1030;gfx1031;gfx1032` and downloads AMD's TheRock ROCm `10.2.0a20260930` wheels automatically into `.rocm-win`):

```bat
:: Defaults to STRATA_HIP_ARCHS=gfx1030;gfx1031;gfx1032 (override for single-arch build)
set STRATA_NO_VISION=1
set STRATA_NO_SPLIT=1
set STRATA_CMAKE_EXTRA=-DSTRATA_GEOMETRY=q4_lite -DSTRATA_PREFILL_MMQ=ON
terminal\tools\hip\build_windows.bat
```

### Windows 2 MiB Large Pages (`SeLockMemoryPrivilege`)
If startup logs show `large pages refused ... VirtualAlloc error 1314`, click **`Large Pages (Admin)`** inside [`bin/StrataLauncher.exe`](../bin/StrataLauncher.exe) (or run [`bin/enable_large_pages.bat`](../bin/enable_large_pages.bat) -> [`bin/enable_large_pages.ps1`](../bin/enable_large_pages.ps1)) and sign out and back in (or reboot) once. This grants `SeLockMemoryPrivilege` cleanly even on custom Windows builds where the `Server` (`lanmanserver`) service is disabled, letting Strata back the `~11 GiB` host expert arena with `2097152 B` (2 MiB) large pages instead of `4 KB` pages.

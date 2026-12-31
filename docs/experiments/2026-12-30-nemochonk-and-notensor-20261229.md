# Experiment: `NoTensorStrata` `release-20261229` & `NemoChonk-Nano-95B-A7B-IQ2_XXS`

**Date:** 2026-12-29 / 2026-12-30  
**Status:** `NoTensorStrata` `qwen4` tested & reported; `NemoChonk` **paused** by user

## Why we ran it
Evaluate `fgroo/NoTensorStrata` `release-20261229` Windows prebuilts on RX 6800M (`gfx1031`) and check if `NemoChonk-Nano-95B-A7B-Preview-GSQ-RCO-IQ2_XXS.gguf` (`26.21 GiB`, single file) fits and runs on 12 GiB VRAM + 31.4 GiB RAM.

## `NemoChonk-Nano-95B-A7B-IQ2_XXS` findings
- Confirmed `Kickskii/Strata-gfx1031-fork` (`0.1.96-rdna2-hotfix`) has **0** compiled `nemochonk` support (`strata-nemochonk.exe` lives only in `NoTensorStrata`).
- `strata-nemochonk.exe` reads the GGUF **directly** (no pack conversion needed: `format: NemoChonk .strata v3.1 (profile 0)`, `4.185 GiB` trunk + `22.535 GiB` experts).
- **It actually fit on 12 GiB RX 6800M + 31.4 GiB RAM** (loaded in `33.1–33.6 s`):
  - `4.33 GiB` trunk + `4.94 GiB` VRAM expert pool (`3,364` slots + `128` scratch) + `14.00 GiB` pinned RAM + `3.48–3.59 GiB` pageable RAM (`11.12–11.15 GiB` of `11.98 GiB` budget).
  - `[nemochonk] gguf cpu lane: armed (isa=avx2, qdot=ready, native_int8=0, threads=12)`.
  - `[nemochonk] gguf sdot4: expert codes NOT covered by the grouped RDNA2 sdot4 K-major decoder`.
- **Blocker on `gfx1031`:** First request crashes with:
  ```text
  [nemochonk] runtime error before mark 'moe_router' (pos 0): device kernel image is invalid
  ```
  Even with `RDNA2_HHS=0`, `GGUF_SDOT4=0`, `GGUF_Q8=0`, `HIP_DEDUP=0`, `RDNA2_W8P=0`, `NCX_ERR_TRACE=1` lets it keep running (`19.0` conv / `19.5` prose / `139.8` 4K pp / `102.1` 16K pp) but every block fails with `invalid kernel file` (`moe_router`, `dsa_idx`, `g_pre`, `moe_norm_up`) and emits garbled text.
- Paused by user before finishing `HSA_OVERRIDE_GFX_VERSION=10.3.0` test *(note: per `r/LocalLLM/1vpz336`, avoid spoofing `10.3.0` on `gfx1031` — it broke Flash Attention, pushed `top_k` to CPU, and caused crashes; prefer native `gfx1031` builds)*.

## `NoTensorStrata` `release-20261229` `qwen4` bugs on Windows `gfx1031`
1. `prefill_warm.cpp:166`: startup crash (`cublasGemmEx left invalid device function`) — workaround `STRATA_PREFILL_WARM=0`.
2. `w8_sdot4_launch.hpp:243`: `rdna2_sdot4_dense` tries to load `gfx1030`-only embedded HSACOs on `gfx1031`.
3. Bundled `gfx1031` rocBLAS table stale (`cd3e9b12c61-dirty` / `lib=1b5926c5e7aaf848` vs runtime `cd3e9b1-dirty` / `lib=b0762f57bc844fff`); fresh 45-row V2 table generated locally (`work/notensor-20261229/gfx1031-rocblas-5.10.0.cd3e9b1-dirty-windows-q4lite.txt`).
4. `notstrata.ps1:37,187`: UTF-8 em-dashes without BOM break PowerShell 5.1.
5. `model_state.py:92-93`: `doctor_cli` checks Linux paths on Windows.
6. `model_profiles.recommend_q40_pcie_frac()` returns string `"0.30"` instead of float `0.3` (schema v2 mismatch).

# Strata `0.1.96` (`v0.2.44`) — Windows x64 HIP (`gfx1031` / RX 6800M)

Windows RDNA2 (`gfx1031`) port rebased onto upstream **`Niko1221/Strata@464a7bde8` (`v0.2.44` / engine `0.1.96`)**, with all verified RDNA2 decode, prefill, and WDDM stability optimizations baked in as defaults (zero manual kernel flags required).

- **Branch:** `gfx1031-port-0196` on [`Kickskii/Strata-gfx1031-fork`](https://github.com/Kickskii/Strata-gfx1031-fork)
- **Upstream Base:** `Niko1221/Strata@464a7bde8c67caf98a65a971fa8bc9856720941c` (`v0.2.44`, engine `0.1.96`)
- **Code Tip Before Docs:** `43c7bf3c84be77655405b89af797f7d87edfa537`
- **Target GPU:** AMD Radeon RX 6800M (`gfx1031`, 12 GB VRAM, Windows 11 WDDM)
- **Tested Runtime:** ROCm `10.2.0a20260930` / rocBLAS `5.8.0.efafc1c1` + `gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt` (80 rows, 63 solutions)
- **Full Changelog vs Fork V2 (`0.1.75.2`) & `0.1.89`:** see [GFX1031_CHANGES_VS_V2.md](GFX1031_CHANGES_VS_V2.md)

## Quick Start (Recommended Windows WDDM Flags)
- Pass `--vram-reserve-mib 1024` and `--kv nvfp4`.
- Set `STRATA_ROCBLAS_TUNING` to the directory containing `gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt`.
- Do **not** use `--kv int8` on this port (`STRATA_ATTN_V3=1` is disabled by default because it hung layer 1 on RX 6800M Wave32 HIP).
- Do **not** enable `STRATA_VERIFY_ASYNC_LAUNCH=1` unless explicitly testing (previously caused `0x119 VIDEO_SCHEDULER_INTERNAL_ERROR` on RX 6800M Windows WDDM).

## Building on Windows (`gfx1031`)
`STRATA_PREFILL_MMQ=ON` is **required** to compile the MMQ and RDNA2 prompt kernels (`moe_mmq.cu`, `moe_q4.cu`, `ggml_cuda_host.cu`). Leaving it `OFF` drops prefill to the FP16 fallback path (`744.8 tok/s` avg on `Pack2`).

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

## Verified Bare-Config Benchmark (`Pack2`, `262K` ctx, `--kv nvfp4`, `--vram-reserve-mib 1024`, 2K pre-warm)
| Run | Avg Uncached PP | Avg Decode | Resident Expert Cache |
|---|---:|---:|---|
| `Fork V2` (`0.1.75.2`, `S19` ctrl) | `1218.25 tok/s` | `92.45 tok/s` | `5885` slots |
| `0.1.89` (`S20`, yesterday) | **`1277.60 tok/s`** | `93.15 tok/s` | `5534` slots (`6.09 GiB`) |
| `0.1.89` (`S21`, today noise check) | `1265.47 tok/s` | `92.97 tok/s` | `5534` slots (`6.09 GiB`) |
| `0.1.96` (`S22`, MMQ, no layer-major) | `1236.62 tok/s` | `92.27 tok/s` | `5623` slots (`6.19 GiB`) |
| `0.1.96` (`S23`, MMQ + LM capped `@16K`) | `1274.17 tok/s` | **`94.52 tok/s`** | **`5730` slots (`6.31 GiB`)** |
| `0.1.96` (`S24`, MMQ + uncapped LM) | `1279.80 tok/s` | `91.93 tok/s` | `5704` slots (`6.28 GiB`) · `p6 24K`: **`1769.4` PP / `96.3` dec** |
| `0.1.96` (`S25`, uncapped LM, V2 `EXPDEC R=2/MINB=2`) | `1303.30 tok/s` | `90.55 tok/s` | `5997` pin pairs · `2 MiB` LP · `p6` dec dropped to `82.0` |
| `0.1.96` (`S26`, `--vram-reserve-mib 512` → clamped `960`*) | `1287.88 tok/s` | `93.92 tok/s` | `6054` pin pairs · `2 MiB` LP · `p4` dec **`104.1`** |
| **`0.1.96` (`S27`, uncapped LM, elevated Admin check)** | **`1303.72 tok/s`** | `93.67 tok/s` | `5997` pin pairs · `2 MiB` LP · `p5` **`706.1` PP / `117.7` dec** |

*\*`0.1.96`'s `terminal/serve/qwen4_kind.py:621` enforces a `960 MiB` Windows WDDM reserve floor (`wddm_reserve_floor_mib`) on 12 GB discrete GPUs, clamping `--vram-reserve-mib 512` up to `960` (`+57` ranked pairs vs `1024 MiB`, not `~390+`). All `S23–S27` logs confirmed `large pages (2097152 B, 22 pieces)` active (`11163 MiB` registered).*

### Per-Case Breakdown (`S24`–`S27` `0.1.96` vs `S23` `0.1.96` vs `Fork V2`)
| Case | `0.1.96 S23` PP / Dec | `0.1.96 S24` PP / Dec | `0.1.96 S25` (`R=2`) PP / Dec | `0.1.96 S26` (`960`*) PP / Dec | `0.1.96 S27` (`LP`) PP / Dec | `Fork V2 S19` PP / Dec |
|---|---:|---:|---:|---:|---:|---:|
| `p1_short_direct` | **`103.7`** / `72.7` (`65/111`) | `102.0` / `75.3` (`83/129`) | `97.2` / `77.8` (`78/112`) | `99.2` / `72.3` (`75/132`) | `100.7` / **`81.1`** (`83/118`) | `97.6` / `71.8` (`75/109`) |
| `p2_prose_2k` | `975.8` / `91.4` (`112/167`) | `924.5` / `93.8` (`120/159`) | **`994.8`** / `90.3` (`113/166`) | `963.7` / **`95.3`** (`120/169`) | `991.1` / `88.8` (`108/165`) | `933.6` / `90.6` (`116/155`) |
| `p3_code_8k` | **`1781.9`** / `93.1` (`137/181`) | `1780.6` / **`96.6`** (`143/180`) | `1777.3` / `94.9` (`144/187`) | `1764.7` / `90.5` (`134/182`) | `1771.4` / `93.1` (`137/180`) | `1636.3` / `97.0` (`145/187`) |
| `p4_cached_followup` | **`155.9`** / `99.4` (`107/127`) | `152.2` / `93.8` (`106/142`) | `144.9` / `88.1` (`100/140`) | `147.7` / **`104.1`** (`117/133`) | `154.2` / `97.7` (`106/137`) | `151.0` / `93.2` (`112/144`) |
| `p5_thinking_low` | `675.6` / `114.4` (`234/268`) | `644.7` / `95.8` (`225/276`) | `688.3` / `110.2` (`234/279`) | `682.1` / `109.1` (`224/265`) | **`706.1`** / **`117.7`** (`239/271`) | `646.8` / `110.5` (`233/270`) |
| `p6_ram_kv_24k` | `1663.4` / `96.1` (`77/85`) | **`1769.4`** / **`96.3`** (`74/84`) | `1752.8` / `82.0` (`62/88`) | `1741.1` / `92.2` (`75/93`) | `1746.3` / `83.6` (`63/80`) | `1656.4` / `91.6` (`74/82`) |
| **Average** | `1274.17` / **`94.52`** | `1279.80` / `91.93` | `1303.30` / `90.55` | `1287.88` / `93.92` | **`1303.72`** / `93.67` | `1218.25` / `92.45` |

- Zero driver crashes / BSODs; clean graceful shutdown (`rc=0`).
- `0.1.96` binary size: `strata.exe` = `88,814,080 B` (uncapped LM `S24+`; vs `88,813,568 B` capped `S23`, `88,499,200 B` `0.1.89`).
- `S23` layer-major prefill (`p3_code_8k`): `11811 tokens in 1 super-chunk(s)`, `5731 expert blobs streamed (6785.2 MB)`, `3801 resident`.
- Legacy V2 `EXPDEC R=2, MINB=2` (`S25`) dropped decode to `90.55 tok/s` vs `91.93–94.52` on `R=1, MINB=4`, so `R=1, DR=4, MINB=4` remains the verified default.

### `32K → 512K` Needle Recall & Output Cleanliness (`0.1.96`, YaRN `2×`, `--kv nvfp4`)

*(Tested with `--max-context 524288 --rope-scaling yarn --rope-scale 2.0 --yarn-orig-ctx 262144 --kv nvfp4 --kv-resident 20480 --vram-reserve-mib 1024`, Turn 1 `max_tokens=128` asking for the passphrase only; Turn 2 confirmed the passphrase again in a follow-up question. Speed/streaming metrics intentionally omitted for now.)*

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

---

## Phase 1 Update (`fork/main` `1497df055`, 2027-01-01)

Full experiment logs and raw benchmarks: **[`docs/experiments/README.md`](experiments/README.md)** and **[`docs/experiments/2027-01-01-phase1-wins-summary.md`](experiments/2027-01-01-phase1-wins-summary.md)**.

### Merged Engine & Control Changes (`q4_lite.hpp` stays at `g.n_expert_used = 8;`)
- **Titus `v2.2` loop adapter (`loop_adapter.cu`):** ported `v2.2` RMS-matched mixer math, sparse `alesha-v3` mixers, and nested `"loop_config"` JSON parsing.
- **Root-cause `#879` loop NaN fix (`prefill.cpp`):** guarded `STRATA_PF_NOWIDEN` with `!loop_on` under `#ifdef STRATA_WITH_LOOP` (`allow_nowiden = pf_nowiden() && !loop_on`).
- **`STRATA_TOPK_NORM_BASE` & `STRATA_SMALL_IQ3_*`:** router norm scaling support across 5 files (zero impact on `k=8`) and runtime knob in `iq_kernels.cu` (defaults `10/20`).
- **16 MiB Windows stack reserve (`strata_gpu_engine.cmake:620-628`):** moved `LINKER:/STACK:16777216` out of `if(MSVC)` into `if(WIN32 AND NOT MINGW)` so Windows `clang++` HIP builds (`lld-link`) receive it (verified `PE SizeOfStackReserve = 16,777,216 B`).
- **Qwen4 DFlash2 unlocked on `hip` / `gfx1031` (`terminal/strata_control/drafting.py`):** default `--spec 8 --draft-conf 0.6 --draft-fallback none`, pinned HF constants for `MTP 1207` and `Universal DF2 S1/S2`.
- **`PAL_DISABLE_SDMA=1` default ON in `StrataLauncher.exe`** (Fast & Strict presets, with checkbox toggle). Keep `GPU_MAX_HW_QUEUES=3` **OFF** on Windows (`−11% to −16%` 16K prefill).
- **In-launcher GGUF → Pack → Profile (`tools/win_launcher/src/Phase1Setup.cs`):** resumable SHA-256 HF GGUF + shared PLE downloader, optional `MTP 1207` / `Universal DF2 S1/S2` downloader, and `6t` (default) / `18t` / `skip` learned profile builder + `Rebuild Profile`.

### Live GPU Verification (`build-main-phase1-gfx1031/strata.exe`, `k=8`, `5,199` slots)
| Check | Result |
|---|---|
| `UD-Q2_K_XL` `mtp-rt-q4k s6/0.6` + `PAL_DISABLE_SDMA=1` | **`97.2` conv / `180.5` struct / `84.7` prose / `1,618.9` 16K prefill** |
| `UD-Q2_K_XL` `Universal DF2 S1 s8/0.60` (unlocked `drafting.py`, 106K `draft_vocab.bin`) | **`94.0` conv / `184.2` struct / `78.9` prose / `1,617.9` 16K prefill** |
| Titus `v2.2` `T=2` **with `STRATA_PF_NOWIDEN=1`** | **`6/6 passed` · `2,991 tok` · `38.26 s` (`72.7–98.3 tok/s`), zero `#879`/NaN** |
| `collect_profile_traces.py --only 0` + `make_profile.py` | **`smoke.bin` `81,944 B`** (`10,240` ranked pairs, `4,040` from traces) |

*Note: `k=16` active experts (`q4_lite.hpp = 16`) remains on research branch `experiment` (`736e701a9`) only. No new GitHub Release has been cut yet after `v0.1.96-rdna2`.*

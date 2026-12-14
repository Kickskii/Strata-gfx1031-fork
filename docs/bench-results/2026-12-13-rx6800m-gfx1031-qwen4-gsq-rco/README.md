# Windows 11 RX 6800M (`gfx1031`) Benchmark: Upstream `Strata main` vs `Strata-gfx1031-fork`

Measured on 2026-12-13 after a clean OS reboot using [`bench_ab.py`](bench_ab.py) (`--max-context 262144`) on [`Kickskii/Strata-gfx1031-fork`](https://github.com/Kickskii/Strata-gfx1031-fork) (combining [`jstamagal/Strata-gfx1030`](https://github.com/jstamagal/Strata-gfx1030) RDNA2 kernels with `EXPDEC 2048x512` and `--kv nvfp4` ported from [`fgroo/NoTensorStrata`](https://github.com/fgroo/NoTensorStrata)).

## Hardware & Software

- **GPU:** 1x AMD Radeon RX 6800M (`gfx1031`, 20 WGPs / 40 CUs, 192-bit GDDR6, 12 GiB VRAM, `11,474 MiB` WDDM budget) — **Measured VRAM `hipMemcpyDtoD`: `321.46 GB/s`**; **Measured pinned PCIe H->D / D->H: `7.03 / 7.13 GB/s`**
- **CPU & System RAM:** AMD Ryzen 9 5980HX (8c/16t, `16 MiB` L3, AVX2); **32 GiB Dual-Channel DDR4 SO-DIMM (`2x Crucial CT16G4SFD832A.C16FN`, `31.4 GiB` usable; SMBIOS rated `3200 MT/s` / configured `3600 MT/s`; measured 8-thread AVX2 Read `46.24 GB/s`, `memcpy` Copy `42.40 GB/s`, STREAM Triad `29.58 GB/s`)**
- **OS & ROCm:** Windows 11 Build `26300`, Adrenalin `32.0.21045.29003`, AMD TheRock ROCm `10.2.0a20260930` (Clang `24.0.0git`, rocBLAS / hipBLASLt `1.5.0`)
- **Model:** **`Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS`** (`q4_lite` geometry, `trunk40-GSQ-RCO-IQ3_XXS.gguf`, 160M-row BF16 PLE ngram table, `mtp-rt-blk40` draft layer with `--spec 3 --spec-min-p 0.5`)

## Summary: Upstream `Strata main` (`0.1.79`) vs `Strata-gfx1031-fork` (`0.1.75.2-hybrid`)

> **Measured on:** RX 6800M (`gfx1031`), Ryzen 9 5980HX, `31.4 GiB` RAM, Windows 11, `Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS`, `--max-context 262144`. Upstream `0.1.79` (`Strata main`) had its `STRATA_RDNA23` hardware guard locally unlocked to allow `RX 6800M` (`main0179_strict`, `main0179_fast`).

| Run | KV Mode | Avg Uncached Prefill | `p1` (50) | `p2` (2.1K) | `p3` (11.8K) | `p4` (12K+57) | `p5` (921+think) | `p6` (24.1K RAM KV) | Avg Decode |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `main0179_apples` (`Strata main` default) | `q4_0` | **623.67 tok/s** | 95.6 / 68.9 | 546.0 / 82.7 | 758.0 / 82.2 | 138.4 / 84.8 | 403.7 / 103.6 | 787.0 / 85.9 | **84.68 tok/s** |
| `main0179_strict` (`RDNA23_EXACT=1`) | `q4_0` | **657.23 tok/s** | 85.0 / 63.9 | 589.8 / 82.6 | 813.1 / 83.1 | 133.7 / 95.4 | 408.8 / 94.9 | 817.2 / 80.1 | **83.33 tok/s** |
| `main0179_fast` (`RDNA23` tuned) | `q4_0` | **641.92 tok/s** | 86.7 / 63.4 | 567.7 / 86.0 | 785.4 / 78.2 | 130.2 / 84.4 | 405.1 / 93.8 | 809.5 / 87.9 | **82.28 tok/s** |
| `bench_fork_strict` (**Fork Strict**) | **`nvfp4`** | **1088.17 tok/s** | 89.7 / 71.8 | 865.1 / 96.1 | 1427.6 / 93.5 | 141.6 / 100.5 | 675.6 / 118.6 | 1384.4 / 104.0 | **97.42 tok/s** |
| `bench_fork_nvfp4_base` (**Fork nvfp4**) | **`nvfp4`** | **1102.50 tok/s** | 101.2 / 76.7 | 936.2 / 97.9 | 1423.6 / 100.4 | 169.6 / 105.9 | 672.4 / 122.5 | 1377.8 / **112.6** | **102.67 tok/s** |
| `bench_fork_mmq_i8_nvfp4` (**Fork MMQ+I8**) | **`nvfp4`** | **1182.72 tok/s** | 100.6 / 73.9 | 964.4 / 102.5 | **1544.6** / 95.3 | 162.1 / 100.4 | 704.7 / **126.0** | **1517.2** / 108.7 | **101.13 tok/s** |
| `bench_fork_fast` (**Fork Fast preset, initial**) | **`nvfp4`** | **1178.80 tok/s** | 97.7 / 74.9 | 967.2 / 96.9 | 1540.9 / 96.3 | 380.4 / 102.3 | 694.7 / 124.8 | 1512.4 / 92.5 | **97.95 tok/s** |
| **Fork Fast + W32 FDOT2 + DPP + 80-row rocBLAS** | **`nvfp4`** | **1313.55 tok/s** | 95.3 / 80.3 | 1032.1 / 96.2 | 1790.0 / 95.6 | 159.2 / **107.4** | 688.8 / 118.9 | 1743.3 / 105.5 | **100.65 tok/s** |
| **Fork Fast + `EXPDEC_DOWN` (`R=2, DR=4`, `MTP_HEAD_PROXY=0`, 4 KB pages)** | **`nvfp4`** | **1333.50 tok/s** | **100.3** / 81.5 | 1045.1 / 97.6 | 1799.8 / 101.8 | 163.6 / 101.3 | 703.9 / 125.5 | 1785.2 / 110.0 | **102.95 tok/s** |
| **Fork Fast + `EXPDEC_DOWN` + 2-bit MTP Head Proxy (`38 MiB`, 4 KB pages)** | **`nvfp4`** | **1316.50 tok/s** | **104.1** / 77.0 | 991.1 / 98.4 | 1798.6 / **104.1** | **170.1** / 103.1 | 701.8 / 123.7 | 1774.5 / 110.0 | **102.72 tok/s** |
| **Fork Fast + 2 MiB Large Pages + `EXPDEC_DOWN` (`MTP_HEAD_PROXY=0`)** | **`nvfp4`** | **1347.50 tok/s** | 100.2 / **82.3** | 1053.5 / **104.1** | **1809.5** / 97.1 | **401.7 / 108.8** | **728.2 / 125.6** | **1798.8** / 112.0 | **104.98 tok/s** |
| **Fork Fast Default (`2 MiB Large Pages` + `EXPDEC_DOWN` + 2-bit MTP Proxy)** | **`nvfp4`** | **1345.17 tok/s** | 97.9 / 82.1 | **1081.1** / 103.3 | 1798.2 / **104.1** | 164.5 / 108.3 | 720.8 / 120.7 | 1780.6 / **117.8** | **106.05 tok/s** |

*(Per-prompt cells show `prefill tok/s / decode tok/s`.)*

## 243K Long-Context (`--long-ctx`, Needle Recall + Pinned RAM KV)

| Run (`--kv-resident 20480`) | `long_64k` (61.5K) | `long_128k` (127.1K) | `long_243k` (242.8K) | `long_243k_decode` (+200 gen) | Needles Recalled |
|---|---:|---:|---:|---:|---|
| **`main0179_long_apples` (`Strata main 0.1.79` default `q4_0`, 4 KB pages)** | 764.8 / 68.3 | 752.1 / 59.7 | 713.0 / 71.6 | 66.0 tok/s (88.76% VRAM hit, 785.7 MiB RAM) | **4 / 4 (`True`)** |
| `bench_fork_long_243k_kvr20k` (`nvfp4`, base) | 1494.0 / 70.4 | 1423.0 / **67.0** | 1332.2 / **75.9** | 75.5 tok/s (89.1% VRAM hit, 761.8 MiB RAM) | **4 / 4 (`True`)** |
| **Fork Fast + W32 FDOT2 + DPP + 80-row rocBLAS** | 1722.4 / 66.7 | 1613.0 / 59.7 | 1501.3 / 69.7 | **78.6 tok/s** | **4 / 4 (`True`)** |
| **Fork Fast + `EXPDEC_DOWN` (`MTP_HEAD_PROXY=0`, 4 KB pages)** (`--kv nvfp4`) | 1741.9 / 68.4 | **1680.4** / 66.5 | **1522.6** / 62.3 | 77.7 tok/s (89.06% VRAM hit, 744.6 MiB RAM) | **4 / 4 (`True`)** |
| **Fork Fast + `EXPDEC_DOWN` (`MTP_HEAD_PROXY=0`, 2 MiB Large Pages)** (`--kv nvfp4`) | **1758.2 / 73.1** | 1673.0 / 66.1 | 1518.5 / 65.1 | 75.1 tok/s (89.05% VRAM hit, 781.3 MiB RAM) | **4 / 4 (`True`)** |
| **Fork Fast Default (`2 MiB Large Pages` + `EXPDEC_DOWN` + 2-bit MTP Proxy)** (`--kv nvfp4`) | 1742.8 / 69.3 | 1650.0 / 66.9 | 1506.3 / 65.9 | 77.5 tok/s (88.71% VRAM hit, 770.5 MiB RAM) | **4 / 4 (`True`)** |
| `bench_fork_long_243k_kvr36k` (`--kv-resident 36864`) | 1480.1 / 68.9 | 1409.9 / **79.0** | 1324.0 / 55.7 | 71.1 tok/s (92.18% VRAM hit, 554.5 MiB RAM) | **4 / 4 (`True`)** |

## Files in This Folder

- Raw JSON captures: `bench_main0179_*.json`, `bench_fork_*.json`, `bench_fork_long_*.json`
- Benchmark harness: [`bench_ab.py`](bench_ab.py)
- Example preset configs: [`config_fork_fast.example.json`](config_fork_fast.example.json), [`config_fork_strict.example.json`](config_fork_strict.example.json)

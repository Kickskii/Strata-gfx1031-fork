# `bin/` — Windows x64 HIP Runtime & GUI Launcher (`0.1.96` `gfx1031` + `v2-0.1.75.2` extras)

> [!IMPORTANT]
> **Current Engine (`0.1.96` / `v0.2.44`, `gfx1031`):** `strata.exe.zip` (`25.85 MB` zipped, `88.8 MB` raw, `-DSTRATA_PREFILL_MMQ=ON`) and `strata-device.exe` are rebuilt from `gfx1031-port-0196` (`892e928ca`). See [`docs/GFX1031_WINDOWS_PORT.md`](../docs/GFX1031_WINDOWS_PORT.md) and [`docs/GFX1031_CHANGES_VS_V2.md`](../docs/GFX1031_CHANGES_VS_V2.md) for verified `S23` benchmarks (`1274.17` PP / `94.52` dec). `StrataLauncher.exe`, `strata-vision*.exe`, `bin/rocm/`, and `bin/tests/` are carried over from [`v2-0.1.75.2`](https://github.com/Kickskii/Strata-gfx1031-fork/tree/v2-0.1.75.2) (`273191b5b`) while the launcher redesign is in progress.

> **Recommended flags for `0.1.96`:** `--vram-reserve-mib 1024`, `--kv nvfp4` (do **not** use `--kv int8`).

Self-contained Windows x64 HIP runtime compiled from `Kickskii/Strata-gfx1031-fork` (`STRATA_GEOMETRY=q4_lite`, `STRATA_PREFILL_MMQ=ON`, `STRATA_HIP_ARCHITECTURES=gfx1030;gfx1031;gfx1032`, AMD TheRock ROCm `10.2.0a20260930`, hipBLASLt `1.5.0`).

> [!WARNING]
> **Always launch via [`StrataLauncher.exe`](StrataLauncher.exe)** (or [`launch_fork.bat`](launch_fork.bat)). Do **not** use the repository root's `START-HERE.bat` / `UPDATE.bat` / `setup.sh` scripts (they fetch upstream stock builds), and do not double-click `strata.exe`, `strata.exe.zip`, or `amd_comgr.dll.zip` directly.

## Easiest Way to Run: `StrataLauncher.exe`

Just double-click **`StrataLauncher.exe`**! Full walkthrough: **[`docs/LAUNCHER_GUIDE.md`](../docs/LAUNCHER_GUIDE.md)**. It provides:

- **Clean Compact Layout:** Shows core paths (`--pack`, `--native` GGUF, `--ple-gguf`, `Server Python`) by default, with a collapsible **`Show Optional Paths`** panel for `--expert-profile`, `--mtp`, `tokenizer`, and Vision (`--vision` / `mmproj`)
- **Persistent Settings:** Automatically saves every field, toggle, and optional path to `bin\launcher_state.json` so reopening the launcher keeps your exact configuration
- **One-click Presets:** `Fast (RDNA2 Hybrid)` vs `Strict (Exact)` vs `Custom`
- **KV & Kernel Toggles:** `--kv nvfp4|q4_0|k8v4|int8|fp16`, `--max-context 262144`, `--kv-resident 20480|36864|0`, `STRATA_GFX103X_EXPERIMENTAL`, `STRATA_PREFILL_MMQ`, `STRATA_DENSE_I8*`, `STRATA_EXPDEC*`, `STRATA_SH_STREAM`, `STRATA_ARENA_PIN_GIB`, `STRATA_RAM_KEEP_GIB`, `--deterministic`
- **One-Click Prep & Auto-Detect:** **`Prepare GGUF...`** splits/packs raw HuggingFace `*-00001-of-00002.gguf` shards into `trunk40`, `pack/`, `mtp-rt-blk40/`, and `expert-profile-40x256.bin`, and **`Auto-Detect...`** fills prepared model folders cleanly (plus **`strata-vision.exe` / `strata-vision-hip.exe`** ship included and auto-fill `Vision Executable` as soon as you select a `Vision mmproj GGUF`)
- **Auto Python Dependencies & Tools:** Automatically checks and installs missing `terminal/requirements.txt` packages (`jinja2`, `numpy`, `pyyaml`, `regex`, `pillow`, `psutil`, `zstandard`, `requests`, `tqdm`, `colorama`) on `Start Server` / `Prepare GGUF...` (falling back to `terminal\.venv` if needed), auto-unpacks `amd_comgr.dll.zip` & `strata.exe.zip` if needed, probes GPU rocBLAS tuning tables (`Tune rocBLAS` / `tune_rocblas.exe`), `Check Device` (`strata-device.exe`), `Parity Tests`, **`Benchmark`** (6-prompt A/B prefill/decode suite saved to `bin\logs\`), `Start Server` (`http://127.0.0.1:8179/` + OpenAI `/v1`), `Stop Server`, and live log console.

> **First-Time Git Clone Note:** Because GitHub blocks raw files over `100 MiB`, [`amd_comgr.dll.zip`](amd_comgr.dll.zip) (`42.25 MiB`), [`strata.exe.zip`](strata.exe.zip) (`48.26 MiB`), and [`tests/hip_prefill_rocblas_gemm.exe.zip`](tests/hip_prefill_rocblas_gemm.exe.zip) (`34.59 MiB`) are stored zipped in Git and extracted automatically by **`StrataLauncher.exe`**, **`launch_fork.bat`**, and **`tests/run_tests.bat`** (or run [`unpack_comgr.bat`](unpack_comgr.bat) once manually).

## CLI Launch Alternative

After setting up Python (`Setup .venv` in `StrataLauncher.exe` or `pip install -r terminal\requirements.txt`), you can also launch headless with a saved JSON config:

```bat
bin\launch_fork.bat my_config.json 8179
```

## Hardware Verification Tests

```bat
cd bin\tests
run_tests.bat
```

## Multi-Arch RDNA2 Support & Per-Card rocBLAS Tuning

Prebuilt binaries in `bin\` target **all three desktop/mobile RDNA2 architectures** (`gfx1030` RX 6800 / 6800 XT / 6900 XT, `gfx1031` RX 6700 XT / 6750 XT / 6800M, and `gfx1032` RX 6600 / 6650 XT). Verified live on `gfx1031` (`RX 6800M`); `gfx1030` and `gfx1032` are included and await desktop community feedback.

Only `gfx1031` (`mp=20`, rocBLAS `5.8.0.efafc1c1`) ships a pre-calibrated table (`gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt`). On startup, **`StrataLauncher.exe`** probes your GPU via `tune_rocblas.exe --probe`, warns if no matching table exists in `%LOCALAPPDATA%\Strata\cache\` or `bin\`, and lets you generate one with **`Tune rocBLAS`** (also runnable manually via `bin\tune_rocblas.bat --to-cache`, or `bin\tune_rocblas.bat --qwen4 --to-cache`). Rebuild instructions live in [`docs/GFX1031_FORK.md`](../docs/GFX1031_FORK.md).

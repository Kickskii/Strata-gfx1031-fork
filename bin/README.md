# `bin/` — Windows x64 HIP Runtime & GUI Launcher (`gfx1031`)

Self-contained Windows x64 HIP runtime compiled from `Kickskii/Strata-gfx1031-fork` (`STRATA_GEOMETRY=q4_lite`, `STRATA_PREFILL_MMQ=ON`, `STRATA_HIP_ARCHITECTURES=gfx1031`, AMD TheRock ROCm `10.2.0a20260930`, hipBLASLt `1.5.0`).

> [!WARNING]
> **Always launch via [`StrataLauncher.exe`](StrataLauncher.exe)** (or [`launch_fork.bat`](launch_fork.bat)). Do **not** use the repository root's `START-HERE.bat` / `UPDATE.bat` / `setup.sh` scripts (they fetch upstream stock builds), and do not double-click `strata.exe` or `amd_comgr.dll.zip` directly.

## Easiest Way to Run: `StrataLauncher.exe`

Just double-click **`StrataLauncher.exe`**! Full walkthrough: **[`docs/LAUNCHER_GUIDE.md`](../docs/LAUNCHER_GUIDE.md)**. It provides:

- **Clean Compact Layout:** Shows core paths (`--pack`, `--native` GGUF, `--ple-gguf`, `Server Python`) by default, with a collapsible **`Show Optional Paths`** panel for `--expert-profile`, `--mtp`, `tokenizer`, and Vision (`--vision` / `mmproj`)
- **Persistent Settings:** Automatically saves every field, toggle, and optional path to `bin\launcher_state.json` so reopening the launcher keeps your exact configuration
- **One-click Presets:** `Fast (RDNA2 Hybrid)` vs `Strict (Exact)` vs `Custom`
- **KV & Kernel Toggles:** `--kv nvfp4|q4_0|k8v4|int8|fp16`, `--max-context 262144`, `--kv-resident 20480|36864|0`, `STRATA_GFX103X_EXPERIMENTAL`, `STRATA_PREFILL_MMQ`, `STRATA_DENSE_I8*`, `STRATA_EXPDEC*`, `STRATA_SH_STREAM`, `STRATA_ARENA_PIN_GIB`, `STRATA_RAM_KEEP_GIB`, `--deterministic`
- **One-Click Prep & Auto-Detect:** **`Prepare GGUF...`** splits/packs raw HuggingFace `*-00001-of-00002.gguf` shards into `trunk40`, `pack/`, `mtp-rt-blk40/`, and `expert-profile-40x256.bin`, and **`Auto-Detect...`** fills prepared model folders cleanly
- **Server Controls & Tools:** One-click `Setup .venv` (for `terminal/serve/server.py` dependencies), auto-unpacks `amd_comgr.dll.zip` if needed, `Check Device` (`strata-device.exe`), `Parity Tests`, `Start Server` (`http://127.0.0.1:8179/` + OpenAI `/v1`), `Stop Server`, and live log console.

> **First-Time `amd_comgr.dll` Note:** Because `amd_comgr.dll` (`118.37 MiB`) exceeds GitHub's `100 MiB` per-file limit, it is compressed as [`amd_comgr.dll.zip`](amd_comgr.dll.zip) (`42.25 MiB`). **`StrataLauncher.exe`**, **`launch_fork.bat`**, and **`tests/run_tests.bat`** extract it automatically when missing, or run [`unpack_comgr.bat`](unpack_comgr.bat) once manually.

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

## GPU Target Note

Built specifically for `gfx1031` (`RX 6800M` / `RX 6700 XT` / `6750 XT`). For `gfx1030` (`RX 6800` / `6800 XT` / `6900 XT`) or `gfx1032`, rebuild from source with `set STRATA_HIP_ARCHS=gfx1030;gfx1031` — see [`docs/GFX1031_FORK.md`](../docs/GFX1031_FORK.md).

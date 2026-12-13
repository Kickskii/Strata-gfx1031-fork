# Windows Launcher & Setup Guide (`bin\StrataLauncher.exe`)

**`bin\StrataLauncher.exe`** is a standalone Windows desktop GUI launcher (`~45 KB`, built on built-in Windows .NET Framework 4.x) for starting, configuring, and verifying **`Kickskii/Strata-gfx1031-fork`** without touching any CLI flags or external app bundles.

> [!WARNING]
> **Do NOT use root `START-HERE.bat`, `UPDATE.bat`, or `setup.sh`!** Those inherited scripts fetch upstream builds and skip this fork's `gfx1031` binaries and `--kv nvfp4` / `EXPDEC` configuration. Always run directly from the [`bin/`](../bin/) folder using [`bin\StrataLauncher.exe`](../bin/StrataLauncher.exe) (or [`bin\launch_fork.bat`](../bin/launch_fork.bat) for CLI).

> **Architecture note:** `bin\strata.exe` speaks line-oriented JSON-RPC over stdin/stdout (`--serve`). The HTTP server (`/v1/chat/completions`, `/v1/messages`, `/health`) and browser Web Chat UI are provided by [`terminal/serve/server.py`](../terminal/serve/server.py), which **`StrataLauncher.exe`** starts and supervises automatically.

---

## 1. First-Time Setup (Step by Step)

1. **Extract `amd_comgr.dll` (automatic or manual):**
   Because `amd_comgr.dll` (`118.37 MiB`) exceeds GitHub's `100 MiB` blob limit, it ships compressed inside [`bin/amd_comgr.dll.zip`](../bin/amd_comgr.dll.zip) (`42.25 MiB`).
   - Clicking **`Start Server`**, **`Check Device`**, **`Run Parity Tests`**, or **`Unpack comgr`** inside `StrataLauncher.exe` unpacks it to `bin\amd_comgr.dll` and `bin\rocm\bin\amd_comgr.dll` automatically.
   - Or double-click `bin\unpack_comgr.bat` manually.
2. **Ensure Python 3.10+ & Server Packages are installed:**
   - Install **Python 3.10–3.12 (64-bit)** if not already installed (make sure "Add python.exe to PATH" is checked).
   - Open `bin\StrataLauncher.exe`. It automatically checks for an existing `terminal\python\python.exe`, `terminal\.venv\Scripts\python.exe`, or `python.exe` on `PATH`.
   - If you have not installed Strata's Python dependencies ([`terminal/requirements.txt`](../terminal/requirements.txt)) yet, click **`Setup .venv`** in Section 2 (`Server Python`). This creates `terminal\.venv\` and runs `pip install -r terminal\requirements.txt` automatically.
3. **Check GPU & Port Parity (`optional, recommended`):**
   - Click **`Check Device`** to run `bin\strata-device.exe` and confirm your RDNA2 GPU (`gfx1031`), WDDM VRAM budget, and HIP runtime load cleanly.
   - Click **`Run Parity Tests`** to verify `--kv nvfp4`, KV streaming parity, and `EXPDEC` kernels on your hardware.

---

## 2. Selecting Your Model Files

Section 2 (**`2. Model Files · Server Python`**) shows the essential inputs by default so the interface stays uncluttered:

| Field | What to Select | Notes |
|---|---|---|
| **Pack Folder (`--pack`)** | Your prepared Strata pack directory (e.g. `packs\qwen4-35b-a3b-gsq-rco-iq3_xxs`) | Optional if using raw `--native` GGUF, recommended if you have a full Strata pack (also auto-supplies `pack\tokenizer`). |
| **Model GGUF (`--native`)** | Main trunk GGUF (e.g. `trunk40-GSQ-RCO-IQ3_XXS.gguf`) | Keep **`Also --native-dense-gguf`** checked for unified single-trunk GGUFs. |
| **PLE GGUF (`--ple-gguf`)** | N-gram PLE shard (e.g. `Qwen4-35B-A3B-ngram-BF16.gguf`) | Required for `Qwen4-35B-A3B` unless testing **`--no-ple`**. Leave PLE IO on **`direct`** (unbuffered SSD streaming) on 32 GiB RAM machines. |
| **Server Python (`.exe`)** | `terminal\.venv\Scripts\python.exe` (or Python 3.10+ with `terminal\requirements.txt`) | Click **`Setup .venv`** once if packages are missing. |

### Quick Auto-Fill (`Auto-Detect Folder...`)
Click **`Auto-Detect Folder...`** in the top toolbar and pick the folder containing your model files. `StrataLauncher.exe` scans subfolders and automatically fills Trunk GGUF, PLE Ngram GGUF, Expert Profile (`*expert-profile*.bin`), MTP directory (`*mtp*`), and Vision `mmproj`.

### Optional Paths (`Show Optional Paths`)
Click **`Show Optional Paths (Profile / MTP / Tokenizer / Vision)`** to inspect or edit advanced paths:
- **Expert Profile (`--expert-profile`):** Optional `.bin` profile (`expert-profile-40x256.bin`) to pre-warm GPU expert cache slots in routing-rank order instead of cold admission.
- **MTP Draft Dir (`--mtp`):** Optional draft head directory (`mtp-rt-blk40`) with `--spec` (`3`) and `--spec-min-p` (`0.5`). Unchecking **`MTP`** disables drafting without erasing your saved path.
- **Tokenizer Dir:** Defaults to `<pack>\tokenizer` when left empty.
- **Vision `mmproj` GGUF & Vision Executable:** Optional external vision tower (`--vision`) if running multimodal requests.

---

## 3. Presets, 256K KV Settings & Kernel Toggles

### One-Click Presets
- **`Fast (RDNA2 Hybrid)`** *(Default)*: Enables `GFX103X` experimental kernels, `STRATA_PREFILL_MMQ=1`, `STRATA_DENSE_I8=1` (`_UPMIX=1`, `_F32O=1`), `STRATA_EXPDEC=1` (`DOWN=0`, `R=2`, `MINB=2`), proven flags (`ROUTE_WIN`, `HC_Q8`, `TSUM`, `CVEC_FUSE`), and `STRATA_SH_STREAM=0` on Windows.
- **`Strict (Exact)`**: Sets `STRATA_GFX103X_EXPERIMENTAL=0` and `STRATA_DENSE_I8=0`, keeping proven exact switches + `STRATA_EXPDEC=1` + `STRATA_EXPDEC_DOWN=1`.

### 256K KV & Host Pinning Knobs (RX 6800M 12 GiB / 32 GiB RAM)
- **`KV (--kv)`**: **`nvfp4`** *(default, unrotated E2M1 + UE4M3FN group-16, fastest 4-bit KV on RDNA2)* · `q4_0` · `k8v4` · `int8` · `fp16` · `fp8`.
- **`Max Ctx`**: **`262144`** (`256K`).
- **`KV VRAM Cells`**: **`20480`** *(recommended on 12 GiB WDDM GPUs: leaves max VRAM slots for the GPU expert cache; excess KV streams seamlessly from ~1.41 GiB pinned system RAM)*.
- **`Arena Pin (GiB)` / `RAM Keep (GiB)`**: `11` / `4` keeps non-resident experts pinned in RAM while preserving headroom for Windows (`31.4 GiB` host RAM).

---

## 4. Persistent Settings, Config Files & CLI Launch

- **Automatic Persistence (`bin\launcher_state.json`):** Every field — including model paths, unchecked optional paths, window expansion state, toggles, and host/port — is saved automatically to `bin\launcher_state.json` (ignored by git) whenever changed and on exit, so reopening `StrataLauncher.exe` restores your exact setup.
- **Save / Load Config JSON:** Use **`Save Config...`** / **`Load Config...`** to export shareable JSON configs (compatible with `bin\launch_fork.bat <config.json> [port]` and `terminal/serve/server.py --config`).
- **Start / Connect:** Click **`Start Server`**. Once the status indicator turns green (`READY http://127.0.0.1:8179/v1`), click **`Open Chat UI`** for the browser interface or **`Copy /v1 URL`** to connect any OpenAI-compatible client.

---

## 5. Troubleshooting

- **`Python Missing` or `No module named 'jinja2'`:** Click **`Setup .venv`** in Section 2 to install [`terminal/requirements.txt`](../terminal/requirements.txt) into `terminal\.venv`.
- **`virtualalloc error 1314` / large pages refused:** Optional Windows optimization — grant **"Lock pages in memory"** (`secpol.msc` -> `Local Policies -> User Rights Assignment`) to your user account and reboot so the host expert arena can use 2 MiB large pages instead of 4 KB pages.
- **Slow prefill across runs on laptops:** Ensure laptop is plugged in on Turbo/Performance power mode; if Windows WDDM VRAM paging becomes fragmented after many consecutive engine restarts, reboot cleanly.
- **Different RDNA2 GPU (`gfx1030` / `gfx1032`):** The shipped `bin\strata.exe` targets `gfx1031`. Rebuild with `set STRATA_HIP_ARCHS=gfx1030;gfx1031` — see [`GFX1031_FORK.md`](GFX1031_FORK.md#4-how-to-run-bin--rebuilding-on-windows).

# Windows Launcher & Setup Guide (`bin\StrataLauncher.exe`) — Plain-English Walkthrough

Never used Strata before? This guide explains **what every button, folder, and file actually is in plain English**, where each file comes from, and exactly what to put in every box to get **256K-context MoE inference** running on an **AMD RDNA2 GPU (`gfx1030 / gfx1031 / gfx1032`, e.g., RX 6800M / RX 6700 XT / RX 6800 / RX 6900 XT / RX 6600)** on Windows.

> [!WARNING]
> **Do NOT use root `START-HERE.bat`, `UPDATE.bat`, or `setup.sh`!** Those inherited root scripts pull upstream release builds and ignore this fork's multi-arch RDNA2 binaries, `EXPDEC`, and `--kv nvfp4`. Always launch directly from [`bin/`](../bin/) via [`bin\StrataLauncher.exe`](../bin/StrataLauncher.exe) (or [`bin\launch_fork.bat`](../bin/launch_fork.bat) for CLI).
>
> *Developers modifying or rebuilding the launcher UI: see the [Windows Launcher Maintainer Guide](../tools/win_launcher/README.md).*

---

## TL;DR — How to Go from Zero to Chatting in 5 Steps

1. **Double-click [`Launch Strata (GUI).bat`](../Launch%20Strata%20%28GUI%29.bat) at the root folder (or [`bin\StrataLauncher.exe`](../bin/StrataLauncher.exe)).**
2. **Have Python 3.10–3.12 (64-bit) installed on Windows:** On **`Start Server`** (or **`Prepare GGUF...`**), `StrataLauncher.exe` **automatically checks and installs any missing Python packages** (`jinja2`, `numpy`, `pyyaml`, `regex`, `pillow`, `psutil`, `zstandard`, `requests`, `tqdm`, `colorama`), falling back to creating `terminal\.venv\` automatically if your system Python is read-only. You can also click **`Setup .venv`** in Section 2 beforehand if preferred.
3. **Prepare a HuggingFace Qwen4 model once (if raw):**
   - If you downloaded a raw HuggingFace shard like `*-00001-of-00002.gguf`, click **`Prepare GGUF...`** in the top toolbar, pick that shard-1 `.gguf` file and an output folder (e.g. `C:\Strata-local\my-model`), and wait ~1–2 minutes.
   - If your model folder is already prepared, click **`Auto-Detect...`** and select that folder.
4. **Point `PLE GGUF (--ple-gguf)`** at your **shard-2 ngram table** (e.g., `*-00002-of-00002.gguf` or `Qwen4-35B-A3B-ngram-BF16.gguf`).
5. **Click the green `Start Server` button.** Once the status text turns green (**`READY http://127.0.0.1:8179/v1`**), click **`Open Chat UI`** to open the built-in browser chat, or paste the `/v1` URL into Open WebUI / Cursor / Continue / any OpenAI client.

> **Everything saves automatically:** Every path, toggle, and setting is remembered inside `bin\launcher_state.json`, so closing and reopening `StrataLauncher.exe` restores your exact setup.

---

## Why Does a HuggingFace GGUF Need Preparation? (Read This Once!)

If you are coming from `llama.cpp` or `LM Studio`, you might wonder why you can't always just drop one `.gguf` into a box and press Start. For **`Qwen4-35B-A3B` (`qwen4exp`)**, published HuggingFace GGUFs are packaged for `llama.cpp` in a 2-part layout:
- **Merged dense layers** inside the GGUF (for example, `attn_qkv_gate` instead of separate `attn_qkv` + `attn_gate`).
- **A built-in drafter block (`blk.40`)** glued onto the end of shard 1 instead of stored as its own runtime folder.
- **Shard 2 (`-00002-of-00002.gguf` or `ngram-BF16.gguf`)**: a ~40 GB lookup table (`per_layer_token_embd.weight`) stored as a separate GGUF file so Strata can stream it off your NVMe SSD instead of eating 40 GB of RAM.

Clicking **`Prepare GGUF...`** takes your raw shard-1 GGUF and creates a clean ready-to-run folder containing:
- **`trunk40-*.gguf`** — the 40 main model layers cleanly un-merged (zero re-quantization; lossless byte slicing)
- **`pack\`** — the unpacked small floats + tensor index + chat tokenizer
- **`mtp-rt-blk40\`** — the extracted fast speculative drafter (`blk.40`)
- **`expert-profile-40x256.bin`** — an expert cache ordering file

Once prepared once, you never need to run **`Prepare GGUF...`** again for that model. Next time just click **`Auto-Detect...`** on the prepared folder.

---

## Section 1 — `1. Mode Preset · Quick Actions`

### Preset Radio Buttons
- **`Fast (RDNA2 Hybrid)`** *(Recommended Default)* — Turns on verified RDNA2 speedups: fused **`EXPDEC`** (`R=2`) + **`EXPDEC_DOWN`** (`DR=4`) MoE decode kernels, **`PREFILL_MMQ`**, **`DENSE_I8`**, calibrated `gfx1031` rocBLAS tuning, **`--kv nvfp4`** 4-bit KV compression, **`MTP 2-bit Draft Proxy`** (`38 MiB` draft head; speculative verification still enforces exact output tokens), and proven safe non-lossy flags (`STRATA_ROUTE_TAIL_SKIP=0`, no head screening).
- **`Strict (Exact)`** — Disables experimental kernel switches (`GFX103X_EXPERIMENTAL=0`, `PREFILL_MMQ=0`, `DENSE_I8=0`, `MTP_HEAD_PROXY=0`) and keeps only exact arithmetic kernels (`EXPDEC=1`, `EXPDEC_DOWN=1` with `R=1, DR=4`, `--kv nvfp4`). Pick this if you ever want a conservative reference baseline or suspect an experimental kernel.
- **`Custom`** — Turns on automatically whenever you flip any checkbox or number below by hand.

### Toolbar Buttons
- **`Auto-Detect...`** — Pick an **already prepared** model folder. Scans subfolders and fills in **`Pack Folder`**, **`Model GGUF`**, **`Expert Profile`**, **`MTP Draft Dir`** (plus `PLE` / `mmproj` if present in that folder).
- **`Prepare GGUF...`** — Pick a **raw HuggingFace shard-1 `.gguf`** (e.g. `*-00001-of-00002.gguf`) and a destination folder. Splits merged tensors (`qwen4_split_gguf.py`), builds `pack\` (`iq_pack.py --compat-bf16`), extracts `mtp-rt-blk40\` (`qwen4_mtp_rt.py`), writes `expert-profile-40x256.bin`, and fills in all the fields for you.
- **`Load...` / `Save...`** — Import or export a standalone `.json` config file (also works headless via `bin\launch_fork.bat my_config.json 8179`).
- **`Unpack Files`** — GitHub blocks raw files over `100 MiB`, so `amd_comgr.dll` (`118.37 MiB`), `strata.exe` (`164.68 MiB`), and `hip_prefill_rocblas_gemm.exe` (`116.71 MiB`) ship compressed in [`bin/amd_comgr.dll.zip`](../bin/amd_comgr.dll.zip), [`bin/strata.exe.zip`](../bin/strata.exe.zip), and [`bin/tests/hip_prefill_rocblas_gemm.exe.zip`](../bin/tests/hip_prefill_rocblas_gemm.exe.zip) when cloned from Git. **`Start Server`**, **`Check Device`**, and **`Parity Tests`** unpack them automatically on first run — this button lets you unpack manually if desired. (If you downloaded the GitHub Release archive, everything is already unpacked.)
- **`Check Device`** — Runs `bin\strata-device.exe` to confirm your RDNA2 GPU (`gfx1030 / gfx1031 / gfx1032`), free WDDM VRAM budget, and ROCm DLLs are detected properly.
- **`Parity Tests`** — Runs [`bin/tests/run_tests.bat`](../bin/tests/run_tests.bat) to verify bit-exact **`--kv nvfp4`**, RAM/VRAM KV streaming parity, and **`EXPDEC`** MoE kernels (both `q5` and `q4_lite` `2048x512` `IQ3_S` / `IQ3_XXS` expert format pairs) directly on your GPU.
- **`Benchmark`** — Runs the 6-prompt A/B suite (`bench_ab.py`) against the active server (or auto-starts the configured server first if stopped), streaming prefill/decode `tok/s` telemetry into Section 4's log box and saving a JSON report under `bin\logs\bench_*.json`.

---

## Section 2 — `2. Model Files · Server Python`

### Core Fields (Always Visible)

| Field | Plain-English Explanation ("What even is this?") | What to Put Here / Options |
|---|---|---|
| **`Pack Folder (--pack)`** | A small helper folder built when preparing a GGUF. Think of it as the model's **"instruction manual + table of contents + dictionary"**: it holds small non-quantized weights (`dense.bin`), a map of where every MoE expert lives inside your GGUF (`native_experts.txt`, `index.txt`), and the `tokenizer\` folder. | Select the **`pack`** folder generated by **`Prepare GGUF...`** (e.g. `C:\Strata-local\my-model\pack`). If you run **`Auto-Detect...`** on a prepared folder, this fills automatically. *(Optional only for self-contained single-GGUF models where you manually provide `Tokenizer Dir` instead.)* |
| **`Model GGUF (--native)`** | The **actual compressed brain/weights** of the 40 main model layers (your quantized MoE experts, attention weights, embeddings). | Select your **prepared** `trunk40-*.gguf` file (made by **`Prepare GGUF...`**). Do **not** point directly at an unprepared `*-00001-of-00002.gguf` shard without a `pack` folder — **`Also --native-dense-gguf`** should stay **checked** so attention/dense weights load straight out of this same file. |
| **`PLE GGUF (--ple-gguf)`** | **PLE ("Per-Layer Embedding")** is Qwen4's giant lookup table of 3-token phrases (~160 million rows, stored in shard 2: `*-00002-of-00002.gguf` or `Qwen4-35B-A3B-ngram-BF16.gguf`). Because it is ~40 GB, Strata leaves it on disk and streams only the rows needed for your prompt.<br>• **`direct`** *(Recommended)*: Reads straight from your SSD without cluttering system RAM (critical on 32 GiB laptops).<br>• **`mmap` / `ram`**: Uses OS file cache or preloads into system RAM (only if you have 64–128+ GiB RAM).<br>• **`--no-ple`**: Turns off PLE completely (for debugging only; hurts answer quality!). | Browse to your **shard 2 / `ngram` `.gguf`** file (e.g. `Qwen4-35B-A3B-ngram-BF16.gguf` or `*-00002-of-00002.gguf` — note that all quants in the same Qwen4-35B-A3B GSQ-RCO/Unsloth family with the same PLE metadata can share one `ngram-BF16.gguf` shard). Leave dropdown on **`direct`**. |
| **`Server Python (.exe)`** | `bin\strata.exe` is pure C++/HIP and only speaks low-level JSON lines on stdin/stdout (`--serve`). **`terminal\serve\server.py`** wraps `strata.exe` to give you the `/v1/chat/completions` OpenAI API, `/v1/messages`, SSE streaming, tool-call parsing, and browser Chat UI. | Needs **Python 3.10–3.12 (64-bit)** with [`terminal/requirements.txt`](../terminal/requirements.txt) installed. Click **`Setup .venv`** once to auto-create `terminal\.venv\Scripts\python.exe`, or point to an existing Python environment that has `numpy`, `jinja2`, etc. |

### Optional Paths (`Show Optional Paths (Profile / MTP / Tokenizer / Vision)`)

Click **`Show Optional Paths...`** to reveal these 5 fields (the launcher remembers your paths even when hidden):

| Field | Plain-English Explanation ("What even is it & do I need it?") | Where a User Uses It / What to Put |
|---|---|---|
| **`Expert Profile (--expert-profile)`** | Qwen4 has 256 "experts" per layer, and your 12 GiB RX 6800M can hold roughly 5,800–6,800 of the 10,240 experts in VRAM at once (the rest stream over PCIe from pinned RAM). Think of **`expert-profile-40x256.bin`** as a **VIP seating list** telling Strata which experts to load into VRAM immediately at boot so your very first prompt isn't slowed down by cold cache misses. | Select `expert-profile-40x256.bin` (auto-created by **`Prepare GGUF...`** and auto-filled by **`Auto-Detect...`**). Optional: if left blank, the GPU cache learns lazily as you chat instead of pre-warming. |
| **`MTP Draft Dir (--mtp)`** | **What is a "drafter"?** Normally an LLM reads the whole 35B model for *1 token* at a time. **MTP (Multi-Token Prediction)** is a tiny sidecar helper layer (`blk.40`, ~450 MB) that **guesses the next `spec` tokens ahead** (like autocomplete), and the main model checks all of them in one fast GPU pass! Good guesses are accepted for free — typically boosting decode speed by **+25–40 tok/s** with **zero quality loss** (mathematically verified tokens only).<br>• **`spec` (`3`)**: How many draft tokens ahead to verify per step.<br>• **`min-p` (`0.5`)**: Minimum draft confidence threshold. | Point to your **`mtp-rt-blk40`** folder (created by **`Prepare GGUF...`**). **Keep `MTP` checked (`spec: 3`, `min-p: 0.5`)** for daily chat and coding! Uncheck **`MTP`** only if you want an extra ~450 MiB of VRAM reserved for troubleshooting or if your model has no MTP layer (`--spec 2` lookup drafting still works without it). |
| **`Tokenizer Dir`** | Converts human text into token numbers and stores `chat_template.jinja` (`<think>` formatting, tool calls). | **Usually leave blank!** When **`Pack Folder`** is set, Strata automatically uses `<pack>\tokenizer`. Only fill this manually if launching without a `pack/` folder. |
| **`Vision mmproj GGUF`** | **`mmproj`** stands for **Multimodal Projector** — the separate vision encoder GGUF (e.g. `mmproj-Qwen4-35B-A3B-Vision.gguf`) that acts as the AI's "eyes" so it can read screenshots, photos, and diagrams. | Select your `mmproj-*.gguf` file if using a vision checkpoint (`Auto-Detect...` picks it up too). When filled, the launcher automatically populates `Vision Executable` and turns on `Enable --vision`. Leave blank for text-only use. |
| **`Vision Executable`** | The helper encoder (`bin\strata-vision.exe` on CPU by default to preserve 12 GiB WDDM VRAM, or `bin\strata-vision-hip.exe` for HIP GPU) that runs the `mmproj` image encoder before feeding image tokens to `strata.exe`. | **Auto-filled automatically from `bin\strata-vision.exe`** as soon as `Vision mmproj GGUF` is selected (you can also switch to `bin\strata-vision-hip.exe` if you want GPU image encoding). |

---

## Section 3 — `3. 256K KV Cache · RDNA2 Kernel Toggles · Server Endpoint`

### Memory, Context & Endpoint Settings
- **`KV (--kv)` -> `nvfp4`** *(Default)* — Compresses conversation memory (K/V cache) using 4-bit **`nvfp4`** (E2M1 + UE4M3FN group-16 scales), cutting 256K memory down to **~1.41 GiB** with bit-accurate RDNA2 parity (`hip_nvfp4_rdna2`). Alternatives: `q4_0`, `k8v4`, `int8`, `fp16` (`fp8` is CUDA-only).
- **`Max Ctx` -> `262144`** — Total context window (`256K` tokens) allocated upfront in pinned system RAM so long chats and codebases fit comfortably.
- **`KV VRAM Cells` -> `20480`** — Keeps the newest 20K KV tokens directly in ultra-fast GPU VRAM while older conversation context spills cleanly into pinned system RAM (`~1.41 GiB`) instead of choking VRAM needed by MoE experts. Setting `0` keeps all KV in RAM; `36864` keeps more KV in VRAM at the expense of fewer cached experts.
- **`Prefill` -> `4096`** — Prompt chunk size (`4K` tokens per batch) during long-prompt reading.
- **`VRAM Res MiB` -> `256`** — VRAM safety buffer left free for Windows DWM / your display so your desktop doesn't stutter or crash under WDDM.
- **`Conv Cache` -> `0`** — RAM conversation-prefix cache in MiB (`0` saves RAM on 32 GiB systems; set e.g. `1024–4096` if switching rapidly between parallel threads).
- **`Thinking` -> `high` / `medium` / `low` / `off`** — Default reasoning level for `/v1/chat/completions` requests that don't specify `reasoning_effort`. Pick **`off`** if you want instant direct answers without `<think>` blocks.
- **`Arena Pin (GiB)` -> `11` & `RAM Keep (GiB)` -> `4`** — Locks up to `11 GiB` of non-VRAM routed experts in pinned RAM (`VirtualLock`) so Windows never swaps them to SSD, while stopping immediately if free RAM drops below `4 GiB`. *(Click **`Large Pages (Admin)`** in Section 4 once + sign out/in to back this arena with 2 MiB large pages instead of 4 KB pages!)*
- **`EXPDEC R` (`2`) / `DR` (`4`) / `MINB` (`2`)** — Work-per-lane and minimum occupancy tuning for `EXPDEC` gate/up (`R=2`), down (`DR=4`), and minimum wave blocks (`MINB=2`) on RX 6800M (`Strict` uses `R=1, DR=4, MINB=4`).
- **`Host` / `Port` (`127.0.0.1` / `8179`) & `Open Browser Ready`** — Address for the Web Chat UI (`http://127.0.0.1:8179/`) and OpenAI endpoint (`http://127.0.0.1:8179/v1`).

### Kernel & Safety Checkboxes
- **`Experimental RDNA2 (GFX103X)`** — Enables RDNA2 experimental kernels (MMVQ / norm / RoPE / prefetch switches).
- **`PREFILL_MMQ (MMQ Prefill)`** — Uses batched MMQ matrix-multiply kernels during prompt prefill (~1.5K tok/s peak vs ~760 tok/s).
- **`DENSE_I8 (+UPMIX / F32O)`** — Quantizes dense attention/FFN weights to INT8 (`__builtin_amdgcn_sdot4`) for higher RDNA2 throughput (`OFF` in `Strict`).
- **`Proven Flags (ROUTE/HC_Q8/TSUM)`** — Turns on verified lossless kernel optimizations (`STRATA_ROUTE_WIN`, `STRATA_HC_Q8`, `STRATA_TSUM`, `STRATA_CVEC_FUSE`).
- **`EXPDEC (Gate/Up)`** — Turns on fused `2048x512` MoE decode gate/up kernels (major decode boost on RDNA2).
- **`EXPDEC_DOWN (MoE Down)`** — Uses the optimized `expdec_down16_kernel` (`DR=4`) for sparse MoE down-projection in **both** `Fast` and `Strict` presets (~2–3x faster down-projection on `IQ3_XXS`).
- **`MTP 2-bit Draft Proxy`** — Uses a compact ~38 MiB 2-bit draft head (`gfx1031` / `n_in=2048` & `2560`) to speed speculative proposal (~`106 tok/s` avg decode). Because MTP verifies every candidate token against the exact verifier head, accepted output remains exact; uncheck (`STRATA_MTP_HEAD_PROXY=0`) if you prefer the exact `99.5 MiB` draft head (`~105 tok/s`).
- **`SH_STREAM=0 (Win Safe)`** — Disables secondary async shared-expert HIP stream (`STRATA_SH_STREAM=0`), preventing WDDM synchronization stalls/crashes on Windows. **Leave checked on Windows.**
- **`--deterministic`** — Uses reproducible kernel reduction order at a slight speed cost (helpful when debugging).

---

## Section 4 — `4. Server Control · Live Console Output`

- **`Start Server`** — Unpacks `amd_comgr.dll.zip` if missing, saves `bin\active_launch_config.json`, starts `server.py` + `bin\strata.exe`, and streams live startup telemetry (VRAM slots, cache warm-up, KV memory, and per-turn `tok/s`). Wait until status turns green: **`READY http://127.0.0.1:8179/v1`**.
- **`Stop Server`** — Cleanly shuts down both Python and `strata.exe` (also happens automatically if you close the launcher window).
- **`Open Chat UI`** — Opens `http://127.0.0.1:8179/` in your browser.
- **`Copy /v1 URL`** — Copies `http://127.0.0.1:8179/v1` to your clipboard (use any placeholder API key like `sk-local` in external OpenAI clients).

- **`Large Pages (Admin)` & Badge** — Displays whether Windows **2 MiB Large Pages** (`SeLockMemoryPrivilege`) is active (`Large Pages: 2 MiB Active`) or waiting (`4 KB (Grant + Sign Out)`). Click **`Large Pages (Admin)`** once and sign out/in to enable it via UAC ([`bin/enable_large_pages.bat`](../bin/enable_large_pages.bat)).
- **`Tune rocBLAS` & Badge** — Probes your GPU architecture, WGP width (`mp`), and rocBLAS version (`5.8.0.efafc1c1`) at startup (`tune_rocblas.exe --probe`) and checks `%LOCALAPPDATA%\Strata\cache\` plus `bin\` for a matching prefill tuning table. When missing (for example on **`gfx1030`** RX 6800/6900 XT or **`gfx1032`** RX 6600), the badge turns amber and **`StrataLauncher.exe`** warns before launch so you can click **`Tune rocBLAS`** (`--qwen4 --to-cache`, ~1–2 min) to build your card's own table and copy it into `bin\`.

---

## Quick Troubleshooting

- **`Python Missing` or missing package (`jinja2` / `regex` / `numpy`):** Make sure Python 3.10–3.12 (64-bit) is installed on Windows. `StrataLauncher.exe` now auto-installs missing packages when you click **`Start Server`** or **`Prepare GGUF...`** (or falls back to creating `terminal\.venv`); if you are offline, click **`Setup .venv`** once connected or browse to an existing Python environment that already has [`terminal/requirements.txt`](../terminal/requirements.txt).
- **`Raw Shard Needs Preparation`:** You browsed directly to a HuggingFace `*-00001-of-00002.gguf` file without a `pack` folder. Click **`Prepare GGUF...`** in Section 1 once to convert it.
- **`VirtualAlloc error 1314` / `using 4 KB pages` in the log:** Click **`Large Pages (Admin)`** in Section 4 (or run [`bin/enable_large_pages.bat`](../bin/enable_large_pages.bat)), then **sign out and sign back in** (or reboot) once to activate 2 MiB Large Pages in your Windows token.
- **Port `8179` already in use:** Change **`Port:`** in Section 3 (e.g. `8180`) or stop any existing background `strata.exe` / Python server first.
- **Different GPU (`gfx1030` RX 6800/6900 XT or `gfx1032` RX 6600):** Shipped binaries in `bin\` already target **`gfx1030;gfx1031;gfx1032`** out of the box. Because `bin\` only includes a pre-measured table for `gfx1031` (`mp=20`), click **`Tune rocBLAS`** in Section 4 (or run `bin\tune_rocblas.bat --to-cache` from CLI) once so your GPU uses calibrated FP16 prefill kernels instead of slower rocBLAS defaults. See [`GFX1031_FORK.md`](GFX1031_FORK.md#4-how-to-run-bin--rebuilding-on-windows) to rebuild from source if desired.

---

## Phase 1 Additions (`fork/main` `1497df055`, 2027-01-01)

- **`Download GGUF…`** (Tools): resumable HuggingFace downloader with SHA-256 verification and disk-space precheck for `Qwen4-35B-A3B-UD-Q2_K_XL` (`16.16 GB`), `GSQ-RCO-IQ3_XXS` (`15.54 GB`), custom URLs, and the shared PLE `ngram-BF16.gguf` (`40.96 GB`).
- **Learned Profile Builder (`Prepare GGUF…` / `Rebuild Profile`):** after building the pack and native `Q4_K/Q4_K` MTP drafter, choose **Fast 6-trace (~2.5 min, default)**, **Thorough 18-trace (~7.5 min)**, or **Skip (neutral)** using `tools/bench/profile_corpus_qwen4_{6,18}.json`.
- **Drafter Selector & Optional Downloaders (`Get Drafter…`):**
  - Default **MTP** mode: **`--spec 6 --spec-min-p 0.6`** (native `Q4_K/Q4_K` MTP out of the box).
  - Unlocked **DFlash2** mode on `hip` / `gfx1031`: **`--spec 8 --draft-conf 0.60 --draft-fallback none`**, automatically passing `draft_vocab_latin.bin` (`~99.5 MiB` head, saves `71 MiB` VRAM on 12 GiB cards).
  - **`Get Drafter…`** downloads pinned **`MTP 1207 (q4s)`** (+ `qwen4_mtp_strata_rt.py` conversion) or **`Universal DF2 S1/S2`** packs with SHA-256 checks.
- **`PAL_DISABLE_SDMA=1` toggle:** **ON by default** in both **Fast** and **Strict** presets (deterministic `+3.1%` 16K prefill, minor prose lift, and avoids ROCm 10.x RDNA2 SDMA queue stalls; `GPU_MAX_HW_QUEUES=3` stays **OFF** on Windows). See [`docs/experiments/2027-01-01-pal-disable-sdma-and-hwq.md`](experiments/2027-01-01-pal-disable-sdma-and-hwq.md).

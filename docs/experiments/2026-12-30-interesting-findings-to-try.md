# Interesting Findings & Ideas to Try Out

## High-value Qwen4 / `gfx1031` follow-ups
1. **Build a compact `Q4_K` MTP drafter from `UD-Q2_K_XL`'s own `mtp-blk40.gguf`:**
   `mtp_qwen4_rt.py` currently converts `blk.40` to **`Q8_0/Q8_0`** (`1,940 MiB` VRAM, costing `−1,185` expert slots on 12 GiB). Adding a `Q4_K` output mode would let `UD-Q2_K_XL` use its own matched drafter at `~526 MiB` VRAM instead of reusing `IQ3_XXS`'s `mtp-rt-blk40`.
2. **Test `k=16` (`work/build-experiment-gfx1031/strata.exe`) on real thinking/agentic prompts:**
   Our 4-workload ShareCard bench used `enable_thinking=false` (so it couldn't show the ~47% output-token reduction claimed in `r/LocalLLaMA/1ysbe5z`). Measure **total task wall-time** + token count + pass rate on real coding/reasoning prompts comparing `k=8` vs `k=16` (`STRATA_TOPK_NORM_BASE=8`) vs naive `k=16` (`STRATA_TOPK_NORM_BASE=0`).
3. **Investigate why `k=16` 16K prefill fell onto FP16 (`1,693/1,693` groups, `−51.5%`):**
   On `k=8`, `1,385` expert groups had `0` on FP16 (`1,552.8 tok/s`); on `k=16`, `1,693/1,693` ran on FP16 (`753.1 tok/s`). If `k=16` proves worthwhile for thinking tasks, fixing that dispatch recovers huge prefill speed.
4. **Profile fragmentation check (`pin by need` ranges):**
   `IQ3_XXS`'s older profile registered `71` pinned ranges on `UD-Q2_K_XL`, while our fresh 6-trace profile hit `4,000–4,222` ranges (still faster on hit rate: `+2.9%` `conv`, `+0.6%` `prose`, `+2.4%` post-16K pp!). Check whether sorting/grouping or expanding the trace corpus (e.g., 15–20 prompts) improves `struct` and `pin by need` overhead.
5. **Sweep `DFlash2` confidence / `spec` if Stage 1/2 are competitive:**
   Default is `--draft-conf 0.45 --spec 8`; check `--draft-conf 0.30..0.60` and `--draft-cap` on RX 6800M (author tuned `0.45` on RTX 3060 12 GiB).

## Ideas noted from `arcosianIzeHakai/RDNA2-AgenticMemory.cpp` audit
Audited `d85ed81d` (Windows-native HIP fork of `llama.cpp` / `BeeLlama.cpp`, ROCm 10.2, `gfx1030`, targeting dense 9B models like `Qwen3.8-9B Q8_0`: `54 tok/s` decode / `962 tok/s` prefill on RX 6800 XT). Not drop-in for Strata, but three clean design ideas worth remembering:
- **16 MiB Windows executable stack (`203ed47d`):** bumped stack reserve from `1 MiB → 16 MiB` to prevent crashes on 24K–64K pasted prompts — keep in mind if Strata ever hits a stack overflow on huge inputs.
- **MoE small-batch crossover sweep (`f7a2c8e6`):** fixed `llama.cpp` switching `MMVQ → MMQ` too early at `n=8` (`1.86×–2.93×` faster on `Q8_0`/`Q4_0`/`IQ4_XS` MoE). Worth sweeping Strata's own `small_iq3` cutoff (`cap_entries <= 10` for `IQ3_XXS`, `<= 20` for `IQ3_S` in `iq_kernels.cu:10224`) and `STRATA_EXPDEC_MINB` on RX 6800M.
- **Authenticated SSD prefix restore (`2,860 MB/s`, `89.4%` of raw SSD):** uses Windows CNG SHA-256 + chunked immutable blocks + dedicated idle-time export controller (`server_rolling_capture_controller`). Good reference if we ever optimize Strata's `--conversation-spill-persist`.

## Paused / Later
- **`NemoChonk-Nano-95B-A7B-IQ2_XXS`** on `NoTensorStrata`: finish testing `HSA_OVERRIDE_GFX_VERSION=10.3.0` (and report `moe_router: device kernel image is invalid` on `gfx1031` to `fgroo` alongside the 6 `qwen4` Windows bugs).

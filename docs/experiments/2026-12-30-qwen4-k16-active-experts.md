# Experiment: Doubling Active Experts on `Qwen4-35B-A3B` (`k=8 → k=16`)

**Date:** 2026-12-30  
**Branch / Binary:** `experiment` → `work/build-experiment-gfx1031/strata.exe` (`73.7 MB`, single-arch `gfx1031`)  
**Status:** Built & verified working; decode/prefill cost measured on 12 GiB RX 6800M

## Why we ran it
Community benchmarks ([`r/LocalLLaMA/1ysbe5z`](https://www.reddit.com/r/LocalLLaMA/comments/1ysbe5z/doubling_active_experts_on_qwen435ba3b_benchmarks/)) reported that doubling `Qwen4-35B-A3B`'s active routed experts from `k=8` to `k=16` with the EMNLP 2026 router norm fix (*"Watch Your Norms"*, `arXiv:2612.13386`):
- Cut output/thinking tokens by **~47%** on coding/SWE-bench tasks at roughly identical (or higher) pass rate.
- Reduced KV-cache pressure for long agentic runs.
- Cost **~19%** decode tok/s on all-VRAM vLLM/SGLang, still winning **~13%** end-to-end wall time.

## Math (EMNLP 2026 router norm fix)
Rescaling naive `k=16` weights by $\alpha = \frac{\sum_{i<16} p_i}{\sum_{i<8} p_i}$ simplifies cleanly because $\sum_{i<16} p_i$ cancels:

$$w_j = \alpha \cdot \frac{p_j}{\sum_{i<16} p_i} = \frac{p_j}{\sum_{i<8} p_i}$$

Top-8 experts retain their exact trained sum-to-1 scale, while experts `8..15` contribute proportionally instead of shrinking the top-8 weights.

## Patch (6 files in `experiment` worktree)
1. `engine/include/strata/core/geometries/q4_lite.hpp`: `g.n_expert_used = 16;` (`geometry_checks.hpp` already permits `1..16`).
2. `engine/include/strata/core/family_layout.hpp`: overrides `qwen4exp.expert_used_count` `8 → 16` at load time when compiled for `16`, so existing `trunk40.gguf` files load unmodified.
3. `engine/src/kernels/cuda/router_top10.cu`: adds `STRATA_TOPK_NORM_BASE` (default `8`; `0` = naive sum-to-1 over all `k`) to both `router_top10_kernel` and `router_top10_fast_kernel`.
4. `engine/src/prefill/kernels.cu`: same `STRATA_TOPK_NORM_BASE` logic in `route_kernel`.
5. `engine/src/core/verify.cpp`: guards `NE == 256` fast-path router with `&& K == 8` so `k=16` cleanly falls back to `router_top10`.
6. `engine/src/kernels/cuda/native_moe.cu`: fixed four runtime `k > 15` guards to `k > 16` (the `static_assert` and 32-bit `hit_mask` already supported `1..16`).

### Build command note
Built via VS BuildTools 18 `vcvars64.bat`, Ninja, TheRock `.rocm-win` `clang++ 24.0.0`, single-arch `-DCMAKE_HIP_ARCHITECTURES=gfx1031`, `-DSTRATA_GEOMETRY=q4_lite`, `-DSTRATA_BUILD_INKLING=OFF`, `-DSTRATA_BUILD_INKLING2=OFF`. First full build: `11m7s`; incremental `native_moe.cu` rebuild: `12s`.

## Results (`UD-Q2_K_XL`, own profile, compact `526 MiB` `Q4_K` MTP)

| Metric | `k=8` (hotfix fork) | `k=16` (`STRATA_TOPK_NORM_BASE=8`) | Delta |
|---|---:|---:|---:|
| VRAM expert slots | `5,113` (`6.16 GiB`) | `4,994` (`6.02 GiB`) | −119 slots |
| Verify window latency (ms) | — | `1:40, 2:44, 3:53, 4:61, 5:68` | — |
| `conv` tok/s (hit / draft acc) | **89.1** (94.2% / 61.2%) | 55.9 (89.3% / 66.2%) | **−37.3%** |
| `struct` tok/s (hit / draft acc) | **138.2** (97.3% / 95.1%) | 95.8 (96.2% / 96.5%) | **−30.7%** |
| `prose` tok/s (hit / draft acc) | **88.8** (96.4% / 54.2%) | 58.2 (94.2% / 51.1%) | **−34.5%** |
| `16K prefill` tok/s (post hit) | **1,552.8** (69.4%) | 753.1 (63.1%) | **−51.5%** |
| `conv` output tokens (`enable_thinking=false`) | `840` | `914` | +8.8% |

## Outcome & Analysis
- **Worked cleanly on first fixed build:** zero crashes, all 5 verify windows captured, coherent outputs, higher draft acceptance on `conv` (`66.2%` vs `61.2%`) and `struct` (`96.5%` vs `95.1%`).
- **Why decode dropped −31% to −37% (vs −19% on all-VRAM vLLM):** on 12 GiB VRAM with ~45–50% offloaded experts, doubling `k` doubled expert lookups (`354K → 744K` on `conv`) and pushed more misses onto RAM/PCIe (`hit 94.2% → 89.3%`).
- **Why 16K prefill dropped −51.5%:** layer-major prefill logged **`1,693 expert groups (1,693 on the FP16 path, 0 fused)`** vs `1,385 (0 on FP16)` on `k=8`.
- **Untested hypothesis:** ShareCard benchmarks run with `enable_thinking=false`; testing `k=16` on real **thinking/coding/agent** tasks is still needed to see whether the ~47% output-token reduction overcomes the ~34% decode penalty on 12 GiB VRAM.

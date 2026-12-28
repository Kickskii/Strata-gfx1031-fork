// Copyright (c) 2026 Niko1221 and the Strata contributors
// SPDX-License-Identifier: MIT
//
// include/strata/core/gfx103_extra.hpp - Dedicated defaults for discrete RDNA2
// (gfx1030 RX 6800/6900 XT, gfx1031 RX 6700/6750 XT, gfx1032 RX 6600/6650 XT),
// kept strictly separate from RDNA3 (gfx11), RDNA3.5 (gfx1151), and RDNA4 (gfx12).
//
// Off switches:
//   - STRATA_GFX103_DEFAULTS=0       turns off all discrete RDNA2 defaults
//   - STRATA_GFX103_FAST_DEFAULTS=0  turns off only the fast decode/HC switches while keeping exact switches
//   - STRATA_DEFAULTS=026            restores v0.2.6 behaviour
//   - Any explicit NAME=0 / NAME=val set by the user always wins and is never overridden.
#pragma once

#include <cstdlib>
#include <cstring>
#include <string>
#include <utility>
#include <vector>

#include "strata/core/defaults_026.hpp"
#include "strata/kernels/gfx_arch.hpp"

namespace strata::core {

inline bool gfx_arch_is_discrete_rdna2(const char* gcn_arch) noexcept {
    return strata::kernels::gfx_arch_is(gcn_arch, "gfx1030") ||
           strata::kernels::gfx_arch_is(gcn_arch, "gfx1031") ||
           strata::kernels::gfx_arch_is(gcn_arch, "gfx1032");
}

inline bool gfx103_defaults_disabled(bool defaults026) noexcept {
    if (defaults026) return true;
    const char* off = std::getenv("STRATA_GFX103_DEFAULTS");
    return off != nullptr && off[0] == '0';
}

inline bool gfx103_fast_defaults_disabled(bool defaults026) noexcept {
    if (gfx103_defaults_disabled(defaults026)) return true;
    const char* foff = std::getenv("STRATA_GFX103_FAST_DEFAULTS");
    return foff != nullptr && foff[0] == '0';
}

/// Bitwise-exact prompt and decode switches for discrete RDNA2 (gfx1030 / gfx1031 / gfx1032).
inline std::vector<std::pair<std::string, std::string>> gfx103_discrete_exact_env(
    const char* gcn_arch, bool defaults026, bool windows) {
    std::vector<std::pair<std::string, std::string>> t;
    if (!gfx_arch_is_discrete_rdna2(gcn_arch)) return t;
    if (gfx103_defaults_disabled(defaults026)) return t;
    t = {
        // Prompt (exact)
        {"STRATA_GDN_HEAD", "1"},
        {"STRATA_GDN_PP", "2"},
        {"STRATA_GDN_CONVL2", "1"},
        {"STRATA_GDN_NOY", "1"},
        {"STRATA_CVEC_FUSE", "1"},
        {"STRATA_PF_PAD", "1"},
        {"STRATA_TOPK_REG_MIN_BLOCKS", "4096"},
        // Decode (exact): Q8/Q6 packed copies take ~1.7 GiB VRAM, so reserve them for 16 GB gfx1030 only;
        // 8-12 GB gfx1031/gfx1032 keep that VRAM in the expert cache (+1,228 slots, +8.5% hit rate).
        {"STRATA_MMVF_ROWS", "1"},
        {"STRATA_ATTN_MERGE_V2", "1"},
        // STRATA_ATTN_V3=1 is opt-in only on Wave32 HIP (INT8 KV only); leaving it on hung layer 1 on RX 6800M.
        {"STRATA_SELECT_LONG", "1"},
        {"STRATA_EXPERT_V2", "1"},
        {"STRATA_EXPERT_V2K", "1"},
        {"STRATA_EXPDEC", "1"},
        {"STRATA_TSUM", "1"},
        {"STRATA_LFUSE", "1"},
        {"STRATA_GDN_SPLIT", "1"},
        {"STRATA_QFUSE", "1"},
        {"STRATA_PLE_BATCH", "1"},
        {"STRATA_HEAD_MIX_MULTI", "1"},
        {"STRATA_SMALL_UNR", "3"},
        {"STRATA_GR_Q32_G", "1"},
        {"STRATA_GR_Q8_PFS", "1"},
        // STRATA_PCIE_SIDE, STRATA_VERIFY_ASYNC_LAUNCH, and GPU_ENABLE_PAL_SDMA stay opt-in:
        // enabling them by default caused a -22%..-29% MTP decode regression on discrete RDNA2.
        {"STRATA_Q4_ARCH", "1"},
        {"STRATA_PF_IQ2S", "1"},
        {"STRATA_PF_IQ3", "1"},
        {"STRATA_PF_IQ_TJ", "20"},
        {"STRATA_PF_NL", "1"},
        {"STRATA_PF_NL_TJ", "20"},
        {"STRATA_DEQUANT_WIDE", "1"},
        {"STRATA_PF_NL_PERM", "1"},
        {"STRATA_PF_Q4_WIDE", "1"},
        {"STRATA_PF_Q2", "1"},
        {"STRATA_PF_Q51", "1"},
        {"STRATA_PF_NOWIDEN", "1"},
        {"STRATA_QUANT_GATHER", "1"},
        {"STRATA_MMQ_RESIDENT_SORT_NE", "1"},
        {"STRATA_MTP_FUSE_HEAD_GR", "1"},
        {"STRATA_GR_NORM_FAST", "1"},
        {"STRATA_NORM_ROPE", "1"},
        {"STRATA_HC_WIDE", "1"},
        {"STRATA_HEAD_WIDE2", "1"},
        {"STRATA_EXPERT_I8", "0"},
        {"STRATA_SELECT_SIMT", "1"},
        {"STRATA_EXP_MODE", "8"},
        {"STRATA_EXP_IQ2S", "1"},
        {"STRATA_EXP_DOWN_EXPDEC", "2"},
        {"STRATA_MTP_HIP_PRIO", "1"},
        {"STRATA_MTP_MULTI_COPY", "2"},
        {"STRATA_MMVQ_SET", "1"},
        {"STRATA_IDX_PAIR", "1"},
        {"STRATA_NODE_FUSE", "1"},
        {"STRATA_QSA_FUSE_GATE_Q8", "1"},
        {"STRATA_QSA_GATE_Q8", "1"},
        {"STRATA_HEAD_SAMPLE", "1"},
        {"STRATA_KV_PREFETCH", "1"},
        {"STRATA_PREFILL_ROUTED_STREAM", "1"},
        {"STRATA_MMQ_KQ", "1"},
        {"STRATA_MMVQ_ROW", "1"},
        {"STRATA_HC_Q8", "1"},
        {"STRATA_HC_DOWNINJ", "1"},
        {"STRATA_HC_DOWNSK", "8"},
        {"STRATA_HC_UPMIX16", "1"},
        {"STRATA_PF_SIDE_STREAM", "1"},
        {"STRATA_DENSE_I8", "1"},
        {"STRATA_DENSE_I8_F32O", "1"},
        {"STRATA_DENSE_I8_UPMIX", "1"},
        {"STRATA_PREFILL_MMQ", "1"},
        {"STRATA_PF_DIRECT", "1"},
        {"STRATA_SPEC_COST", "0"},
        {"STRATA_TOPK_STREAM", "1"},
        {"STRATA_TOPK_AUTO", "1"},
        {"STRATA_MULTI_BLOCK_ARGMAX", "1"},
        {"STRATA_EXPDEC_DOWN", "1"},
        {"STRATA_EXPDEC_R", "1"},
        {"STRATA_EXPDEC_DR", "4"},
        {"STRATA_EXPDEC_MINB", "4"},
    };
    // Keep STRATA_Q8_PACKED / STRATA_Q6_PACKED opt-in on gfx1030 too: enabling them by default
    // takes ~1.7 GiB VRAM from the expert cache and blocks STRATA_MTP_HEAD_PROXY on Q6_K heads
    // (Fork V2 left both off on gfx103x, preserving VRAM residency and proxy speedups on 16 GB cards).
    if (windows) {
        // STRATA_VERIFY_ASYNC_LAUNCH=1 caused 0x119 BSODs on RX 6800M (gfx1031) Windows WDDM;
        // Fork V2 only enables it on gfx1151 (Strix Halo).
        t.push_back({"STRATA_VERIFY_ASYNC_LAUNCH", "0"});
        // On-device VRAM hit planning + pcie_frac 0.00 (+5.3 tok/s verified on RX 6800M).
        t.push_back({"STRATA_VERIFY_DEVICE_HITS", "1"});
    }
    return t;
}

inline std::vector<std::pair<std::string, std::string>> gfx103_discrete_exact_env(const char* gcn_arch, bool windows) {
    return gfx103_discrete_exact_env(gcn_arch, strata::qwen_defaults_026(), windows);
}

/// KL-validated RDNA2 fast decode / HC switches (Wave32 sdot4/dp4a decode + fused HC upmix).
inline std::vector<std::pair<std::string, std::string>> gfx103_discrete_fast_env(
    const char* gcn_arch, bool defaults026) {
    std::vector<std::pair<std::string, std::string>> t;
    if (!gfx_arch_is_discrete_rdna2(gcn_arch)) return t;
    if (gfx103_fast_defaults_disabled(defaults026)) return t;
    t = {
        {"STRATA_HIP_FAST_DEC", "1"},
        {"STRATA_HC_UPMIX", "1"},
    };
    return t;
}

inline std::vector<std::pair<std::string, std::string>> gfx103_discrete_fast_env(const char* gcn_arch) {
    return gfx103_discrete_fast_env(gcn_arch, strata::qwen_defaults_026());
}

}  // namespace strata::core

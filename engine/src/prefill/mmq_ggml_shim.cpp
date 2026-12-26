// Minimal ggml-base shim for Fork V2's strata_mmq on Strata 0.1.89 (which omits ggml-base).
#include "strata/quant/types.hpp"

#include <cstdarg>
#include <cstdio>
#include <cstdlib>

extern "C" {

const char* ggml_type_name(int type) {
    const auto* info = strata::quant::type_info(type);
    return info ? info->name : "unknown";
}

int64_t ggml_blck_size(int type) {
    const auto* info = strata::quant::type_info(type);
    return info ? (int64_t) info->blck : 0;
}

size_t ggml_type_size(int type) {
    const auto* info = strata::quant::type_info(type);
    return info ? info->bytes : 0;
}

[[noreturn]] void ggml_abort(const char* file, int line, const char* fmt, ...) {
    std::fprintf(stderr, "strata mmq abort at %s:%d: ", file ? file : "?", line);
    va_list ap;
    va_start(ap, fmt);
    std::vfprintf(stderr, fmt ? fmt : "(null)", ap);
    va_end(ap);
    std::fputc('\n', stderr);
    std::fflush(stderr);
    std::abort();
}

}  // extern "C"

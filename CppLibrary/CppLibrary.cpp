#include "pch.h"

extern "C" {
    __declspec(dllexport) void ProcessChunk(unsigned char* data, int startIndex, int endIndex) {

        if (data == nullptr) return;

        for (int i = startIndex; i + 3 < endIndex; i += 4) {
            data[i] = 255 - data[i];
            data[i + 1] = 255 - data[i + 1];
            data[i + 2] = 255 - data[i + 2];
        }
    }
}
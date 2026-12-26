/**
 * Copyright (C) 2026 crosire & kagikn & contributors
 * License: https://github.com/scripthookvdotnet/scripthookvdotnet#license
 */

#pragma once

#include <Windows.h>
#include <mutex>
#include <string>
#include <unordered_map>

// Keep these aligned with /core/Interop/ScriptHookVDotNetLoader.cs
constexpr LPCSTR KEY_CLR_INITFUNC = "SHVDN.InitFuncAddr";
constexpr LPCSTR KEY_CLR_TICKFUNC = "SHVDN.TickFuncAddr";
constexpr LPCSTR KEY_CLR_KBHFUNC = "SHVDN.KeyboardHandlerFuncAddr";

inline LPVOID AccessPtrMap(LPCSTR key, LPVOID value, bool write)
{
    static std::mutex mutex;
    static std::unordered_map<std::string, LPVOID> map;

    std::lock_guard<std::mutex> lock(mutex);
    if (write)
    {
        return map[key] = value;
    }

    const auto entry = map.find(key);

    return entry != map.end() ? entry->second : nullptr;
}

extern "C" __declspec(dllexport) inline LPVOID GetRuntimeFunctionPtr(LPCSTR key)
{
    return AccessPtrMap(key, nullptr, false);
}

extern "C" __declspec(dllexport) inline void SetRuntimeFunctionPtr(LPCSTR key, LPVOID value)
{
    AccessPtrMap(key, value, true);
}

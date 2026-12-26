/**
 * Copyright (C) 2026 crosire & kagikn & contributors
 * License: https://github.com/scripthookvdotnet/scripthookvdotnet#license
 */

#pragma once

#include <atomic>
#include <string>

class CLRHost
{
public:
    using VoidFunc = void(__cdecl*)();
    using KeyboardFunc = void(__cdecl*)(unsigned int keycode, bool keydown, bool ctrl, bool shift, bool alt);

    static bool Startup();
    static void Shutdown();

    static bool IsInitialized();

    static void DoInit();
    static void DoTick();
    static void DoKeyboard(unsigned int keycode, bool keydown, bool ctrl, bool shift, bool alt);

private:
    static std::wstring GetExeDir();
    static struct ICLRRuntimeHost* GetClrRuntimeHost();

    static struct ICLRRuntimeHost* s_runtimeHost;
    static VoidFunc s_doInit;
    static VoidFunc s_doTick;
    static KeyboardFunc s_doKeyboard;
    static std::atomic_bool s_initialized;
};

void DebugLog(const char* format, ...);

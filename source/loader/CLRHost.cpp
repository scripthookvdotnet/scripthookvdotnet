/**
 * Copyright (C) 2026 crosire & kagikn & contributors
 * License: https://github.com/scripthookvdotnet/scripthookvdotnet#license
 */

#include "CLRHost.h"
#include "exports.h"

#include <cstdarg>
#include <cstdio>
#include <fstream>
#include <metahost.h>
#include <mscoree.h>
#include <mutex>
#include <string>

#pragma comment(lib, "MSCorEE.lib")

namespace
{
    const std::wstring EntryAssembly = L"ScriptHookVDotNet.dll";
    const std::wstring RuntimeVersion = L"v4.0.30319";
    std::mutex g_LogMutex;
}

ICLRRuntimeHost* CLRHost::s_runtimeHost = nullptr;
CLRHost::VoidFunc CLRHost::s_doInit = nullptr;
CLRHost::VoidFunc CLRHost::s_doTick = nullptr;
CLRHost::KeyboardFunc CLRHost::s_doKeyboard = nullptr;
std::atomic_bool CLRHost::s_initialized(false);

void Log(const char* format, ...)
{
    std::lock_guard<std::mutex> lock(g_LogMutex);

    char buffer[2048];
    va_list args;
    va_start(args, format);
    vsnprintf_s(buffer, sizeof(buffer), _TRUNCATE, format, args);
    va_end(args);

    SYSTEMTIME time;
    GetLocalTime(&time);

    std::ofstream file("ScriptHookVDotNet-NativeLoader.log", std::ios::app);
    if (!file.is_open())
        return;

    file << "[" << time.wHour << ":"
        << time.wMinute << ":"
        << time.wSecond << "."
        << time.wMilliseconds << "] "
        << "[TID " << GetCurrentThreadId() << "] "
        << buffer << std::endl;
}

std::wstring CLRHost::GetExeDir()
{
    wchar_t szExePath[MAX_PATH];
    GetModuleFileNameW(NULL, szExePath, MAX_PATH);
    std::wstring exePath(szExePath);
    return exePath.substr(0, exePath.rfind(L'\\'));
}

ICLRRuntimeHost* CLRHost::GetClrRuntimeHost()
{
    ICLRMetaHost* pMetaHost = nullptr;
    ICLRRuntimeInfo* pRuntimeInfo = nullptr;
    ICLRRuntimeHost* pRuntimeHost = nullptr;
    BOOL bLoadable = FALSE;

    HRESULT hr = CLRCreateInstance(CLSID_CLRMetaHost, IID_ICLRMetaHost, reinterpret_cast<void**>(&pMetaHost));
    if (FAILED(hr) || !pMetaHost)
    {
        Log("CLRCreateInstance failed: 0x%08lX", hr);
        return nullptr;
    }

    hr = pMetaHost->GetRuntime(RuntimeVersion.c_str(), IID_ICLRRuntimeInfo, reinterpret_cast<void**>(&pRuntimeInfo));
    if (FAILED(hr) || !pRuntimeInfo)
    {
        Log("GetRuntime failed: 0x%08lX", hr);
        pMetaHost->Release();
        return nullptr;
    }

    hr = pRuntimeInfo->IsLoadable(&bLoadable);
    if (FAILED(hr) || !bLoadable)
    {
        Log("IsLoadable failed: 0x%08lX (bLoadable=%d)", hr, bLoadable);
        pRuntimeInfo->Release();
        pMetaHost->Release();
        return nullptr;
    }

    hr = pRuntimeInfo->GetInterface(CLSID_CLRRuntimeHost, IID_ICLRRuntimeHost, reinterpret_cast<void**>(&pRuntimeHost));
    if (FAILED(hr) || !pRuntimeHost)
    {
        Log("GetInterface(ICLRRuntimeHost) failed: 0x%08lX", hr);
        pRuntimeInfo->Release();
        pMetaHost->Release();
        return nullptr;
    }

    pRuntimeInfo->Release();
    pMetaHost->Release();
    return pRuntimeHost;
}

bool CLRHost::Startup()
{
    if (s_initialized.load(std::memory_order_acquire))
        return true;

    Log("Initializing ClrHost...");

    s_runtimeHost = GetClrRuntimeHost();
    if (!s_runtimeHost)
    {
        return false;
    }

    HRESULT hr = s_runtimeHost->Start();
    if (FAILED(hr))
    {
        Log("Failed to start runtime host: 0x%08lX", hr);
        return false;
    }

    const std::wstring assemblyPath = GetExeDir() + L"\\" + EntryAssembly;
    DWORD retVal = 0;

    hr = s_runtimeHost->ExecuteInDefaultAppDomain(
        assemblyPath.c_str(),
        L"SHVDN.ScriptHookVDotNet",
        L"EntryPoint",
        L"",
        &retVal);

    if (FAILED(hr) || retVal != 0)
    {
        return false;
    }

    s_doInit = reinterpret_cast<VoidFunc>(GetRuntimeFunctionPtr(KEY_CLR_INITFUNC));
    s_doTick = reinterpret_cast<VoidFunc>(GetRuntimeFunctionPtr(KEY_CLR_TICKFUNC));
    s_doKeyboard = reinterpret_cast<KeyboardFunc>(GetRuntimeFunctionPtr(KEY_CLR_KBHFUNC));

    if (!s_doInit || !s_doTick || !s_doKeyboard)
    {
        return false;
    }

    s_initialized.store(true, std::memory_order_release);
    return true;
}

void CLRHost::Shutdown()
{
    s_initialized.store(false, std::memory_order_release);

    if (s_runtimeHost)
    {
        s_runtimeHost->Stop();
        s_runtimeHost->Release();
        s_runtimeHost = nullptr;
    }
}

bool CLRHost::IsInitialized()
{
    return s_initialized.load(std::memory_order_acquire);
}

void CLRHost::DoInit()
{
    s_doInit();
}

void CLRHost::DoTick()
{
    s_doTick();
}

void CLRHost::DoKeyboard(unsigned int keycode, bool keydown, bool ctrl, bool shift, bool alt)
{
    if (s_initialized.load(std::memory_order_acquire))
    {
        s_doKeyboard(keycode, keydown, ctrl, shift, alt);
    }
}

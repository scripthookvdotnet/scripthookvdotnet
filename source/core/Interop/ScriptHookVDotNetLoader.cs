//
// Copyright (C) 2026 crosire & kagikn & contributors
// License: https://github.com/scripthookvdotnet/scripthookvdotnet#license
//

using System;
using System.Runtime.InteropServices;

namespace SHVDN.Interop
{
    /// <summary>
    /// Represents a wrapper class containing functions exported by our loader assembly.
    /// </summary>
    internal class ScriptHookVDotNetLoader
    {
        private const string AssemblyName = "ScriptHookVDotNet-Loader.asi";

        [DllImport(AssemblyName, EntryPoint = "GetThreadContextFunctions", CallingConvention = CallingConvention.Cdecl)]
        private static extern unsafe void GetThreadContextFunctions(nint* outEnterMainThreadContextFunc, nint* outExitMainThreadContextFunc);

        [DllImport(AssemblyName, EntryPoint = "Reload", CallingConvention = CallingConvention.Cdecl)]
        private static extern void Reload();

        /// <summary>
        /// Retrieves two delegates from our loader assembly allowing us to spoof the tls context of any thread to match the game main thread.
        /// </summary>
        /// <param name="outEnterContextDelegate">The retrieving delegate for entering main thread tls context.</param>
        /// <param name="outExitContextDelegate">The retrieving delegate for exiting main thread tls context.</param>
        public static unsafe void GetThreadContextDelegates(out delegate* unmanaged[Cdecl]<IntPtr> outEnterContextDelegate, out delegate* unmanaged[Cdecl]<IntPtr, void> outExitContextDelegate)
        {
            nint enter = 0;
            nint exit = 0;

            GetThreadContextFunctions(&enter, &exit);

            outEnterContextDelegate = (delegate* unmanaged[Cdecl]<IntPtr>)enter;
            outExitContextDelegate = (delegate* unmanaged[Cdecl]<IntPtr, void>)exit;
        }

        /// <summary>
        /// Signals our loader assembly that the runtime should be reloaded next tick.
        /// </summary>
        public static void ForceReloadNextTick() => Reload();
    }
}

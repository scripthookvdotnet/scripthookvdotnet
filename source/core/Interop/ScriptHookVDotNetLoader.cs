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

        /*
         * We cannot safely use DllImport here as it would pin the loader assembly.
         * Which prevents SHV from reloading SHVDN.
         */

        // This MUST be initialized before `Import` is called, otherwise we get a null-pointer exception.
        private static IntPtr s_loaderModulePtr = Kernel32.GetModuleHandle(AssemblyName);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SetPtrDelegate([MarshalAs(UnmanagedType.LPStr)] string key, IntPtr value);

        private static readonly SetPtrDelegate s_setMethodHandlerDelegate =
            Marshal.GetDelegateForFunctionPointer<SetPtrDelegate>(Import("SetRuntimeFunctionPtr"));

        private static readonly unsafe delegate* unmanaged[Cdecl]<nint*, nint*, void> s_getThreadContextFunctionsDelegate
            = (delegate* unmanaged[Cdecl]<nint*, nint*, void>)Import("GetThreadContextFunctions");

        private static readonly unsafe delegate* unmanaged[Cdecl]<void> s_reloadDelegate
            = (delegate* unmanaged[Cdecl]<void>)Import("Reload");

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate void VoidDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate void KeyboardEventDelegate(
            uint keycode,
            [MarshalAs(UnmanagedType.U1)] bool keydown,
            [MarshalAs(UnmanagedType.U1)] bool ctrl,
            [MarshalAs(UnmanagedType.U1)] bool shift,
            [MarshalAs(UnmanagedType.U1)] bool alt);

        private static readonly VoidDelegate s_initFunc = ScriptHookVDotNet.Init;
        private static readonly VoidDelegate s_tickFunc = ScriptHookVDotNet.Tick;
        private static readonly KeyboardEventDelegate s_keyboardFunc =
            ScriptHookVDotNet.KeyboardMessage;

        /// <summary>
        /// Registers required functions of this runtime to our loader.
        /// </summary>
        public static void RegisterRuntime()
        {
            // Keep these method keys align with /loader/exports.h
            s_setMethodHandlerDelegate(
                "SHVDN.InitFuncAddr",
                Marshal.GetFunctionPointerForDelegate(s_initFunc));

            s_setMethodHandlerDelegate(
                "SHVDN.TickFuncAddr",
                Marshal.GetFunctionPointerForDelegate(s_tickFunc));

            s_setMethodHandlerDelegate(
                "SHVDN.KeyboardHandlerFuncAddr",
                Marshal.GetFunctionPointerForDelegate(s_keyboardFunc));

            s_loaderModulePtr = IntPtr.Zero;
        }

        /// <summary>
        /// Retrieves two delegates from our loader assembly allowing us to spoof the tls context of any thread to match the game main thread.
        /// </summary>
        /// <param name="outEnterContextDelegate">The retrieving delegate for entering main thread tls context.</param>
        /// <param name="outExitContextDelegate">The retrieving delegate for exiting main thread tls context.</param>
        public static unsafe void GetThreadContextDelegates(out delegate* unmanaged[Cdecl]<IntPtr> outEnterContextDelegate, out delegate* unmanaged[Cdecl]<IntPtr, void> outExitContextDelegate)
        {
            nint enter = 0;
            nint exit = 0;

            s_getThreadContextFunctionsDelegate(&enter, &exit);

            outEnterContextDelegate = (delegate* unmanaged[Cdecl]<IntPtr>)enter;
            outExitContextDelegate = (delegate* unmanaged[Cdecl]<IntPtr, void>)exit;
        }

        /// <summary>
        /// Signals our loader assembly that the runtime should be reloaded next tick.
        /// </summary>
        public static unsafe void ForceReloadNextTick() => s_reloadDelegate();

        /// <summary>
        /// Retrieves a <see cref="IntPtr"/> containing the address of the given function in our loader.
        /// </summary>
        /// <param name="entryPoint"></param>
        /// <returns></returns>
        private static IntPtr Import(string entryPoint)
        {
            return Kernel32.GetProcAddress(s_loaderModulePtr, entryPoint);
        }
    }
}

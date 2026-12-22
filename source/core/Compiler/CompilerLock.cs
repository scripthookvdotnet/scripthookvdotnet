namespace SHVDN.Compiler
{
    /// <summary>
    /// Serializes everything that touches the Roslyn assemblies (creating presets, compiling, emitting).
    /// </summary>
    /// <remarks>
    /// The Roslyn assemblies are embedded with Costura, and its resolve handler does not lock between checking
    /// whether an assembly is already loaded and loading it from the embedded bytes. When two threads touch Roslyn
    /// for the first time at once (the console compiler preset is created on a background thread while source
    /// scripts are compiled on the main thread), each of them can load its own copy of the same assembly. The types
    /// then no longer match and the background thread throws, e.g. a <see cref="System.MissingMethodException"/> in
    /// <c>CSharpCompilationOptions..ctor</c>, which terminates the game.
    /// This class deliberately references no Roslyn type, so taking the lock does not load Roslyn by itself.
    /// </remarks>
    internal static class CompilerLock
    {
        internal static readonly object SyncRoot = new object();
    }
}

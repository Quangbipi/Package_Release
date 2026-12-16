// No assembly references this define-gated integration; it registers itself at AfterAssembliesLoaded.
// AlwaysLinkAssembly makes the IL2CPP linker process it so the [Preserve]d Register root survives stripping.
[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

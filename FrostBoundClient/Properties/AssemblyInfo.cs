using MelonLoader;
using System.Reflection;

//This is a C# comment. Comments have no impact on compilation.

[assembly: AssemblyTitle(BuildInfo.ModName)]
[assembly: AssemblyCopyright($"Created by {BuildInfo.ModAuthor}")]

[assembly: AssemblyVersion("0.2.0.1")]
[assembly: AssemblyFileVersion("0.2.0.1")]
[assembly: AssemblyInformationalVersion(BuildInfo.ModVersion)]
[assembly: MelonInfo(typeof(FrostBound.ModMain), BuildInfo.ModName, BuildInfo.ModVersion, BuildInfo.ModName)]
[assembly: HarmonyDontPatchAll]

//This tells MelonLoader that the mod is only for The Long Dark.
[assembly: MelonGame("Hinterland", "TheLongDark")]

internal static class BuildInfo
{
	internal const string ModName = "FrostBound";
	internal const string ModAuthor = "Filigrani & REDcat";
	internal const string ModVersion = "0.2.0-alpha.1";
}

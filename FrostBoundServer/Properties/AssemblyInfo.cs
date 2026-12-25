using System.Reflection;

[assembly: AssemblyTitle(BuildInfo.Name)]
[assembly: AssemblyCopyright($"Created by {BuildInfo.Author}")]

[assembly: AssemblyVersion("0.1.2.1")]
[assembly: AssemblyFileVersion("0.1.2.1")]
[assembly: AssemblyInformationalVersion(BuildInfo.Version)]

internal static class BuildInfo
{
    internal const string Name = "FrostBound Server";
    internal const string Author = "Filigrani & REDcat";
    internal const string Version = "0.1.2-alpha.1";
}

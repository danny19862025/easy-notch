using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("linux")]
[assembly: AvaloniaTestApplication(typeof(EasyNotch.Tests.TestApp))]
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)] // they share the data folder

namespace EasyNotch.Tests;

public sealed class TestApp : Application
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    /// <summary>Everything the app stores goes to a throwaway folder, never the real one.</summary>
    [ModuleInitializer]
    internal static void UseTemporaryData()
    {
        string root = Directory.CreateTempSubdirectory("easy-notch-tests-").FullName;
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", Path.Combine(root, "data"));
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", Path.Combine(root, "config"));
        Environment.SetEnvironmentVariable("PATH", root); // no real players: the end-of-phase chime stays silent
        Directory.CreateDirectory(Path.Combine(root, "data"));
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Directory.Delete(root, recursive: true); } catch (IOException) { } };
    }
}

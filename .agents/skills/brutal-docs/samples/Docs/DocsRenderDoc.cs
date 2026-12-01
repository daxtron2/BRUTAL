/*
 * DocsRenderDoc
 *
 * Exercises Brutal.RenderDoc without requiring RenderDoc to be installed.
 * Checks the logger category, the initial controller state, the default
 * InitOptions values, the command-line gate, the version comparisons, the
 * [ApiVersion] annotations, and either the loaded or the failed-load branch
 * of LoadApi. The failed load uses a search path that does not exist, so no
 * hooks are installed. Captures are never triggered.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.RenderDoc@2026.10.3
#:package Ahwoo.Brutal.Logging@2026.10.3
#:package Ahwoo.Brutal.Strings@2026.10.2

using System.Reflection;
using System.Text;
using Brutal.Logging;
using Brutal.RenderDocApi;
using Microsoft.Extensions.Logging;
using static Brutal.RenderDocApi.Logger;

Console.WriteLine("== logger ==");

Console.WriteLine($"category=\"{Log.Name}\" enabled={Log.IsCategoryEnabled} callerInfo={Log.AppendCallerInfo} loggerNull={Log.Logger is null}");
Check(Log.Name == "RenderDoc", "the RenderDoc log category is named RenderDoc");
Check(ReferenceEquals(Log, LogCategory.Make("RenderDoc")), "Logger.Log is the shared category instance");
Check(Log.IsCategoryEnabled, "the category is enabled by default");
Check(!Log.AppendCallerInfo, "the category does not append caller info by default");
Check(!LogSystem.IsEnabled, "logging is disabled before Initialize");
Check(Log.Logger is null, "the category has no logger before Initialize");

Console.WriteLine("== initial state ==");

Console.WriteLine($"ApiLoaded={RenderDoc.ApiLoaded} IsAvailable={RenderDoc.IsAvailable} State={RenderDoc.State} Version={RenderDoc.Version}");
Check(!RenderDoc.ApiLoaded, "ApiLoaded is false before the first load attempt");
Check(!RenderDoc.IsAvailable, "IsAvailable is false before the first load attempt");
Check(RenderDoc.State == RenderDoc.ControllerState.NotLoaded, "State is NotLoaded before the first load attempt");
Check(RenderDoc.Version == new ApiVersion(-1, -1, -1), "Version is -1.-1.-1 before the first load attempt");

Console.WriteLine("== InitOptions defaults ==");

var defaults = new RenderDoc.InitOptions();
Console.WriteLine($"MinimumRequired={defaults.MinimumRequired} ShowOverlay={defaults.ShowOverlay} SearchPaths=[{string.Join(", ", defaults.SearchPaths)}]");
Check(defaults.MinimumRequired == ApiVersions.V1_0_0, "MinimumRequired defaults to V1_0_0");
Check(defaults.ShowOverlay, "ShowOverlay defaults to true");
Check(defaults.SearchPaths.Length == 1, "the default search path list has one entry");
Check(defaults.SearchPaths[0] == @"C:\Program Files\RenderDoc\renderdoc.dll", "the default search path is the Program Files DLL");

var defaultsAgain = new RenderDoc.InitOptions();
Check(ReferenceEquals(defaults.SearchPaths, defaultsAgain.SearchPaths), "every default InitOptions shares one search path array");

var commandLineOff = new RenderDoc.InitOptions(["--windowed"]);
Check(!RenderDoc.Initialize(commandLineOff), "Initialize returns false when the command line lacks --RenderDoc");
Check(!RenderDoc.ApiLoaded, "the command-line gate does not attempt a load");
Check(RenderDoc.State == RenderDoc.ControllerState.NotLoaded, "the command-line gate leaves State NotLoaded");
Check(defaultsAgain.SearchPaths[0] == @"C:\Program Files\RenderDoc\renderdoc.dll", "the gate does not clear the default search paths");

Console.WriteLine("== ApiVersion ==");

var v100 = new ApiVersion(1, 0, 0);
var v123 = new ApiVersion(1, 2, 3);
Console.WriteLine($"v100={v100} v123={v123}");
Check(v100.ToString() == "1.0.0", "ToString is Major.Minor.Patch");
Check(v123.CompareTo(new ApiVersion(1, 2, 3)) == 0, "CompareTo is zero for equal versions");
Check(new ApiVersion(1, 0, 1) > v100, "a patch bump sorts newer");
Check(new ApiVersion(1, 1, 0) > new ApiVersion(1, 0, 2), "a minor bump sorts newer than a patch bump");
Check(new ApiVersion(1, 2, 0) > new ApiVersion(1, 1, 99), "packed comparison treats 1.2.0 as newer than 1.1.99");

Span<char> utf16 = stackalloc char[16];
Check(v123.TryFormat(utf16, out var charsWritten, default, null) && utf16[..charsWritten].SequenceEqual("1.2.3"), "ISpanFormattable writes 1.2.3");
IUtf8SpanFormattable utf8 = v123;
Span<byte> utf8Bytes = stackalloc byte[16];
Check(utf8.TryFormat(utf8Bytes, out var bytesWritten, default, null) && utf8Bytes[..bytesWritten].SequenceEqual("1.2.3"u8), "IUtf8SpanFormattable writes 1.2.3");

var collidingMinor = new ApiVersion(1, 0, 100);
var collidingPatch = new ApiVersion(1, 1, 0);
Console.WriteLine($"packed collision: 1.0.100 vs 1.1.0 CompareTo={collidingMinor.CompareTo(collidingPatch)} equal={collidingMinor == collidingPatch}");
Check(collidingMinor.CompareTo(collidingPatch) == 0, "the packed form collides across minor and patch");
Check(collidingMinor != collidingPatch, "field equality rejects the packed collision");
Check(collidingMinor <= collidingPatch && collidingMinor >= collidingPatch, "both ordering operators accept the packed collision");

Console.WriteLine("== version annotations ==");

Console.WriteLine($"ShowReplayUI min={MinVersionOf(nameof(RenderDoc.ShowReplayUI))} TriggerMultiFrameCapture min={MinVersionOf(nameof(RenderDoc.TriggerMultiFrameCapture))} RemoveHooks min={MinVersionOf(nameof(RenderDoc.RemoveHooks))}");
Check(MinVersionOf(nameof(RenderDoc.RemoveHooks)) == new ApiVersion(1, 0, 0), "RemoveHooks is annotated 1.0");
Check(MinVersionOf(nameof(RenderDoc.TriggerMultiFrameCapture)) == new ApiVersion(1, 1, 0), "TriggerMultiFrameCapture is annotated 1.1");
Check(MinVersionOf(nameof(RenderDoc.ShowReplayUI)) == new ApiVersion(1, 5, 0), "ShowReplayUI is annotated 1.5");
Check(RenderDoc.VersionCheckEnabled, "version checks are enabled by default");
RenderDoc.VersionCheckEnabled = false;
Check(!RenderDoc.VersionCheckEnabled, "VersionCheckEnabled is writable");
RenderDoc.VersionCheckEnabled = true;

Console.WriteLine("== load ==");

var entries = new List<LogEntry>();
LogSystem.Initialize(builder => builder.AddProvider(new CaptureProvider(entries)).SetMinimumLevel(LogLevel.Trace));
Check(LogSystem.IsEnabled, "LogSystem.Initialize enables logging");
Check(Log.IsEnabled(LogLevel.Debug), "the RenderDoc category is enabled after Initialize");

var missingPath = Path.Combine(Path.GetTempPath(), $"brutal-renderdoc-docs-{Guid.NewGuid():N}", "renderdoc.dll");
Console.WriteLine($"missing search path: {missingPath}");
Check(!File.Exists(missingPath), "the test search path does not exist");

var loaded = RenderDoc.LoadApi(ApiVersions.V1_6_0, missingPath);
Console.WriteLine($"LoadApi={loaded} ApiLoaded={RenderDoc.ApiLoaded} IsAvailable={RenderDoc.IsAvailable} State={RenderDoc.State} Version={RenderDoc.Version}");

Check(RenderDoc.ApiLoaded, "ApiLoaded is true after a load attempt, even when it fails");
Check(loaded == RenderDoc.IsAvailable, "LoadApi returns IsAvailable");

if (RenderDoc.IsAvailable)
{
    Console.WriteLine("branch: API loaded");
    Check(loaded, "a successful load returns true");
    Check(RenderDoc.State == RenderDoc.ControllerState.LoadSuccess, "State is LoadSuccess after a successful load");
    RenderDoc.GetApiVersion(out var major, out var minor, out var patch);
    Check(RenderDoc.Version == new ApiVersion(major, minor, patch), "Version matches GetApiVersion");
    Check(RenderDoc.Version >= new ApiVersion(1, 6, 0), "the loaded API meets the requested minimum");
    Console.WriteLine($"Version={RenderDoc.Version} NumCaptures={RenderDoc.NumCaptures} template=\"{Encoding.UTF8.GetString(RenderDoc.CaptureFilePathTemplate)}\"");
}
else
{
    Console.WriteLine("branch: API not loaded");
    Check(!loaded, "a failed load returns false");
    Check(RenderDoc.State == RenderDoc.ControllerState.LoadFail, "State is LoadFail after a failed load");
    Check(RenderDoc.Version == new ApiVersion(-1, -1, -1), "Version stays -1.-1.-1 after a failed load");
    Check(!RenderDoc.IsAvailable, "IsAvailable is false after a failed load");
    Check(!RenderDoc.Initialize(), "Initialize returns false and does not retry after a failed load");
    Check(RenderDoc.ApiLoaded, "the failed state persists because ApiLoaded stays true");
}

foreach (var entry in entries)
    Console.WriteLine($"log [{entry.Category}] {entry.Level}: {entry.Message}");

var renderDocEntries = entries.Where(e => e.Category == "RenderDoc").ToArray();
Check(renderDocEntries.Length > 0, "the load attempt writes to the RenderDoc category");
if (RenderDoc.IsAvailable)
    Check(renderDocEntries.Any(e => e.Message.Contains("API loaded successfully")), "a successful load logs the version");
else
    Check(renderDocEntries.Any(e => e.Message.Contains("couldn't load API") || e.Message.Contains("failed to load API from")), "a failed load logs the failure");

Console.WriteLine($"capture helpers: not called, IsAvailable={RenderDoc.IsAvailable}");
Console.WriteLine("All assertions passed.");

static ApiVersion MinVersionOf(string methodName) =>
    typeof(RenderDoc).GetMethod(methodName)!.GetCustomAttribute<ApiVersionAttribute>()!.MinVersion;

static void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException($"Assertion failed: {name}");
    Console.WriteLine($"PASS {name}");
}

readonly record struct LogEntry(string Category, LogLevel Level, string Message);

sealed class CaptureProvider(List<LogEntry> entries) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new CaptureLogger(entries, categoryName);

    public void Dispose() { }

    sealed class CaptureLogger(List<LogEntry> entries, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            if (!IsEnabled(logLevel))
                return;
            lock (entries)
                entries.Add(new LogEntry(category, logLevel, formatter(state, exception)));
        }
    }
}

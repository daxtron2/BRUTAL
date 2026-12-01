/*
 * DocsLogging
 *
 * Exercises Brutal.Logging: LogSystem initialization with a custom
 * ILoggingBuilder, LogCategory.Make/Get/TryGet, the default category,
 * every level method and the dynamic level overload, LogString level
 * filtering, category and global enable switches, AppendCallerInfo, the
 * exception overloads, and the two logging exceptions. Also checks the
 * handler's suppression state, allocation-free suppressed calls, and
 * string/span pass-through. Captures entries in a custom ILoggerProvider,
 * prints them, and asserts which arrive.
 */

#:package Ahwoo.Brutal.Logging@2026.10.3
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Strings@2026.10.2

using System.Collections;
using System.Runtime.CompilerServices;
using Brutal.Logging;
using Brutal.Logging.Internal;
using Microsoft.Extensions.Logging;
using static Brutal.Logging.DefaultCategory;

Console.WriteLine("== defaults ==");

Console.WriteLine($"LogSystem.IsEnabled={LogSystem.IsEnabled} Default.Name=\"{Log.Name}\" Default.IsCategoryEnabled={Log.IsCategoryEnabled} Default.AppendCallerInfo={Log.AppendCallerInfo} Default.LoggerIsNull={Log.Logger is null}");
Check(!LogSystem.IsEnabled, "logging is disabled before Initialize");
Check(Log.Name == "Default", "DefaultCategory.Log is named Default");
Check(Log.IsCategoryEnabled, "a category is enabled by default");
Check(!Log.AppendCallerInfo, "caller info is not appended by default");
Check(Log.Logger is null, "DefaultCategory.Log has no logger before Initialize");

Check(ReferenceEquals(LogCategory.Make("Default"), Log), "Make returns the existing Default instance");
Check(ReferenceEquals(LogCategory.Get("Default"), Log), "Get returns the registered instance");
Check(LogCategory.TryGet("Default", out var found) && ReferenceEquals(found, Log), "TryGet returns the registered instance");
Check(!LogCategory.TryGet("Missing", out var missing) && missing is null, "TryGet reports false and a null category for an unknown name");

var missingThrew = false;
try
{
    _ = LogCategory.Get("Missing");
}
catch (KeyNotFoundException)
{
    missingThrew = true;
}
Check(missingThrew, "Get throws KeyNotFoundException for an unknown name");

var early = LogCategory.Make("Early");
Check(early.Logger is null, "a category made before Initialize has no logger");

Console.WriteLine("== not initialized ==");

// The global switch is public, so logging can be enabled with no factory behind it.
var notInitializedThrew = false;
LogSystem.IsEnabled = true;
try
{
    Log.Critical($"no factory {42}");
}
catch (LogNotInitializedException ex)
{
    notInitializedThrew = true;
    Console.WriteLine($"LogNotInitializedException: {ex.Message}");
    Check(ex is LogException, "LogNotInitializedException derives from LogException");
    Check(ex.Message == "Log not initialized. Call Log.Initialize before using the logging system.", "the exception carries the fixed message");
}
finally
{
    LogSystem.IsEnabled = false;
}
Check(notInitializedThrew, "logging with the global switch on and no factory throws LogNotInitializedException");

Console.WriteLine("== Initialize with minimum level Warning ==");

var capture = new CaptureProvider();
LogSystem.Initialize(builder =>
{
    builder.SetMinimumLevel(LogLevel.Warning);
    builder.AddProvider(capture);
});
Console.WriteLine($"after Initialize: IsEnabled={LogSystem.IsEnabled} Early.LoggerIsNull={early.Logger is null}");
Check(LogSystem.IsEnabled, "Initialize enables the system");
Check(early.Logger is not null, "Initialize assigns a logger to categories created earlier");

var named = LogCategory.Make("Sample.Named");
Check(ReferenceEquals(LogCategory.Make("Sample.Named"), named), "Make is idempotent by name");
Check(named.Logger is not null, "a category made after Initialize gets a logger immediately");

var levelEvaluations = 0;
named.Debug($"filtered {++levelEvaluations}");
Check(levelEvaluations == 0, "a level below the provider minimum does not evaluate the interpolated message");

named.Trace($"trace {1}");
named.Debug($"debug {2}");
named.Info($"info {3}");
named.Warning($"warning {4}");
named.Error($"error {5}");
named.Critical($"critical {6}");
Print(capture);
Check(capture.Count == 3, "only Warning, Error and Critical reach the provider at minimum level Warning");
Check(capture.Levels().SequenceEqual([LogLevel.Warning, LogLevel.Error, LogLevel.Critical]), "the captured levels are Warning, Error and Critical");
Check(!named.IsEnabled(LogLevel.Information), "IsEnabled(Information) is false below the provider minimum");
Check(named.IsEnabled(LogLevel.Warning), "IsEnabled(Warning) is true at the provider minimum");

Console.WriteLine("== Initialize with minimum level Trace ==");

capture.Clear();
LogSystem.Initialize(builder =>
{
    builder.SetMinimumLevel(LogLevel.Trace);
    builder.AddProvider(capture);
});

named.Trace($"trace {1}");
named.Debug($"debug {2}");
named.Info($"info {3}");
named.Warning($"warning {4}");
named.Error($"error {5}");
named.Critical($"critical {6}");
Print(capture);
Check(capture.Count == 6, "all six level methods reach the provider at minimum level Trace");
Check(capture.Levels().SequenceEqual([LogLevel.Trace, LogLevel.Debug, LogLevel.Information, LogLevel.Warning, LogLevel.Error, LogLevel.Critical]), "the captured levels are Trace through Critical in call order");

capture.Clear();
named.Log(LogLevel.Information, $"dynamic {7}");
Print(capture);
Check(capture.Count == 1 && capture[0].Level == LogLevel.Information && capture[0].Message == "dynamic 7", "Log(LogLevel, ...) logs at the requested level");

capture.Clear();
Log.Info("default category entry");
Print(capture);
Check(capture.Count == 1 && capture[0].Category == "Default", "DefaultCategory.Log logs under the Default category name");

Console.WriteLine("== category and global switches ==");

capture.Clear();
named.IsCategoryEnabled = false;
var categoryEvaluations = 0;
named.Warning($"category off {++categoryEvaluations}");
Check(categoryEvaluations == 0, "a disabled category does not evaluate the interpolated message");
Check(capture.Count == 0, "a disabled category reaches the provider with nothing");
named.IsCategoryEnabled = true;

capture.Clear();
LogSystem.IsEnabled = false;
var globalEvaluations = 0;
named.Critical($"global off {++globalEvaluations}");
Check(globalEvaluations == 0, "the global switch suppresses interpolation before it runs");
Check(capture.Count == 0, "the global switch reaches the provider with nothing");
LogSystem.IsEnabled = true;

Console.WriteLine("== handler and allocation ==");

capture.Clear();
named.IsCategoryEnabled = false;

_ = new LogString<Warning>(0, 0, named, out var disabledAppend);
Check(!disabledAppend, "the handler constructor reports a disabled category as not appendable");

// Warm up the suppressed path before measuring it.
named.Warning($"warmup {0}");
var suppressedBefore = GC.GetAllocatedBytesForCurrentThread();
named.Warning($"suppressed allocation {17}");
var suppressedAllocated = GC.GetAllocatedBytesForCurrentThread() - suppressedBefore;
Console.WriteLine($"suppressed interpolated allocation: {suppressedAllocated} bytes");
Check(suppressedAllocated == 0, "a suppressed interpolated call allocates nothing");

ReadOnlySpan<char> spanText = "span pass-through";
var spanBefore = GC.GetAllocatedBytesForCurrentThread();
named.Warning(spanText);
var spanAllocated = GC.GetAllocatedBytesForCurrentThread() - spanBefore;
Console.WriteLine($"suppressed span allocation: {spanAllocated} bytes");
Check(spanAllocated == 0, "a suppressed span pass-through allocates nothing");
Check(capture.Count == 0, "neither suppressed call reaches the provider");

named.IsCategoryEnabled = true;
capture.Clear();
named.Warning(spanText);
Check(capture.Count == 1 && capture[0].Message == "span pass-through", "a ReadOnlySpan<char> argument logs its text when enabled");

// A handler built while enabled is still discarded if the switch flips before the call.
capture.Clear();
var staleHandler = new LogString<Warning>(0, 0, named, out var staleAppend);
Check(staleAppend, "the handler constructor reports an enabled category as appendable");
named.IsCategoryEnabled = false;
named.Warning(staleHandler);
Check(capture.Count == 0, "a handler built while enabled is discarded when the category is disabled before the call");
named.IsCategoryEnabled = true;

capture.Clear();
_ = new LogString<Dynamic>(0, 0, named, LogLevel.Information, out var dynamicAppend);
Check(dynamicAppend, "the five-argument handler constructor takes the requested level");
_ = new LogString<Dynamic>(0, 0, named, LogLevel.None, out var noneAppend);
Check(!noneAppend, "the five-argument handler constructor honours the requested level filter");

var dynamicThrew = false;
try
{
    _ = default(Dynamic).Level;
}
catch (InvalidOperationException)
{
    dynamicThrew = true;
}
Check(dynamicThrew, "default(Dynamic).Level throws InvalidOperationException");

var dynamicCtorThrew = false;
try
{
    _ = new LogString<Dynamic>(0, 0, named, out _);
}
catch (InvalidOperationException)
{
    dynamicCtorThrew = true;
}
Check(dynamicCtorThrew, "the four-argument handler constructor throws for Dynamic");
Check(typeof(Dynamic).IsValueType && !RuntimeHelpers.IsReferenceOrContainsReferences<Dynamic>(), "Dynamic is an unmanaged value type");

Console.WriteLine("== caller info and exceptions ==");

capture.Clear();
named.AppendCallerInfo = true;
named.Info($"with caller info");
Print(capture);
Check(capture.Count == 1, "the caller-info entry reaches the provider");
Check(capture[0].Message.Contains("with caller info"), "the message is kept");
Check(capture[0].Message.Contains("DocsLogging.cs") && capture[0].Message.Contains("(in "), "AppendCallerInfo appends the file path and line number");
named.AppendCallerInfo = false;

capture.Clear();
named.Error(new InvalidOperationException("kaboom"));
Print(capture);
Check(capture.Count == 1 && capture[0].Level == LogLevel.Error, "the exception overload logs at Error");
Check(capture[0].Message.Contains("InvalidOperationException: kaboom"), "the exception overload writes the exception text");
Check(capture[0].Message.Contains("DocsLogging.cs"), "the exception overload appends caller info even when AppendCallerInfo is false");

Console.WriteLine("all logging checks passed");

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException($"check failed: {message}");
    Console.WriteLine($"  ok: {message}");
}

static void Print(CaptureProvider capture)
{
    foreach (var entry in capture)
        Console.WriteLine($"  [{entry.Category}] {entry.Level}: {entry.Message.Replace(Environment.NewLine, " | ")}");
}

internal sealed record CapturedEntry(string Category, LogLevel Level, string Message);

internal sealed class CaptureProvider : ILoggerProvider, IEnumerable<CapturedEntry>
{
    private readonly List<CapturedEntry> _entries = [];

    public int Count
    {
        get
        {
            lock (_entries)
                return _entries.Count;
        }
    }

    public CapturedEntry this[int index]
    {
        get
        {
            lock (_entries)
                return _entries[index];
        }
    }

    public void Clear()
    {
        lock (_entries)
            _entries.Clear();
    }

    public IEnumerable<LogLevel> Levels()
    {
        lock (_entries)
            return _entries.Select(entry => entry.Level).ToArray();
    }

    public IEnumerator<CapturedEntry> GetEnumerator()
    {
        lock (_entries)
            return ((IEnumerable<CapturedEntry>)_entries.ToArray()).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public ILogger CreateLogger(string categoryName) => new CaptureLogger(this, categoryName);

    public void Dispose() { }

    private void Add(string category, LogLevel level, string message)
    {
        lock (_entries)
            _entries.Add(new CapturedEntry(category, level, message));
    }

    private sealed class CaptureLogger(CaptureProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            owner.Add(category, logLevel, formatter(state, exception));
        }
    }
}

/*
 * DocsMonitorHost
 *
 * Covers Brutal.Monitor.Host: the public surface of Monitor, MonitorLoggerProvider and
 * MonitorLoggingStats; Monitor name validation; the background log writer's filtering,
 * formatting, raw lines, stats and crash-tail ring; the one-shot Configure contract; the
 * startup sweep that recovers a crash tail, rotates dead run logs into Archives, and
 * prunes archives and recovered tails; a held log file that leaves the writer with no file
 * and counts each drained line in LinesDiscarded; and a real Monitor that starts the packaged
 * subprocess, forwards LogTail and AddCollector, writes one first-chance dump plus its
 * crash log, throttles the second first-chance request and stops with exit code 0.
 *
 * The queue-overflow report, the 100 ms flush floor, negative retention and the ring sweep's
 * empty and failed branches run in-process. Paths that need a separate process, a dying host
 * or a stopped subprocess run in a bounded child started from this same file: one child exits
 * without disposing (the ProcessExit hooks), one dies from an unhandled exception (the ring is
 * preserved and recovered), three die in sequence with a configured last-chance dump and
 * KeepCount=2 (the native subprocess writes each dump under LastChance and retains the two
 * newest), and one stays silent so ProcessResponseReader's timeout is measured. On Windows a
 * suspended native subprocess is force-terminated to record a nonzero exit code; off Windows
 * the same monitor is stopped normally instead.
 *
 * The Monitor subprocess is the native executable the pinned package ships. Every wait is
 * bounded: dumps use a 10 s deadline, Stop uses the library's own 1 s command and 2 s exit
 * budgets, and each child gets 20 s. Prints PASS for every check.
 */

#:package Ahwoo.Brutal.Monitor.Host@2026.10.3

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Brutal.Logging;
using Brutal.Monitor.Common;
using Brutal.Monitor.Logging;
using Microsoft.Extensions.Logging;

using HostMonitor = Brutal.Monitor.Monitor;

// The same file is its own child process for the paths that need a separate or dying host.
// Child output stays on redirected pipes, so it never pollutes this run's PASS lines.
if (args.Length > 0 && args[0].StartsWith("--docs-child-", StringComparison.Ordinal))
{
    RunChild(args);
    return;
}

var originalDirectory = Environment.CurrentDirectory;
var root = Path.Combine(Path.GetTempPath(), "brutal-monitor-host-docs-" + Environment.ProcessId);
if (Directory.Exists(root))
    Directory.Delete(root, recursive: true);
Directory.CreateDirectory(root);
HostMonitor? monitor = null;

try
{
    Console.WriteLine("== public surface ==");
    var assembly = typeof(HostMonitor).Assembly;
    var exported = assembly.GetExportedTypes().Select(type => type.FullName!).OrderBy(name => name).ToArray();
    Console.WriteLine("assembly=" + assembly.GetName().Name + " types=" + string.Join(",", exported));
    Check(assembly.GetName().Name == "Brutal.Monitor.Host", "the assembly is Brutal.Monitor.Host");
    Check(exported.SequenceEqual(
        [
            "Brutal.Monitor.Logging.MonitorLoggerProvider",
            "Brutal.Monitor.Logging.MonitorLoggingStats",
            "Brutal.Monitor.Monitor",
        ]), "the assembly exports three public types in two namespaces");
    Check(exported.All(name => assembly.GetType(name)!.Namespace is "Brutal.Monitor" or "Brutal.Monitor.Logging"),
        "both public namespaces start with Brutal.Monitor");
    Check(!assembly.GetExportedTypes().Any(type => type.IsEnum), "the assembly declares no public enum");

    var monitorConstructor = typeof(HostMonitor).GetConstructor([typeof(string), typeof(LogLevel)])!;
    var minimumLevelParameter = monitorConstructor.GetParameters()[1];
    Check(minimumLevelParameter.HasDefaultValue && (LogLevel)minimumLevelParameter.DefaultValue! == LogLevel.Trace,
        "the Monitor minimum level defaults to LogLevel.Trace");
    Check(typeof(HostMonitor).GetProperty("LogProvider")!.SetMethod is null, "Monitor.LogProvider is read-only");
    Check(typeof(HostMonitor).GetProperty("SubprocessRunning")!.SetMethod is null, "Monitor.SubprocessRunning is read-only");
    Check(typeof(HostMonitor).GetProperty("SubprocessExitCode")!.SetMethod is null, "Monitor.SubprocessExitCode is read-only");
    Check(typeof(IDisposable).IsAssignableFrom(typeof(HostMonitor)), "Monitor implements IDisposable");
    Check(typeof(ILoggerProvider).IsAssignableFrom(typeof(MonitorLoggerProvider)),
        "MonitorLoggerProvider implements ILoggerProvider");
    Check(typeof(MonitorLoggingStats).IsValueType, "MonitorLoggingStats is a struct");
    var statFields = typeof(MonitorLoggingStats)
        .GetFields(BindingFlags.Public | BindingFlags.Instance)
        .Select(field => field.Name)
        .OrderBy(name => name)
        .ToArray();
    Console.WriteLine("statsFields=" + string.Join(",", statFields));
    Check(statFields.SequenceEqual(
        [
            "BytesWritten",
            "LinesDiscarded",
            "LinesDropped",
            "LinesWritten",
            "QueueCapacity",
            "QueueDepth",
            "RingSequence",
            "RingSlotCount",
            "RingSlotSize",
            "WriterFailed",
        ]), "MonitorLoggingStats exposes ten public instance fields");

    Console.WriteLine("== Monitor name validation ==");
    ExpectThrows<ArgumentNullException>(() => new HostMonitor(null!), "a null name is rejected with ArgumentNullException");
    ExpectThrows<ArgumentException>(() => new HostMonitor(""), "an empty name is rejected with ArgumentException");
    foreach (var name in new[] { "bad*name", "bad?name", "bad/name", "bad\\name" })
        ExpectThrows<ArgumentException>(() => new HostMonitor(name), $"the name \"{name}\" is rejected");
    var invalidCharName = new string(Path.GetInvalidFileNameChars()[0], 1);
    ExpectThrows<ArgumentException>(() => new HostMonitor(invalidCharName),
        "a name containing an invalid file-name character is rejected");

    Console.WriteLine("== MonitorLoggerProvider defaults ==");
    using (var defaults = new MonitorLoggerProvider())
    {
        var emptyStats = defaults.GetStats();
        Console.WriteLine($"defaults: level={defaults.MinimumLevel} trace={defaults.IsEnabled(LogLevel.Trace)} "
            + $"none={defaults.IsEnabled(LogLevel.None)} queue={emptyStats.QueueDepth}/{emptyStats.QueueCapacity} "
            + $"ring={emptyStats.RingSequence} log={defaults.LogFilePath ?? "<null>"} tail={defaults.CrashTailPath ?? "<null>"}");
        Check(defaults.MinimumLevel == LogLevel.Trace, "MinimumLevel defaults to Trace");
        Check(defaults.IsEnabled(LogLevel.Trace), "Trace is enabled by default");
        Check(defaults.IsEnabled(LogLevel.Critical), "Critical is enabled by default");
        Check(!defaults.IsEnabled(LogLevel.None), "LogLevel.None is never enabled");
        Check(defaults.LogFilePath is null, "LogFilePath is null before Configure");
        Check(defaults.CrashTailPath is null, "CrashTailPath is null before Configure");
        Check(defaults.LogFormatter is null, "LogFormatter is null by default");
        Check(emptyStats.QueueCapacity == 8192, "the queue capacity is 8192 before Configure");
        Check(emptyStats.QueueDepth == 0, "the queue depth is zero before Configure");
        Check(emptyStats.RingSequence == 0 && emptyStats.RingSlotCount == 0 && emptyStats.RingSlotSize == 0,
            "the ring counters are zero before Configure");
        Check(emptyStats.LinesWritten == 0 && emptyStats.BytesWritten == 0 && emptyStats.LinesDropped == 0
            && emptyStats.LinesDiscarded == 0 && !emptyStats.WriterFailed, "the writer counters start at zero");

        defaults.MinimumLevel = LogLevel.Warning;
        Check(defaults.MinimumLevel == LogLevel.Warning, "MinimumLevel stores the assigned level");
        Check(!defaults.IsEnabled(LogLevel.Information), "a level below MinimumLevel is disabled");
        Check(defaults.IsEnabled(LogLevel.Warning), "MinimumLevel itself is enabled");
    }

    var explicitLevel = new MonitorLoggerProvider(LogLevel.Error);
    Check(explicitLevel.MinimumLevel == LogLevel.Error, "the level constructor stores MinimumLevel");
    Check(!explicitLevel.IsEnabled(LogLevel.Warning) && explicitLevel.IsEnabled(LogLevel.Critical),
        "the level constructor gates the gap between the two levels");
    explicitLevel.Dispose();
    explicitLevel.Dispose();
    Check(true, "MonitorLoggerProvider.Dispose is idempotent");

    var noStats = new MonitorLoggingStats();
    Check(noStats.QueueDepth == 0 && noStats.QueueCapacity == 0 && noStats.LinesWritten == 0
        && noStats.BytesWritten == 0 && noStats.LinesDropped == 0 && noStats.LinesDiscarded == 0
        && !noStats.WriterFailed && noStats.RingSequence == 0 && noStats.RingSlotCount == 0
        && noStats.RingSlotSize == 0, "a new MonitorLoggingStats is all zero");

    Console.WriteLine("== Configure contract ==");
    var missingProvider = new MonitorLoggerProvider();
    ExpectThrows<DirectoryNotFoundException>(
        () => missingProvider.Configure(new LoggerOptions { LogDirectory = Path.Combine(root, "absent-logs") }, "missing"),
        "Configure throws DirectoryNotFoundException when the log directory is missing");
    Check(missingProvider.LogFilePath is null, "a failed Configure leaves LogFilePath null");
    missingProvider.Dispose();

    var twiceDirectory = Path.Combine(root, "twice");
    Directory.CreateDirectory(twiceDirectory);
    var twiceProvider = new MonitorLoggerProvider();
    twiceProvider.Configure(new LoggerOptions { LogDirectory = twiceDirectory }, "twice");
    var twiceLog = twiceProvider.LogFilePath;
    ExpectThrows<InvalidOperationException>(
        () => twiceProvider.Configure(new LoggerOptions { LogDirectory = twiceDirectory }, "twice"),
        "Configure throws InvalidOperationException when the writer is already open");
    Check(twiceProvider.LogFilePath == twiceLog, "the second Configure leaves the open log path unchanged");
    twiceProvider.Dispose();

    Console.WriteLine("== invalid configuration ==");
    var invalidProvider = new MonitorLoggerProvider();
    ExpectThrows<ArgumentNullException>(
        () => invalidProvider.Configure(new LoggerOptions { LogDirectory = null! }, "invalid"),
        "Configure throws ArgumentNullException when LogDirectory is null");
    ExpectThrows<ArgumentException>(
        () => invalidProvider.Configure(new LoggerOptions { LogDirectory = "invalid\0path" }, "invalid"),
        "Configure throws ArgumentException for a directory that Path.GetFullPath rejects");
    invalidProvider.Dispose();

    Console.WriteLine("== Start before logging is initialized ==");
    Check(!LogSystem.IsEnabled, "the log system starts disabled in this process");
    try
    {
        // Enabled with no factory: LogCategory.Make caches a category with a null logger, and
        // Start's first log call throws that out of the constructor before any process is started.
        LogSystem.IsEnabled = true;
        ExpectThrows<LogNotInitializedException>(
            () => new HostMonitor("Docs.Uninitialized sample"),
            "a Monitor constructed with logging enabled but no factory throws LogNotInitializedException from Start");
    }
    finally
    {
        LogSystem.IsEnabled = false;
    }

    Check(!LogSystem.IsEnabled, "the probe leaves the log system disabled");

    Console.WriteLine("== logging pipeline ==");
    var logDirectory = Path.Combine(root, "logs");
    Directory.CreateDirectory(logDirectory);
    var provider = new MonitorLoggerProvider(LogLevel.Warning)
    {
        LogFormatter = (level, category, message) =>
            category == "Docs.Sample" ? $"[{level}] {category}: {message}" : message,
    };
    provider.Configure(new LoggerOptions
    {
        LogDirectory = logDirectory,
        FlushIntervalMs = 0,
        MaxArchives = 3,
    }, "Docs.Host sample");

    var logPath = provider.LogFilePath;
    var ringPath = provider.CrashTailPath;
    Console.WriteLine($"log={Path.GetFileName(logPath ?? "<null>")} ring={Path.GetFileName(ringPath ?? "<null>")}");
    Check(logPath is not null && ringPath is not null, "Configure creates a log file and a crash-tail ring");
    Check(Path.GetDirectoryName(logPath) == logDirectory, "the log file is created in LogDirectory");
    Check(Regex.IsMatch(Path.GetFileName(logPath!),
        @"^Docs\.Host sample\.\d{6}-\d{6}\.\d+\.log$"),
        "the log file is <name>.<yyMMdd-HHmmss>.<pid>.log");
    Check(ringPath == logPath + ".ring", "the ring is the log path plus .ring");
    Check(File.Exists(ringPath), "the ring file exists once logging is configured");

    provider.AddMessage("raw marker");
    provider.AddMessage(LogLevel.Information, "Docs.Sample", "filtered info");
    provider.AddMessage(LogLevel.Warning, "Docs.Sample", "warn message");
    var logger = provider.CreateLogger("Docs.Sample");
    Check(logger.IsEnabled(LogLevel.Error), "CreateLogger forwards IsEnabled to the provider");
    Check(!logger.IsEnabled(LogLevel.Information), "the logger honours MinimumLevel");
    Check(logger.BeginScope("unused scope") is null, "BeginScope returns null");
    logger.Log(LogLevel.Error, new EventId(7), "logger error", new InvalidOperationException("boom"),
        (state, _) => state);

    var stats = WaitForStats(provider, value => value.LinesWritten >= 3, TimeSpan.FromSeconds(5));
    Console.WriteLine($"stats: q={stats.QueueDepth}/{stats.QueueCapacity} written={stats.LinesWritten} "
        + $"bytes={stats.BytesWritten} dropped={stats.LinesDropped} discarded={stats.LinesDiscarded} "
        + $"failed={stats.WriterFailed} ring={stats.RingSequence}/{stats.RingSlotCount}/{stats.RingSlotSize}");
    Check(stats.LinesWritten == 3, "three enabled lines reach the writer thread");
    Check(stats.BytesWritten > 0, "the writer counts UTF-8 bytes");
    Check(stats.LinesDropped == 0 && stats.LinesDiscarded == 0 && !stats.WriterFailed,
        "no line is dropped, discarded or lost to a failed writer");
    Check(stats.QueueCapacity == 8192 && stats.QueueDepth == 0, "the queue is drained after the lines are written");
    Check(stats.RingSequence == 3, "the ring receives one record per queued line");
    Check(stats.RingSlotCount == 1024 && stats.RingSlotSize == 4096,
        "the ring uses the default 1024 slots of 4096 bytes");

    var liveLog = WaitForText(logPath!, "raw marker", TimeSpan.FromSeconds(5));
    Console.WriteLine("logText=" + liveLog.Replace("\r\n", "|"));
    Check(liveLog.Contains("raw marker", StringComparison.Ordinal), "a raw AddMessage line is written");
    Check(liveLog.Contains("[Warning] Docs.Sample: warn message", StringComparison.Ordinal),
        "the formatter decorates a category line");
    Check(liveLog.Contains("[Error] Docs.Sample: logger error", StringComparison.Ordinal),
        "an ILogger call is formatted with its level and category");
    Check(liveLog.Contains("System.InvalidOperationException: boom", StringComparison.Ordinal),
        "ILogger.Log appends the exception to the message");
    Check(!liveLog.Contains("filtered info", StringComparison.Ordinal),
        "a line below MinimumLevel is dropped before formatting");

    var tailOutput = Path.Combine(root, "tail.txt");
    var recovered = CrashTailSnapshot.TryWrite(ringPath!, tailOutput);
    var tailText = File.ReadAllText(tailOutput);
    Console.WriteLine($"tail={recovered} header=\"{File.ReadAllLines(tailOutput)[0]}\"");
    Check(recovered == 3, "the ring holds three records");
    Check(tailText.Contains("[Brutal.Monitor] the most recent 3 log lines", StringComparison.Ordinal),
        "the crash tail header counts the recovered records");
    Check(tailText.Contains("warn message", StringComparison.Ordinal)
        && tailText.Contains("logger error", StringComparison.Ordinal)
        && tailText.Contains("System.InvalidOperationException: boom", StringComparison.Ordinal),
        "the ring stores every plain message and the exception text");
    Check(!tailText.Contains("[Warning] Docs.Sample", StringComparison.Ordinal),
        "the ring is written before the formatter decorates a line");

    PreserveCrashTail(provider);
    provider.Dispose();
    Check(File.Exists(ringPath), "PreserveCrashTail keeps the ring after Dispose");
    Check(File.Exists(logPath), "Dispose keeps the log file");
    Check(CrashTailSnapshot.TryWrite(ringPath!, Path.Combine(root, "tail-after-dispose.txt")) == 3,
        "a preserved ring still yields its three records");
    var disposedLength = new FileInfo(logPath!).Length;
    provider.AddMessage("after dispose");
    Thread.Sleep(100);
    Check(new FileInfo(logPath!).Length == disposedLength, "AddMessage after Dispose writes nothing");
    File.Delete(ringPath!);

    Console.WriteLine("== flush floor ==");
    var drainWaitField = typeof(MonitorLoggerProvider).Assembly
        .GetType("Brutal.Monitor.Logging.BackgroundLogWriter")!
        .GetField("DrainWaitMs", BindingFlags.NonPublic | BindingFlags.Static)!;
    var drainWait = (int)drainWaitField.GetRawConstantValue()!;
    var flushLogs = Path.Combine(root, "flush");
    Directory.CreateDirectory(flushLogs);
    var flushProvider = new MonitorLoggerProvider();
    flushProvider.Configure(new LoggerOptions { LogDirectory = flushLogs, FlushIntervalMs = 0 }, "flush");
    var flushLog = flushProvider.LogFilePath!;
    flushProvider.AddMessage("flush marker");
    Check(WaitForText(flushLog, "flush marker", TimeSpan.FromSeconds(2)).Contains("flush marker", StringComparison.Ordinal),
        "the first line is in the file once the floored flush lands");
    // A line added right after a flush must wait a whole drain tick, whatever the startup timing was
    var firstLength = new FileInfo(flushLog).Length;
    var flushStart = Environment.TickCount64;
    flushProvider.AddMessage("flush marker 2");
    while (new FileInfo(flushLog).Length == firstLength && Environment.TickCount64 - flushStart < 3000)
        Thread.Sleep(5);
    var flushDelay = Environment.TickCount64 - flushStart;
    Console.WriteLine($"flush: interval=0 drainTick={drainWait} second line visible after {flushDelay} ms");
    Check(drainWait == 100, "the writer's drain tick is 100 ms");
    Check(flushDelay >= drainWait / 2,
        "FlushIntervalMs=0 does not flush immediately: the next line waits for the 100 ms drain tick");
    Check(flushDelay <= 1500, "the floored flush still lands well inside the test's deadline");
    flushProvider.Dispose();

    Console.WriteLine("== queue overflow ==");
    var dropLogs = Path.Combine(root, "drops");
    Directory.CreateDirectory(dropLogs);
    var dropProvider = new MonitorLoggerProvider();
    // A formatter that sleeps on the writer thread slows the drain without touching the callers
    dropProvider.LogFormatter = (_, _, message) =>
    {
        Thread.Sleep(1);
        return message;
    };
    dropProvider.Configure(new LoggerOptions { LogDirectory = dropLogs, FlushIntervalMs = 0 }, "drop");
    var dropLog = dropProvider.LogFilePath!;
    for (var i = 0; i < 20000; i++)
        dropProvider.AddMessage(LogLevel.Information, "Docs.Drop", "drop line " + i);
    // Let the backlog drain at full speed so the report line reaches the file
    dropProvider.LogFormatter = null;
    var dropStats = WaitForStats(
        dropProvider,
        value => value.LinesDropped > 0 && value.QueueDepth == 0
            && value.LinesWritten + value.LinesDropped >= 20000,
        TimeSpan.FromSeconds(10));
    Console.WriteLine($"drops: dropped={dropStats.LinesDropped} written={dropStats.LinesWritten} "
        + $"depth={dropStats.QueueDepth}");
    Check(dropStats.LinesDropped > 0, "the bounded queue counts overflow evictions in LinesDropped");
    Check(dropStats.LinesWritten + dropStats.LinesDropped >= 20000,
        "every queued line is either written or counted as dropped");
    var dropText = WaitForText(dropLog, "queue overflow", TimeSpan.FromSeconds(5));
    var dropReport = Regex.Match(dropText, @"\[Brutal\.Monitor\] dropped (\d+) log messages \(queue overflow\)");
    Console.WriteLine("dropReport=\"" + (dropReport.Success ? dropReport.Value : "<none>") + "\"");
    Check(dropReport.Success, "the writer reports the overflow in the log");
    Check(dropReport.Success && long.Parse(dropReport.Groups[1].Value, CultureInfo.InvariantCulture) > 0
        && long.Parse(dropReport.Groups[1].Value, CultureInfo.InvariantCulture) <= dropStats.LinesDropped,
        "the report line counts at least the reported drops, no more than the total");
    dropProvider.Dispose();

    Console.WriteLine("== startup sweep, rotation and retention ==");
    var sweepDirectory = Path.Combine(root, "sweep");
    var sweepLogs = Path.Combine(sweepDirectory, "logs");
    var sweepArchives = Path.Combine(sweepLogs, "Archives");
    Directory.CreateDirectory(sweepLogs);
    Directory.CreateDirectory(sweepArchives);

    var previous = new MonitorLoggerProvider(LogLevel.Trace);
    previous.Configure(new LoggerOptions { LogDirectory = sweepLogs, FlushIntervalMs = 1, MaxArchives = 2 }, "sweep");
    previous.AddMessage("tail one");
    previous.AddMessage("tail two");
    WaitForStats(previous, value => value.RingSequence >= 2, TimeSpan.FromSeconds(5));
    var previousLog = previous.LogFilePath!;
    var previousRing = previous.CrashTailPath!;
    var previousStem = Path.GetFileName(previousLog)[..^4];
    PreserveCrashTail(previous);
    previous.Dispose();
    Check(File.Exists(previousRing), "the previous run keeps its ring after a simulated crash");

    // Dates stay close to today so the two-digit yyMMdd sort order matches real time.
    var today = DateTime.Now;
    var deadDate = today.AddDays(-3);
    var deadStamp = deadDate.ToString("yyMMdd", CultureInfo.InvariantCulture);
    var oldestStamp = today.AddDays(-5).ToString("yyMMdd", CultureInfo.InvariantCulture);
    var olderStamp = today.AddDays(-4).ToString("yyMMdd", CultureInfo.InvariantCulture);
    var olderTailName = today.AddDays(-2).ToString("yyMMdd", CultureInfo.InvariantCulture);
    var newerTailName = today.AddDays(-1).ToString("yyMMdd", CultureInfo.InvariantCulture);

    var deadLog = Path.Combine(sweepLogs, "sweep." + deadStamp + "-010101.4242.log");
    File.WriteAllText(deadLog, "dead run\n");
    File.SetLastWriteTime(deadLog, deadDate.Date.AddHours(1).AddMinutes(1).AddSeconds(1));
    var oldArchiveOne = Path.Combine(sweepArchives, "sweep." + oldestStamp + ".0.log");
    var oldArchiveTwo = Path.Combine(sweepArchives, "sweep." + olderStamp + ".0.log");
    File.WriteAllText(oldArchiveOne, "old one\n");
    File.WriteAllText(oldArchiveTwo, "old two\n");

    var olderTail = Path.Combine(sweepLogs, "sweep." + olderTailName + "-000000.1.previous-crash.log");
    var newerTail = Path.Combine(sweepLogs, "sweep." + newerTailName + "-000000.2.previous-crash.log");
    File.WriteAllText(olderTail, "older tail\n");
    File.WriteAllText(newerTail, "newer tail\n");
    File.SetLastWriteTimeUtc(olderTail, today.AddDays(-10).ToUniversalTime());
    File.SetLastWriteTimeUtc(newerTail, today.AddDays(-9).ToUniversalTime());

    var heldLog = Path.Combine(sweepLogs, "sweep." + oldestStamp + "-020202.8888.log");
    File.WriteAllText(heldLog, "held by a live instance\n");
    var previousArchiveStamp = File.GetLastWriteTime(previousLog).ToString("yyMMdd", CultureInfo.InvariantCulture);

    using (var holder = new FileStream(heldLog, FileMode.Open, FileAccess.Read, FileShare.None))
    {
        var next = new MonitorLoggerProvider(LogLevel.Trace);
        next.Configure(new LoggerOptions { LogDirectory = sweepLogs, FlushIntervalMs = 1, MaxArchives = 2 }, "sweep");
        var nextStats = WaitForStats(next, value => value.LinesWritten >= 1, TimeSpan.FromSeconds(5));
        var nextLog = next.LogFilePath!;
        var recoveryNote = $"[Brutal.Monitor] recovered 2 log lines from {Path.GetFileName(previousRing)}";
        var nextText = WaitForText(nextLog, "recovered", TimeSpan.FromSeconds(5));
        Console.WriteLine($"sweep: stats={nextStats.LinesWritten} log=\"{nextText.Replace("\r\n", "|")}\"");
        Console.WriteLine($"archives={string.Join(",", Directory.GetFiles(sweepArchives).Select(Path.GetFileName).OrderBy(n => n))}");
        Console.WriteLine($"tails={string.Join(",", Directory.GetFiles(sweepLogs, "*previous-crash.log").Select(Path.GetFileName).OrderBy(n => n))}");

        Check(File.Exists(nextLog), "the next run opens a log at its own run path");
        Check(File.Exists(Path.Combine(sweepLogs, previousStem + ".previous-crash.log")),
            "the sweep recovers the dead run's ring into <stem>.previous-crash.log");
        Check(File.ReadAllLines(Path.Combine(sweepLogs, previousStem + ".previous-crash.log"))[0]
            .StartsWith("[Brutal.Monitor] the most recent 2 log lines", StringComparison.Ordinal),
            "the recovered tail starts with the snapshot header");
        Check(CrashTailSnapshot.TryWrite(previousRing, Path.Combine(sweepDirectory, "fresh-ring.txt")) == 0,
            "the next run replaces the recovered ring with a fresh empty ring");
        Check(nextText.Contains(recoveryNote, StringComparison.Ordinal),
            "the new log records the recovery note");
        Check(File.Exists(Path.Combine(sweepArchives, "sweep." + deadStamp + ".0.log")),
            "a dead run log is moved into Archives as <name>.<yyMMdd>.<index>.log");
        Check(!File.Exists(deadLog), "the rotated log leaves the log directory");
        Check(File.Exists(Path.Combine(sweepArchives, "sweep." + previousArchiveStamp + ".0.log")),
            "the previous run's own log is archived at the next start");
        Check(!File.Exists(oldArchiveOne) && !File.Exists(oldArchiveTwo),
            "MaxArchives=2 deletes the two oldest archives");
        Check(!File.Exists(olderTail) && File.Exists(newerTail),
            "recovered tails keep the newest MaxArchives files");
        Check(File.Exists(heldLog), "a log held by a live instance is not rotated");
        next.Dispose();
    }
    Check(File.Exists(heldLog), "the held log survives after the holder closes");
    Check(new FileInfo(Path.Combine(sweepArchives, "sweep." + previousArchiveStamp + ".0.log")).Length > 0,
        "the archived previous log keeps its content");

    var keepDirectory = Path.Combine(root, "keep");
    var keepLogs = Path.Combine(keepDirectory, "logs");
    var keepArchives = Path.Combine(keepLogs, "Archives");
    Directory.CreateDirectory(keepLogs);
    Directory.CreateDirectory(keepArchives);
    var keepDead = Path.Combine(keepLogs, "keep." + deadStamp + "-010101.4242.log");
    File.WriteAllText(keepDead, "keep dead\n");
    File.SetLastWriteTime(keepDead, deadDate.Date.AddHours(1).AddMinutes(1).AddSeconds(1));
    var keepArchive = Path.Combine(keepArchives, "keep." + oldestStamp + ".0.log");
    File.WriteAllText(keepArchive, "keep old\n");
    var keepTailOne = Path.Combine(keepLogs, "keep.200101-000000.1.previous-crash.log");
    var keepTailTwo = Path.Combine(keepLogs, "keep.200102-000000.2.previous-crash.log");
    File.WriteAllText(keepTailOne, "keep tail one\n");
    File.WriteAllText(keepTailTwo, "keep tail two\n");
    var keepProvider = new MonitorLoggerProvider();
    keepProvider.Configure(new LoggerOptions { LogDirectory = keepLogs, FlushIntervalMs = 1, MaxArchives = 0 }, "keep");
    Check(File.Exists(Path.Combine(keepArchives, "keep." + deadStamp + ".0.log")), "MaxArchives=0 still archives a dead log");
    Check(File.Exists(keepArchive), "MaxArchives=0 deletes no archive");
    Check(File.Exists(keepTailOne) && File.Exists(keepTailTwo),
        "MaxArchives=0 deletes no recovered tail");
    keepProvider.Dispose();

    var retainLogs = Path.Combine(root, "retain-logs");
    var retainArchives = Path.Combine(retainLogs, "Archives");
    Directory.CreateDirectory(retainLogs);
    Directory.CreateDirectory(retainArchives);
    var retainDead = Path.Combine(retainLogs, "retain." + deadStamp + "-010101.4242.log");
    File.WriteAllText(retainDead, "retain dead\n");
    File.SetLastWriteTime(retainDead, deadDate.Date.AddHours(1).AddMinutes(1).AddSeconds(1));
    var retainOldArchive = Path.Combine(retainArchives, "retain." + oldestStamp + ".0.log");
    File.WriteAllText(retainOldArchive, "retain old\n");
    var retainTailOne = Path.Combine(retainLogs, "retain.200101-000000.1.previous-crash.log");
    var retainTailTwo = Path.Combine(retainLogs, "retain.200102-000000.2.previous-crash.log");
    File.WriteAllText(retainTailOne, "retain tail one\n");
    File.WriteAllText(retainTailTwo, "retain tail two\n");

    var negativeProvider = new MonitorLoggerProvider();
    negativeProvider.Configure(new LoggerOptions { LogDirectory = retainLogs, FlushIntervalMs = 1, MaxArchives = -1 }, "retain");
    Check(File.Exists(Path.Combine(retainArchives, "retain." + deadStamp + ".0.log")),
        "MaxArchives=-1 still archives a dead log");
    Check(File.Exists(retainOldArchive), "MaxArchives=-1 deletes no archive");
    Check(File.Exists(retainTailOne) && File.Exists(retainTailTwo),
        "MaxArchives=-1 deletes no recovered tail");
    negativeProvider.Dispose();

    Console.WriteLine("== ring sweep: empty and failed rings ==");
    var ringEdgeRoot = Path.Combine(root, "ring-edge");
    Directory.CreateDirectory(ringEdgeRoot);
    var ringStamp = DateTime.Now.ToString("yyMMdd-HHmmss", CultureInfo.InvariantCulture);

    // A valid ring header with no published slot: CrashTailSnapshot returns 0, so the sweep must delete it
    var emptyRing = Path.Combine(ringEdgeRoot, "empty." + ringStamp + ".4242.log.ring");
    using (var header = new BinaryWriter(File.Create(emptyRing)))
    {
        header.Write(0x4C49_4154_5242_4D42L);
        header.Write(1);
        header.Write(1);
        header.Write(4096);
        header.Write(new byte[4096]);
    }

    var emptyOutput = Path.Combine(ringEdgeRoot, "empty." + ringStamp + ".4242.previous-crash.log");
    Check(CrashTailSnapshot.TryWrite(emptyRing, emptyOutput) == 0,
        "a ring with a valid header and no records snapshots to 0");
    Check(!File.Exists(emptyOutput), "a zero-record snapshot writes no tail file");

    // A truncated ring cannot be mapped, so the snapshot fails and the sweep must keep it for a retry
    var failedRing = Path.Combine(ringEdgeRoot, "failed." + ringStamp + ".4243.log.ring");
    File.WriteAllBytes(failedRing, []);
    Check(CrashTailSnapshot.TryWrite(failedRing, Path.Combine(ringEdgeRoot, "failed.txt")) == CrashTailSnapshot.SnapshotFailed,
        "an empty ring file reports SnapshotFailed");

    var emptySweep = new MonitorLoggerProvider();
    emptySweep.Configure(new LoggerOptions { LogDirectory = ringEdgeRoot, FlushIntervalMs = 0 }, "empty");
    Check(!File.Exists(emptyRing), "the sweep deletes a ring whose snapshot recovered no records");
    Check(!File.Exists(emptyOutput), "the sweep writes no recovered tail for an empty ring");
    emptySweep.Dispose();

    var failedSweep = new MonitorLoggerProvider();
    failedSweep.Configure(new LoggerOptions { LogDirectory = ringEdgeRoot, FlushIntervalMs = 0 }, "failed");
    Check(File.Exists(failedRing), "the sweep keeps a ring whose snapshot failed, for the next run to retry");
    failedSweep.Dispose();
    File.Delete(failedRing);

    // A ring that is not this library's (zero magic) reports NoTail, which the sweep also deletes
    var foreignRing = Path.Combine(ringEdgeRoot, "foreign." + ringStamp + ".4244.log.ring");
    File.WriteAllBytes(foreignRing, new byte[64 + 4096]);
    Check(CrashTailSnapshot.TryWrite(foreignRing, Path.Combine(ringEdgeRoot, "foreign.txt")) == CrashTailSnapshot.NoTail,
        "a ring with zeroed magic reports NoTail");
    var foreignSweep = new MonitorLoggerProvider();
    foreignSweep.Configure(new LoggerOptions { LogDirectory = ringEdgeRoot, FlushIntervalMs = 0 }, "foreign");
    Check(!File.Exists(foreignRing), "the sweep deletes a NoTail ring");
    foreignSweep.Dispose();

    Console.WriteLine("== Monitor lifecycle and first-chance dump ==");
    Environment.CurrentDirectory = root;
    Directory.CreateDirectory(Path.Combine(root, "relDumps"));
    var monitorLogs = Path.Combine(root, "monitor-logs");
    var dumpDirectory = Path.Combine(root, "dumps");
    Directory.CreateDirectory(monitorLogs);
    Directory.CreateDirectory(dumpDirectory);

    monitor = new HostMonitor("Docs.Host sample");
    Console.WriteLine($"started running={monitor.SubprocessRunning} exit={monitor.SubprocessExitCode} "
        + $"provider={monitor.LogProvider.MinimumLevel}");
    Check(monitor.SubprocessRunning, "the Monitor starts the packaged subprocess beside the sample");
    Check(monitor.SubprocessExitCode == -1, "SubprocessExitCode is -1 while the subprocess runs");
    Check(monitor.LogProvider.MinimumLevel == LogLevel.Trace, "Monitor passes its minimum level to its provider");

    LogSystem.Initialize(builder => builder.SetMinimumLevel(LogLevel.Trace).AddProvider(monitor.LogProvider));
    Check(LogSystem.IsEnabled, "LogSystem.Initialize enables the framework logging path");

    ExpectThrows<ArgumentNullException>(
        () => monitor.AddLogger(new LoggerOptions { LogDirectory = null! }),
        "AddLogger throws ArgumentNullException when LogDirectory is null");
    ExpectThrows<ArgumentException>(
        () => monitor.AddLogger(new LoggerOptions { LogDirectory = "invalid\0path" }),
        "AddLogger throws ArgumentException for a directory that Path.GetFullPath rejects");
    ExpectThrows<DirectoryNotFoundException>(
        () => monitor.AddLogger(new LoggerOptions { LogDirectory = Path.Combine(root, "absent-monitor-logs") }),
        "AddLogger throws DirectoryNotFoundException when the log directory is missing");
    Check(monitor.LogProvider.LogFilePath is null, "the failed AddLogger leaves file logging disabled");

    monitor.AddLogger(new LoggerOptions { LogDirectory = monitorLogs, FlushIntervalMs = 0, MaxArchives = 1 });
    var monitorLog = monitor.LogProvider.LogFilePath!;
    var monitorRing = monitor.LogProvider.CrashTailPath!;
    Console.WriteLine($"monitorLog={Path.GetFileName(monitorLog)}");
    Check(File.Exists(monitorLog), "AddLogger creates the monitor's log file");
    Check(Regex.IsMatch(Path.GetFileName(monitorLog),
        @"^Docs\.Host sample\.\d{6}-\d{6}\.\d+\.log$"),
        "the monitor's log uses the same run naming with a name that contains a dot and a space");
    Check(File.Exists(monitorRing), "AddLogger creates the crash-tail ring");

    ExpectThrows<ArgumentNullException>(
        () => monitor.AddCollector(new CollectorOptions { DumpPath = null! }),
        "AddCollector throws ArgumentNullException when DumpPath is null");
    ExpectThrows<ArgumentException>(
        () => monitor.AddCollector(new CollectorOptions { DumpPath = "invalid\0path" }),
        "AddCollector throws ArgumentException for a dump path that Path.GetFullPath rejects");

    monitor.AddCollector(new CollectorOptions
    {
        DumpPath = "relDumps",
        FirstChance = DumpType.None,
        LastChance = DumpType.None,
        KeepCount = 2,
        DumpTimeoutMs = 1000,
    });
    var resolved = CollectorOptionsOf(monitor);
    Console.WriteLine($"relative DumpPath resolved to {resolved.DumpPath}");
    Check(resolved.DumpPath == Path.Combine(root, "relDumps"),
        "AddCollector resolves a relative DumpPath against the process directory");
    ExpectThrows<DirectoryNotFoundException>(
        () => monitor.AddCollector(new CollectorOptions { DumpPath = Path.Combine(root, "absent-dumps") }),
        "AddCollector throws DirectoryNotFoundException when the dump directory is missing");
    Check(CollectorOptionsOf(monitor).DumpPath == Path.Combine(root, "relDumps"),
        "a failed AddCollector leaves the previous collector options in place");

    monitor.AddCollector(new CollectorOptions
    {
        DumpPath = dumpDirectory,
        FirstChance = DumpType.Mini,
        LastChance = DumpType.None,
        KeepCount = 3,
        DumpTimeoutMs = 1000,
    });
    Check(CollectorOptionsOf(monitor).DumpPath == dumpDirectory,
        "AddCollector stores the absolute dump directory");

    try
    {
        throw new InvalidOperationException("docs first-chance probe");
    }
    catch (InvalidOperationException)
    {
    }

    var firstChanceDirectory = Path.Combine(dumpDirectory, "FirstChance");
    var firstDump = WaitForFile(firstChanceDirectory, "*.dmp", TimeSpan.FromSeconds(10));
    Console.WriteLine("firstChance=" + firstDump);
    Check(firstDump is not null, "a caught first-chance exception produces a dump");
    var dumpName = Path.GetFileName(firstDump!);
    Check(Regex.IsMatch(dumpName,
        @"^Docs\.Host sample\.\d{6}-\d{6}\.\d+\.\d{8}_\d{6}_\d{3}\.dmp$"),
        "the dump name is <name>.<stamp>.<pid>.<yyyyMMdd_HHmmss_fff>.dmp");
    var crashLog = Path.ChangeExtension(firstDump!, ".crash.log");
    var crashLogFound = WaitForFile(firstChanceDirectory, "*.crash.log", TimeSpan.FromSeconds(5));
    Check(crashLogFound is not null, "the subprocess writes a crash log beside the dump");
    var crashText = WaitForText(crashLog, "full history in ", TimeSpan.FromSeconds(5));
    Console.WriteLine($"crashLog=\"{crashText.Replace("\r\n", "|")}\"");
    Check(crashText.StartsWith("[Brutal.Monitor] the most recent ", StringComparison.Ordinal)
        && crashText.Contains("full history in " + Path.GetFileName(monitorLog), StringComparison.Ordinal),
        "the crash log is the ring snapshot for the monitor's log");
    Check(crashText.Contains("Monitor subprocess collector: OK.", StringComparison.Ordinal),
        "the crash log holds the lines queued before the dump");
    Console.WriteLine($"firstChance size={new FileInfo(firstDump!).Length} bytes");
    Check(new FileInfo(firstDump!).Length > 0, "the first-chance dump is not empty");

    var dumpCount = Directory.GetFiles(firstChanceDirectory, "*.dmp").Length;
    try
    {
        throw new InvalidOperationException("docs second-chance probe");
    }
    catch (InvalidOperationException)
    {
    }

    Thread.Sleep(750);
    Check(Directory.GetFiles(firstChanceDirectory, "*.dmp").Length == dumpCount,
        "a second exception inside the 10 s throttle produces no second dump");

    var lastChanceWait = typeof(HostMonitor).GetMethod("LastChanceWait", BindingFlags.NonPublic | BindingFlags.Static)!;
    var noOptionsWait = (int)lastChanceWait.Invoke(null, [null])!;
    var noFirstChanceWait = (int)lastChanceWait.Invoke(null,
        [(CollectorOptions?)new CollectorOptions { DumpTimeoutMs = 500 }])!;
    var firstChanceWait = (int)lastChanceWait.Invoke(null,
        [(CollectorOptions?)new CollectorOptions { FirstChance = DumpType.Mini, DumpTimeoutMs = 500 }])!;
    Console.WriteLine($"lastChanceWait: default={noOptionsWait} noFirstChance={noFirstChanceWait} firstChance={firstChanceWait}");
    Check(noOptionsWait == 61000, "LastChanceWait defaults to 60000 ms plus the 1000 ms command timeout");
    Check(noFirstChanceWait == 1500, "LastChanceWait adds only the command timeout when first chance is disabled");
    Check(firstChanceWait == 2000, "LastChanceWait adds a second dump budget when first chance is enabled");

    var liveStats = monitor.LogProvider.GetStats();
    Console.WriteLine($"monitorStats: written={liveStats.LinesWritten} ring={liveStats.RingSequence} "
        + $"slots={liveStats.RingSlotCount}/{liveStats.RingSlotSize} failed={liveStats.WriterFailed}");
    Check(liveStats.RingSequence >= 3, "the monitor's ring holds the log lines queued before the dump");
    Check(liveStats.RingSlotCount == 1024 && liveStats.RingSlotSize == 4096,
        "the monitor's ring uses the default slot layout");
    Check(!liveStats.WriterFailed, "the monitor's writer did not fail");

    monitor.Stop();
    Console.WriteLine($"stopped running={monitor.SubprocessRunning} exit={monitor.SubprocessExitCode} "
        + $"ringExists={File.Exists(monitorRing)}");
    Check(!monitor.SubprocessRunning, "Stop clears SubprocessRunning");
    Check(monitor.SubprocessExitCode == 0, "Stop records the subprocess's clean exit code");
    Check(File.Exists(monitorRing), "Stop leaves the crash-tail ring to the log provider");
    ExpectThrows<InvalidOperationException>(
        () => monitor.AddLogger(new LoggerOptions { LogDirectory = monitorLogs }),
        "AddLogger throws InvalidOperationException after Stop because the writer is already open");

    var monitorText = WaitForText(monitorLog, "exited successfully.", TimeSpan.FromSeconds(5));
    Console.WriteLine("monitorText=" + monitorText.Replace("\r\n", "|"));
    Check(monitorText.Contains("Monitor subprocess log tail: OK.", StringComparison.Ordinal),
        "AddLogger reports the subprocess LogTail acknowledgement");
    Check(monitorText.Contains("Monitor subprocess collector: OK.", StringComparison.Ordinal),
        "AddCollector reports the subprocess AddCollector acknowledgement");
    Check(monitorText.Contains("First chance dump requested for System.InvalidOperationException", StringComparison.Ordinal),
        "the first-chance request is logged at Error");
    Check(monitorText.Contains("Monitor subprocess stop: OK.", StringComparison.Ordinal),
        "Stop reports the subprocess Stop acknowledgement");
    Check(monitorText.Contains("exited successfully.", StringComparison.Ordinal),
        "Stop logs the subprocess's clean exit");

    Console.WriteLine("== AddLogger when this run's log file is held ==");
    // Same name, stamp and pid, so the second monitor resolves the stopped monitor's log path,
    // which its still-open writer holds with FileShare.Read
    var heldMonitor = new HostMonitor("Docs.Host sample");
    heldMonitor.AddLogger(new LoggerOptions { LogDirectory = monitorLogs });
    Console.WriteLine($"held: logFile={heldMonitor.LogProvider.LogFilePath ?? "<null>"} "
        + $"ring={heldMonitor.LogProvider.CrashTailPath ?? "<null>"}");
    Check(heldMonitor.LogProvider.LogFilePath is null,
        "AddLogger disables file logging when this run's log file is already held by a live writer");
    Check(heldMonitor.LogProvider.CrashTailPath is null, "a disabled AddLogger creates no crash-tail ring");
    var heldWarning = WaitForText(monitorLog, "could not open a log file", TimeSpan.FromSeconds(5));
    var heldLine = heldWarning.Split('\n')
        .LastOrDefault(line => line.Contains("could not open a log file", StringComparison.Ordinal)) ?? "";
    Console.WriteLine("heldWarning=\"" + heldLine.Trim() + "\"");
    Check(heldLine.Contains("File logging is disabled for this session.", StringComparison.Ordinal),
        "AddLogger logs the writer-held warning through the Monitor category");

    // The writer thread is running with no file: every line it drains must be counted as discarded
    heldMonitor.LogProvider.AddMessage("held discarded one");
    heldMonitor.LogProvider.AddMessage(LogLevel.Warning, "Docs.Held", "held discarded two");
    var heldStats = WaitForStats(heldMonitor.LogProvider, value => value.LinesDiscarded >= 2, TimeSpan.FromSeconds(5));
    Console.WriteLine($"heldStats: written={heldStats.LinesWritten} bytes={heldStats.BytesWritten} "
        + $"discarded={heldStats.LinesDiscarded} failed={heldStats.WriterFailed}");
    Check(heldStats.LinesWritten == 0 && heldStats.BytesWritten == 0 && heldStats.LinesDiscarded == 2,
        "a writer with no log file counts every drained line in LinesDiscarded");
    Check(!heldStats.WriterFailed, "a writer that never opened a file reports WriterFailed false");
    heldMonitor.Dispose();

    Console.WriteLine("== forced subprocess termination ==");
    var killLogs = Path.Combine(root, "kill-logs");
    Directory.CreateDirectory(killLogs);
    var killMonitor = new HostMonitor("Docs.Kill sample");
    killMonitor.AddLogger(new LoggerOptions { LogDirectory = killLogs, FlushIntervalMs = 0, MaxArchives = 1 });
    Check(killMonitor.LogProvider.LogFilePath is not null, "the kill test's monitor opens its own log");
    var killProcess = (Process)typeof(HostMonitor)
        .GetField("_monitorProcess", BindingFlags.NonPublic | BindingFlags.Instance)!
        .GetValue(killMonitor)!;
    if (OperatingSystem.IsWindows())
    {
        Check(NativeMethods.NtSuspendProcess(killProcess.Handle) == 0,
            "the test suspends the native subprocess so Stop's exit wait times out");
        killMonitor.Stop();
        var forcedText = WaitForText(monitorLog, "exit timeout. Force termination.", TimeSpan.FromSeconds(5));
        Console.WriteLine($"kill: running={killMonitor.SubprocessRunning} exit={killMonitor.SubprocessExitCode}");
        Check(forcedText.Contains("exit timeout. Force termination.", StringComparison.Ordinal),
            "Stop force-terminates a subprocess that does not answer the Stop command");
        var killedText = WaitForText(monitorLog, "exited with error ", TimeSpan.FromSeconds(5));
        Check(killedText.Contains("exited with error ", StringComparison.Ordinal),
            "the forced kill is recorded as an error exit, not a clean exit");
        Check(!killMonitor.SubprocessRunning && killMonitor.SubprocessExitCode != 0,
            "SubprocessExitCode after a forced kill is nonzero");
    }
    else
    {
        killMonitor.Stop();
        Check(killMonitor.SubprocessExitCode == 0,
            "off Windows the unsuspended subprocess stops cleanly, so the forced-kill path is skipped");
    }

    killMonitor.Dispose();

    monitor.Dispose();
    Check(!File.Exists(monitorRing), "Dispose retires the ring on a clean exit");
    Check(File.Exists(monitorLog), "Dispose keeps the monitor's log file");
    var monitorLength = new FileInfo(monitorLog).Length;
    monitor.LogProvider.AddMessage("after monitor dispose");
    Thread.Sleep(100);
    Check(new FileInfo(monitorLog).Length == monitorLength, "the monitor's provider rejects writes after Dispose");
    ExpectThrows<InvalidOperationException>(
        () => monitor.AddLogger(new LoggerOptions { LogDirectory = monitorLogs }),
        "AddLogger throws InvalidOperationException after Dispose because the writer was already open");
    monitor.Dispose();
    Check(true, "a second Monitor.Dispose does not throw");

    Console.WriteLine("== child processes: exit hooks, crash tail, last chance, response timeout ==");
    var childRoot = Path.Combine(root, "children");
    Directory.CreateDirectory(childRoot);

    var exitLogs = Path.Combine(childRoot, "exit-logs");
    Directory.CreateDirectory(exitLogs);
    var exitChild = StartChild("--docs-child-processexit", exitLogs);
    var exitFinished = exitChild.WaitForExit(20000);
    var exitCode = exitFinished ? exitChild.ExitCode : int.MinValue;
    var exitStdout = exitFinished ? exitChild.StandardOutput.ReadToEnd() : "";
    var exitStderr = exitFinished ? exitChild.StandardError.ReadToEnd() : "";
    exitChild.Dispose();
    Console.WriteLine($"childExit: finished={exitFinished} code={exitCode} stdout=\"{exitStdout.Trim()}\" "
        + $"stderr=\"{exitStderr.Trim()}\"");
    Check(exitFinished, "the child that never disposes exits within the bounded wait");
    Check(exitCode == 0, "the child that never disposes exits cleanly");
    var exitLog = WaitForFile(exitLogs, "*.log", TimeSpan.FromSeconds(5));
    Check(exitLog is not null, "the child that never disposes leaves its log file");
    var exitText = exitLog is null ? "" : File.ReadAllText(exitLog);
    Console.WriteLine("childExitLog=\"" + exitText.Replace("\r\n", "|") + "\"");
    Check(exitText.Contains("child exit line", StringComparison.Ordinal),
        "the ProcessExit hook disposes the writer, flushing the queued line");
    Check(exitLog is not null && !File.Exists(exitLog + ".ring"),
        "the ProcessExit hook retires the crash-tail ring on a clean exit");
    Check(Directory.GetFiles(exitLogs, "*.previous-crash.log").Length == 0,
        "a clean child exit leaves no recovered tail to recover");

    var crashLogs = Path.Combine(childRoot, "crash-logs");
    Directory.CreateDirectory(crashLogs);
    var crashChild = StartChild("--docs-child-crash", crashLogs);
    var crashFinished = crashChild.WaitForExit(20000);
    var crashCode = crashFinished ? crashChild.ExitCode : int.MinValue;
    var crashStderr = crashFinished ? crashChild.StandardError.ReadToEnd() : "";
    crashChild.Dispose();
    Console.WriteLine($"childCrash: finished={crashFinished} code={crashCode} stderr=\"{crashStderr.Trim()}\"");
    Check(crashFinished, "the crashing child exits within the bounded wait");
    Check(crashCode != 0, "the crashing child exits with a failure code");
    var crashRing = Directory.GetFiles(crashLogs, "*.ring").FirstOrDefault();
    Console.WriteLine("childCrashRing=" + (crashRing is null ? "<none>" : Path.GetFileName(crashRing)));
    Check(crashRing is not null, "the crashing child leaves its crash-tail ring behind");
    var childRecovered = Path.Combine(childRoot, "child-recovered.txt");
    Check(crashRing is not null && CrashTailSnapshot.TryWrite(crashRing, childRecovered) == 1,
        "the preserved ring still holds the child's one line");
    Check(File.Exists(childRecovered)
        && File.ReadAllText(childRecovered).Contains("child crash line", StringComparison.Ordinal),
        "the recovered tail carries the line the child logged before it died");

    var lastChanceRoot = Path.Combine(childRoot, "lastchance");
    var lastChanceLogs = Path.Combine(lastChanceRoot, "logs");
    var lastChanceDumps = Path.Combine(lastChanceRoot, "dumps");
    Directory.CreateDirectory(lastChanceLogs);
    Directory.CreateDirectory(lastChanceDumps);
    var lastChanceDirectory = Path.Combine(lastChanceDumps, "LastChance");
    var lastChanceDumpsSeen = new List<string>();

    // Three dying hosts in sequence: each writes one dump into the same LastChance folder,
    // so KeepCount=2 must delete the oldest when the third dump arrives
    for (var run = 1; run <= 3; run++)
    {
        var lastChanceChild = StartChild("--docs-child-lastchance", lastChanceRoot);
        var lastChanceFinished = lastChanceChild.WaitForExit(20000);
        var lastChanceCode = lastChanceFinished ? lastChanceChild.ExitCode : int.MinValue;
        var lastChancePid = lastChanceChild.Id;
        var lastChanceStderr = lastChanceFinished ? lastChanceChild.StandardError.ReadToEnd() : "";
        lastChanceChild.Dispose();
        Console.WriteLine($"childLastChance{run}: finished={lastChanceFinished} code={lastChanceCode} pid={lastChancePid} "
            + $"stderr=\"{lastChanceStderr.Trim()}\"");
        Check(lastChanceFinished, $"last-chance child {run} exits within the bounded wait");
        Check(lastChanceCode != 0, $"last-chance child {run} dies from its unhandled exception");
        var lastChanceDump = WaitForFile(lastChanceDirectory, "*." + lastChancePid + ".*.dmp", TimeSpan.FromSeconds(5));
        Console.WriteLine($"lastChanceDump{run}=" + (lastChanceDump ?? "<none>"));
        Check(lastChanceDump is not null, $"dying host {run}'s dump lands in the LastChance subfolder");
        var lastChancePattern = "^Docs\\.LastChance child\\.\\d{6}-\\d{6}\\." + lastChancePid
            + "\\.\\d{8}_\\d{6}_\\d{3}\\.dmp$";
        Check(lastChanceDump is not null && Regex.IsMatch(Path.GetFileName(lastChanceDump), lastChancePattern),
            $"last-chance dump {run} is named after the child's run name, stamp and host pid");
        lastChanceDumpsSeen.Add(lastChanceDump!);
        var expectedDumps = Math.Min(run, 2);
        var retainedDumps = WaitForDumpCount(lastChanceDirectory, expectedDumps, TimeSpan.FromSeconds(5));
        Console.WriteLine($"lastChanceRetained{run}: {retainedDumps.Length}/{expectedDumps} -> "
            + string.Join(",", retainedDumps.Select(Path.GetFileName)));
        Check(retainedDumps.Length == expectedDumps,
            $"KeepCount=2 leaves {expectedDumps} last-chance dump(s) after {run} dying host(s)");
    }

    Check(!File.Exists(lastChanceDumpsSeen[0]) && lastChanceDumpsSeen.Skip(1).All(File.Exists),
        "KeepCount=2 deletes the oldest dump and keeps the two newest");

    var readerType = Type.GetType("Brutal.Monitor.Common.ProcessResponseReader, Brutal.Monitor.Common", throwOnError: false);
    Check(readerType is not null, "the internal ProcessResponseReader is available for the timeout check");
    var silentChild = StartChild("--docs-child-silent", "4000");
    var readerConstructor = readerType!
        .GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
        .Single(constructor => constructor.GetParameters().Length == 1);
    var reader = readerConstructor.Invoke([silentChild]);
    var waitFor = readerType!.GetMethod("WaitFor", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!;
    var timeoutStart = Environment.TickCount64;
    var silentResponse = waitFor.Invoke(reader, ["FirstChance", 1000]);
    var timeoutElapsed = Environment.TickCount64 - timeoutStart;
    Console.WriteLine($"readerTimeout: response={(silentResponse as string) ?? "<null>"} elapsed={timeoutElapsed} ms");
    Check(silentResponse is null, "WaitFor returns null when the child never answers");
    Check(timeoutElapsed >= 900 && timeoutElapsed <= 3000,
        "WaitFor spends its one-second budget and then gives up instead of blocking");
    var zeroStart = Environment.TickCount64;
    var zeroResponse = waitFor.Invoke(reader, ["Stop", 0]);
    var zeroElapsed = Environment.TickCount64 - zeroStart;
    Console.WriteLine($"readerZero: response={(zeroResponse as string) ?? "<null>"} elapsed={zeroElapsed} ms");
    Check(zeroResponse is null && zeroElapsed < 500, "a zero timeout polls once and returns");
    ((IDisposable)reader!).Dispose();
    silentChild.Kill();
    Check(silentChild.WaitForExit(5000), "the silent child is stopped after the timeout check");
    silentChild.Dispose();

    Console.WriteLine("all monitor-host checks passed");
}
finally
{
    monitor?.Dispose();
    Environment.CurrentDirectory = originalDirectory;

    // A child's native subprocess can hold a file for a moment after the host has exited
    for (var attempt = 0; attempt < 10 && Directory.Exists(root); attempt++)
    {
        try
        {
            Directory.Delete(root, recursive: true);
        }
        catch (IOException)
        {
            Thread.Sleep(100);
        }
        catch (UnauthorizedAccessException)
        {
            Thread.Sleep(100);
        }
    }

    Check(!Directory.Exists(root), "the temp root is deleted");
}

// This same file runs as the child for every path that needs its own process lifetime.
static void RunChild(string[] childArgs)
{
    switch (childArgs[0])
    {
        case "--docs-child-processexit":
            {
                var logDirectory = childArgs[1];
                var provider = new MonitorLoggerProvider();
                provider.Configure(new LoggerOptions { LogDirectory = logDirectory, FlushIntervalMs = 0 }, "child-exit");
                provider.AddMessage("child exit line");
                // Nothing is disposed here: only the ProcessExit hook can get the queued line out
                return;
            }
        case "--docs-child-crash":
            {
                var logDirectory = childArgs[1];
                var provider = new MonitorLoggerProvider();
                provider.Configure(new LoggerOptions { LogDirectory = logDirectory, FlushIntervalMs = 0 }, "child-crash");
                provider.AddMessage("child crash line");
                throw new InvalidOperationException("docs child crash");
            }
        case "--docs-child-lastchance":
            {
                var childRoot = childArgs[1];
                var monitor = new HostMonitor("Docs.LastChance child");
                monitor.AddLogger(new LoggerOptions
                {
                    LogDirectory = Path.Combine(childRoot, "logs"),
                    FlushIntervalMs = 0,
                    MaxArchives = 1,
                });
                monitor.AddCollector(new CollectorOptions
                {
                    DumpPath = Path.Combine(childRoot, "dumps"),
                    FirstChance = DumpType.None,
                    LastChance = DumpType.Mini,
                    KeepCount = 2,
                    DumpTimeoutMs = 3000,
                });
                Thread.Sleep(500);
                throw new InvalidOperationException("docs last-chance probe");
            }
        case "--docs-child-silent":
            Thread.Sleep(int.Parse(childArgs[1], CultureInfo.InvariantCulture));
            return;
        default:
            throw new InvalidOperationException("unknown child mode: " + childArgs[0]);
    }
}

static Process StartChild(params string[] childArgs)
{
    var processPath = Environment.ProcessPath
        ?? throw new InvalidOperationException("Environment.ProcessPath is null; the sample cannot start a child.");
    var info = new ProcessStartInfo
    {
        CreateNoWindow = true,
        UseShellExecute = false,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
    };

    // dotnet run executes the app through the host; an apphost is the sample itself
    if (string.Equals(Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase))
    {
        var entryPath = Assembly.GetEntryAssembly()?.Location;
        if (string.IsNullOrEmpty(entryPath))
            throw new InvalidOperationException("The sample is not running from a managed assembly, so it cannot start a child.");
        info.FileName = processPath;
        info.ArgumentList.Add(entryPath);
    }
    else
    {
        info.FileName = processPath;
    }

    foreach (var childArg in childArgs)
        info.ArgumentList.Add(childArg);

    return Process.Start(info) ?? throw new InvalidOperationException("The child process did not start.");
}

static CollectorOptions CollectorOptionsOf(HostMonitor monitor)
{
    var field = typeof(HostMonitor).GetField("_collectorOptions", BindingFlags.NonPublic | BindingFlags.Instance)!;
    return ((CollectorOptions?)field.GetValue(monitor))!.Value;
}

static void PreserveCrashTail(MonitorLoggerProvider provider)
{
    typeof(MonitorLoggerProvider)
        .GetMethod("PreserveCrashTail", BindingFlags.NonPublic | BindingFlags.Instance)!
        .Invoke(provider, null);
}

static MonitorLoggingStats WaitForStats(
    MonitorLoggerProvider provider,
    Func<MonitorLoggingStats, bool> predicate,
    TimeSpan timeout)
{
    var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
    var stats = provider.GetStats();
    while (!predicate(stats) && Environment.TickCount64 < deadline)
    {
        Thread.Sleep(20);
        stats = provider.GetStats();
    }

    return stats;
}

static string[] WaitForDumpCount(string directory, int expected, TimeSpan timeout)
{
    var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
    var dumps = Array.Empty<string>();
    while (Environment.TickCount64 < deadline)
    {
        dumps = Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*.dmp").OrderBy(path => path, StringComparer.Ordinal).ToArray()
            : [];
        if (dumps.Length == expected)
            return dumps;

        Thread.Sleep(50);
    }

    return dumps;
}

static string? WaitForFile(string directory, string pattern, TimeSpan timeout)
{
    var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
    while (Environment.TickCount64 < deadline)
    {
        if (Directory.Exists(directory))
        {
            var match = Directory.GetFiles(directory, pattern).OrderBy(path => path).FirstOrDefault();
            if (match is not null)
                return match;
        }

        Thread.Sleep(50);
    }

    return null;
}

static string ReadShared(string path)
{
    using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    using var reader = new StreamReader(stream);
    return reader.ReadToEnd();
}

static string WaitForText(string path, string needle, TimeSpan timeout)
{
    var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
    var text = ReadShared(path);
    while (!text.Contains(needle, StringComparison.Ordinal) && Environment.TickCount64 < deadline)
    {
        Thread.Sleep(20);
        text = ReadShared(path);
    }

    return text;
}

static void ExpectThrows<T>(Action action, string message)
    where T : Exception
{
    try
    {
        action();
    }
    catch (T)
    {
        Check(true, message);
        return;
    }
    catch (Exception exception)
    {
        throw new InvalidOperationException($"FAILED: {message} (threw {exception.GetType().Name})");
    }

    throw new InvalidOperationException("FAILED: " + message + " (no exception)");
}

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException("FAILED: " + message);

    Console.WriteLine("PASS " + message);
}

// Used only to stall the native subprocess long enough for Stop's exit budget to expire
internal static class NativeMethods
{
    [DllImport("ntdll.dll")]
    internal static extern int NtSuspendProcess(IntPtr processHandle);
}

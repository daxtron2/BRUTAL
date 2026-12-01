# Brutal.Monitor.Host API

**Namespace:** `Brutal.Monitor`, `Brutal.Monitor.Logging`
**Library:** `Brutal.Monitor.Host`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Monitor.Host@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Monitor.Host@2026.10.3`: None found in the public managed surface. The package also ships the native `Brutal.Monitor.Subprocess` executable for `win-x64`, `linux-x64`, and `osx-arm64` under `runtimes/<rid>/native`. **Verified (package)** (package listing). Only `win-x64` was run. The checkout has no native binary.

The library has three public types, all hand-written, in two namespaces. The assembly also has three internal types, `BackgroundLogWriter`, `LogArchiver` and `MonitorLogger`, which are documented on the [concept page](../concepts/monitor-host.md) because they define the writer, the archiver and the `ILogger` behavior. **Verified** (`Brutal.Monitor.Host/Monitor.cs`, `Monitor`; `Brutal.Monitor.Host/Logging/MonitorLogger.cs`, `MonitorLoggerProvider`, `MonitorLoggingStats`, `MonitorLogger`; `Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `BackgroundLogWriter`, `LogArchiver`).

`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.Monitor.Host --version 2026.10.3 --assembly Brutal.Monitor.Host --library Brutal.Monitor.Host` printed `checkout types: 3`, `package types: 3`, `missing from checkout index: 0` and `missing from package: 0`. A reflection dump of the pinned assembly listed the same public constructors, properties, methods and fields as the source. **Verified** (the command above; reflection over `Brutal.Monitor.Host.dll` 2026.10.3). The sample pins the package, so every result quoted from its run verifies the package, not this checkout. **Verified** (`dotnet run samples/Docs/DocsMonitorHost.cs`, exit 0, a `PASS` line for every check and the final `all monitor-host checks passed`).

## Hand-written types

### Namespace `Brutal.Monitor`

#### `Monitor`

```csharp
public class Monitor : IDisposable
{
    public Monitor(string name, LogLevel minimumLevel = LogLevel.Trace);

    public MonitorLoggerProvider LogProvider { get; }
    public bool SubprocessRunning { get; }
    public int SubprocessExitCode { get; }

    public void AddLogger(LoggerOptions loggerOptions);
    public void AddCollector(CollectorOptions collectorOptions);
    public void Stop();
    public void Dispose();
}
```

- **Parameters:** the constructor takes `name`, the run name used in every file name and in the subprocess arguments, and `minimumLevel`, the `MonitorLoggerProvider.MinimumLevel` for this monitor. `AddLogger` takes [`LoggerOptions`](monitor-common.md#loggeroptions). `AddCollector` takes [`CollectorOptions`](monitor-common.md#collectoroptions). `Stop` and `Dispose` take no parameters.
- **Returns:** the constructor returns the monitor. `LogProvider` returns the provider the monitor owns. `SubprocessRunning` returns true while the subprocess exists and has not raised `Exited`. `SubprocessExitCode` returns `-1` until the subprocess exits, then its exit code; a subprocess killed through `TerminateProcess(-1)` also reports `-1`, so the running sentinel and a forced kill cannot be told apart by value (the sample distinguishes them from the `exit timeout. Force termination.` and `exited with error` log lines). `AddLogger`, `AddCollector`, `Stop` and `Dispose` return void.
- **Behavior:** the constructor rejects a null or empty name and a name that contains an invalid file-name character or one of `*`, `?`, `/`, `\`. It creates [`LogCategory`](logging.md#logcategory)`.Make("Monitor")`, creates the provider, and calls `Start()`. `Start` picks `win-x64`, `linux-x64` or `osx-arm64`, finds `Brutal.Monitor.Subprocess[.exe]` beside the application or under `runtimes/<rid>/native`, starts it hidden with redirected standard streams, and passes the host pid, `name` and [`MonitorFileNames`](../concepts/monitor-common.md#key-types)`.ProcessStamp` as arguments. The pinned package ships `win-x64`, `linux-x64`, and `osx-arm64` binaries. Only `win-x64` was exercised here. **Verified (package)** (package `runtimes/` listing and the Windows sample run). A missing executable logs an error and leaves the monitor without a subprocess. A `Win32Exception` from `Process.Start` is treated the same way. Other `Process.Start` exceptions are not caught. `AddLogger` calls `MonitorLoggerProvider.Configure`, logs a warning when `LogFilePath` is null, and sends `LogTail\t<CrashTailPath>` to a live subprocess, waiting up to 1000 ms. `AddCollector` resolves `DumpPath` with `Path.GetFullPath`, throws when the directory is missing, stores the struct, detaches both exception handlers, attaches `OnFirstChance` when `FirstChance` is not [`DumpType`](monitor-common.md#dumptype)`.None` and `OnLastChance` when `LastChance` is not [`DumpType`](monitor-common.md#dumptype)`.None`, and sends the tab-separated `AddCollector` command with a 1000 ms wait. `Stop` sets the stopping flag, detaches the handlers, unsubscribes `Exited`, sends `Stop`, waits up to 1000 ms for the answer, waits up to 2000 ms for exit, and otherwise kills the process tree and waits another 1000 ms. It disposes the response reader and the `Process`. A suspended subprocess exhausts both waits and is killed, and the monitor then records a nonzero `SubprocessExitCode`. **Verified** (the sample's forced-termination section printed `PASS Stop force-terminates a subprocess that does not answer the Stop command`, `PASS the forced kill is recorded as an error exit, not a clean exit` and `PASS SubprocessExitCode after a forced kill is nonzero`). `Dispose` calls `Stop` and then `LogProvider.Dispose()`.
- **Threading or ordering:** call the constructor once per monitor. `AddLogger` and `AddCollector` each write one command and wait for its answer, so they are serial with a first-chance or last-chance command that is in flight. Call `Stop` and `Dispose` from one thread at a time. A second sequential call is a no-op, and the process field is not locked against two concurrent calls. The first-chance handler runs on the throwing thread and never waits for a dump response. The last-chance handler runs on the dying thread and blocks for its dump budget. `SubprocessRunning` and `SubprocessExitCode` are volatile reads, so a value can be one call stale.
- **Exceptions:** the constructor throws `ArgumentNullException` for a null name and `ArgumentException` for an empty or unusable name. It also throws [`LogNotInitializedException`](logging.md#lognotinitializedexception) from `Start`'s [`LogCategory`](logging.md#logcategory) calls when [`Brutal.Logging`](logging.md) is enabled with no factory; the sample proves that path by setting `LogSystem.IsEnabled` before any `Initialize` and prints `PASS a Monitor constructed with logging enabled but no factory throws LogNotInitializedException from Start`. Leaving [`LogSystem`](logging.md#logsystem)`.IsEnabled` false until `LogSystem.Initialize`, as the sample does outside its probe, avoids it. `AddLogger` throws `ArgumentNullException` when `LoggerOptions.LogDirectory` is null, `DirectoryNotFoundException` when it does not exist, and `InvalidOperationException` when the provider's writer is already open, including after `Stop` or `Dispose`. A `Path.GetFullPath` failure for an invalid path propagates as `ArgumentException` for a NUL character, `NotSupportedException` or `PathTooLongException`. It does not throw when the file itself cannot be opened. `LogFilePath` stays null and file logging is disabled. `AddCollector` throws `ArgumentNullException` when `DumpPath` is null and `DirectoryNotFoundException` when the resolved directory does not exist. `Path.GetFullPath` runs before that check, so its `ArgumentException`, `NotSupportedException` and `PathTooLongException` propagate. `Stop` and `Dispose` catch the process-shutdown failures. **Verified** (`Monitor.cs`, `Monitor`, `Start`, `AddLogger`, `AddCollector`, `Stop`; the sample printed `PASS AddLogger throws ArgumentNullException when LogDirectory is null`, `PASS AddLogger throws ArgumentException for a directory that Path.GetFullPath rejects`, `PASS AddCollector throws ArgumentNullException when DumpPath is null`, `PASS AddCollector throws ArgumentException for a dump path that Path.GetFullPath rejects`, `PASS AddLogger throws InvalidOperationException after Stop because the writer is already open` and `PASS AddLogger throws InvalidOperationException after Dispose because the writer was already open`).
- **Verified** (`Brutal.Monitor.Host/Monitor.cs`, `Monitor`, `Start`, `AddLogger`, `AddCollector`, `Stop`, `Dispose`; `samples/Docs/DocsMonitorHost.cs` printed `PASS a null name is rejected with ArgumentNullException`, `PASS the name "bad*name" is rejected`, `PASS AddLogger throws DirectoryNotFoundException when the log directory is missing`, `PASS AddCollector throws DirectoryNotFoundException when the dump directory is missing`, `PASS Stop clears SubprocessRunning`, `PASS Stop records the subprocess's clean exit code`, `PASS Dispose retires the ring on a clean exit` and `PASS a second Monitor.Dispose does not throw`).

### Namespace `Brutal.Monitor.Logging`

#### `MonitorLoggerProvider`

```csharp
public class MonitorLoggerProvider : ILoggerProvider
{
    public MonitorLoggerProvider();
    public MonitorLoggerProvider(LogLevel minimumLevel);

    public LogLevel MinimumLevel { get; set; }
    public bool IsEnabled(LogLevel level);
    public Func<LogLevel, string, string, string>? LogFormatter { get; set; }
    public string? CrashTailPath { get; }
    public string? LogFilePath { get; }
    public MonitorLoggingStats GetStats();
    public void Configure(LoggerOptions options, string name);
    public ILogger CreateLogger(string categoryName);
    public void AddMessage(string message);
    public void AddMessage(LogLevel level, string? category, string message);
    public void Dispose();
}
```

- **Parameters:** `minimumLevel` sets `MinimumLevel`. `level` is the level to test or to attach to a message. `LogFormatter` takes a formatter `(LogLevel level, string category, string message) -> string`. `Configure` takes [`LoggerOptions`](monitor-common.md#loggeroptions) and the run name. `CreateLogger` takes a category name. `AddMessage(string)` takes a raw line. `AddMessage(LogLevel, string?, string)` takes a level, an optional category and a message.
- **Returns:** `MinimumLevel` returns the current level. `IsEnabled` returns true when `level` is not `LogLevel.None` and its numeric value is at least `MinimumLevel`. `LogFormatter`, `CrashTailPath` and `LogFilePath` return the current value or null. `GetStats` returns a new `MonitorLoggingStats` copy. `CreateLogger` returns an `ILogger`. `Configure`, `AddMessage` and `Dispose` return void.
- **Behavior:** the parameterless constructor leaves `MinimumLevel` at `Trace`. `Configure` opens `<name>.<stamp>.<pid>.log` in `options.LogDirectory`, floors `options.FlushIntervalMs` at 100 ms, starts the `Brutal.Monitor.LogWriter` background thread, and creates the [`CrashTailRing`](../concepts/monitor-common.md#key-types) at `<log file>.ring`. A null or missing directory throws before anything opens. An existing file held by a live writer, or an IO or access failure on the create, is swallowed: `LogFilePath` stays null, the writer thread still starts, and every line is counted in `LinesDiscarded`. A ring failure is swallowed separately: `CrashTailPath` stays null and the log continues. `AddMessage(string)` is a raw line at `LogLevel.None` with no category. It bypasses `MinimumLevel`, goes to the ring, and is queued unformatted. `AddMessage(level, category, message)` drops the line when `category` is not null and `IsEnabled(level)` is false. A null category is raw and bypasses the filter. Every queued line is written to the ring first, then handed to the writer, which runs `LogFormatter` later on the writer thread. A formatter that throws or returns null leaves the plain message. `CreateLogger` returns an internal `MonitorLogger`: `Log` returns before formatting when the level is disabled, appends `Environment.NewLine` and the exception text when an exception is present, and swallows a throwing formatter. `BeginScope` returns null. `Dispose` is idempotent and retires the ring.
- **Threading or ordering:** `AddMessage` and `CreateLogger` are safe from any thread. `Configure` is a one-shot startup call. A second call throws `InvalidOperationException` because the writer is already open. `LogFormatter` is read on the writer thread, so setting it before logging starts avoids changing the format mid-run. `GetStats`, `MinimumLevel`, `CrashTailPath` and `LogFilePath` can be read while logging runs. `Dispose` unsubscribes the process hooks, completes the queue, and joins the writer for up to 2 seconds.
- **Exceptions:** `Configure` throws `ArgumentNullException` when `LogDirectory` is null, `DirectoryNotFoundException` when it does not exist, and `InvalidOperationException` when the writer is already open. A `Path.GetFullPath` failure for an invalid path propagates as `ArgumentException` for a NUL character, `NotSupportedException` or `PathTooLongException`. `AddMessage`, `CreateLogger`, `GetStats` and `Dispose` throw nothing. `AddMessage` catches `ObjectDisposedException`, and a write after `Dispose` is a no-op. **Verified** (`MonitorLogger.cs`, `Configure`; `BackgroundLogWriter.Open`; the sample printed `PASS Configure throws ArgumentNullException when LogDirectory is null`, `PASS Configure throws ArgumentException for a directory that Path.GetFullPath rejects`, `PASS Configure throws DirectoryNotFoundException when the log directory is missing` and `PASS Configure throws InvalidOperationException when the writer is already open`).
- **Verified** (`Brutal.Monitor.Host/Logging/MonitorLogger.cs`, `MonitorLoggerProvider`; `Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `Open`; `samples/Docs/DocsMonitorHost.cs` printed `PASS MinimumLevel defaults to Trace`, `PASS the queue capacity is 8192 before Configure`, `PASS the log file is <name>.<yyMMdd-HHmmss>.<pid>.log`, `PASS the formatter decorates a category line`, `PASS a line below MinimumLevel is dropped before formatting`, `PASS the ring is written before the formatter decorates a line`, `PASS Configure throws DirectoryNotFoundException when the log directory is missing`, `PASS Configure throws InvalidOperationException when the writer is already open`, `PASS the monitor's provider rejects writes after Dispose`, `PASS the writer's drain tick is 100 ms`, `PASS FlushIntervalMs=0 does not flush immediately: the next line waits for the 100 ms drain tick`, `PASS the bounded queue counts overflow evictions in LinesDropped`, `PASS a writer with no log file counts every drained line in LinesDiscarded` and `PASS a writer that never opened a file reports WriterFailed false`).

#### `MonitorLoggingStats`

```csharp
public struct MonitorLoggingStats
{
    public int QueueDepth;
    public int QueueCapacity;
    public long LinesWritten;
    public long BytesWritten;
    public long LinesDropped;

    public long LinesDiscarded;
    public bool WriterFailed;

    public long RingSequence;
    public int RingSlotCount;
    public int RingSlotSize;

    public MonitorLoggingStats() { }
}
```

- **Parameters:** none. Every field is public and mutable.
- **Returns:** none. `MonitorLoggerProvider.GetStats` returns this struct by value.
- **Behavior:** a snapshot of the pipeline. `QueueDepth` is the number of lines waiting for the writer, and `QueueCapacity` is the fixed 8192-entry capacity, which is reported even before `Configure`. `LinesWritten` and `BytesWritten` count the UTF-8 lines and bytes the writer has written. `LinesDropped` counts queue-overflow evictions. `LinesDiscarded` counts lines drained with no file to take them. A provider whose log file could not be opened still starts its writer thread, and every line it drains lands in `LinesDiscarded` while `WriterFailed` stays false. **Verified** (`BackgroundLogWriter.Open`, `WriteLine`; `samples/Docs/DocsMonitorHost.cs` printed `heldStats: written=0 bytes=0 discarded=2 failed=False`, `PASS a writer with no log file counts every drained line in LinesDiscarded` and `PASS a writer that never opened a file reports WriterFailed false`). `WriterFailed` is true after the writer gave up the file on a write or flush failure. `RingSequence` is the ring's total write count, `RingSlotCount` is 1024 by default, and `RingSlotSize` is 4096 by default. All three are zero until a ring exists. `new MonitorLoggingStats()` is all zero, as is `default(MonitorLoggingStats)`.
- **Threading or ordering:** `GetStats` reads the counters without a lock. The writer thread is the only writer of `LinesWritten` and `BytesWritten`. `QueueDepth` and the drop count are read from the channel and the interlocked total. The values are consistent enough for per-frame polling, not for an exact accounting.
- **Exceptions:** none.
- **Verified** (`Brutal.Monitor.Host/Logging/MonitorLogger.cs`, `MonitorLoggingStats`, `MonitorLoggerProvider.GetStats`; `samples/Docs/DocsMonitorHost.cs` printed `stats: q=0/8192 written=3 bytes=124 dropped=0 discarded=0 failed=False ring=3/1024/4096`, `PASS a new MonitorLoggingStats is all zero` and `PASS the ring counters are zero before Configure`).

## Generated bindings

Generator: none.

Native source: `Brutal.Monitor.Subprocess`, the native executable shipped by the package under `runtimes/<rid>/native`. Its source is not in the checkout.

None. All three source files are hand-written. The managed assembly contains no `LibraryImport`, no `DllImport` and no generated file or folder. **Verified** (a search of `Brutal.Monitor.Host/` found no `LibraryImport`, `DllImport`, `Generated` or `.gen.cs`). The native dependency is a separate executable, `Brutal.Monitor.Subprocess`, shipped by the package under `runtimes/linux-x64/native`, `runtimes/osx-arm64/native` and `runtimes/win-x64/native`. **Verified** (the pinned package listing). The package's `buildTransitive/Ahwoo.BRUTAL.Monitor.Host.targets` chmods the executable after build and publish on non-Windows hosts. **Verified** (`buildTransitive/Ahwoo.BRUTAL.Monitor.Host.targets`, `MakeMonitorBuildExecutable`, `MakeMonitorPublishExecutable`). The sample starts the win-x64 executable and its `FirstChance` dump proves the native path. **Verified** (`samples/Docs/DocsMonitorHost.cs`, printed `PASS the Monitor starts the packaged subprocess beside the sample` and `PASS a caught first-chance exception produces a dump`).

## Skipped public types

| Type | Reason |
| --- | --- |
| None | All three public types are documented above. |

## Full type index

[`monitor-host.index.md`](monitor-host.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Monitor.Host --output docs/api/monitor-host.index.md --enums-output docs/api/monitor-host.enums.md --command "python docs/tools/gen_type_index.py Brutal.Monitor.Host --output docs/api/monitor-host.index.md --enums-output docs/api/monitor-host.enums.md"`.

The library declares no public enum, so there is no enum appendix.

## Inferences

None.

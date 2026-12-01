# Monitor shared types

**Subsystem:** `monitor-common`
**Libraries:** `Brutal.Monitor.Common` (`Brutal.Monitor.Common`)
**Sample:** [`samples/Docs/DocsMonitorCommon.cs`](../../samples/Docs/DocsMonitorCommon.cs) pinned to `Ahwoo.Brutal.Monitor.Common@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.Monitor.Common@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Monitor.Common@2026.10.3`: None found.

The checkout has no project files, so this page documents the five source files in `Brutal.Monitor.Common/`. **Verified** (the repository root contains no `.sln`, `.csproj` or `Directory.*` file). `samples/Docs/DocsMonitorCommon.cs` pins `Ahwoo.Brutal.Monitor.Common@2026.10.3`, so results quoted from running it verify the package, not this checkout. **Verified** (`dotnet run samples/Docs/DocsMonitorCommon.cs`, exit 0, 80 `PASS` lines, `all monitor-common checks passed`).

## Purpose

`Brutal.Monitor.Common` holds the types that the monitor host and its dump subprocess must agree on. Four are public: `DumpType`, `CollectorOptions`, `LoggerOptions` and `CrashTailSnapshot`. Four more are internal and define the crash-tail file format and the identity of a run's files: `CrashTailRing`, `MonitorFileNames`, `ProcessResponseReader` and `ProcessExtension`. **Verified** (`Brutal.Monitor.Common/Shared.cs`, `CrashTail.cs`, `MonitorFileNames.cs`, `ProcessResponseReader.cs`, `ProcessExtension.cs`, and `python docs/tools/gen_type_index.py Brutal.Monitor.Common` lists exactly four public types).

The library starts no process, creates no directory, writes no dump and registers no handler. It holds no native imports and references no other BRUTAL library, only `System.*` namespaces. **Verified** (the five source files contain no `LibraryImport`, no `DllImport` and no `using` directive outside `System.*`, `Brutal.Monitor.Common` being the assembly's own namespace).

The crash tail solves one problem. A log line written to a file is lost when the process dies before the buffer reaches the page cache. `CrashTailRing` instead writes each line straight into a memory-mapped file through a seqlock, so the most recent lines survive an access violation or a kill. The next start turns the ring into a plain text file with `CrashTailSnapshot.TryWrite`. **Verified** (`CrashTail.cs`, `CrashTailRing.Write`, `CrashTailSnapshot.TryWrite`, and the sample recovers `line 3` to `line 6` from a hand-built four-slot ring).

The snapshot treats the ring as untrusted input, because its writer may have died mid-write. A missing file, a foreign magic, another format version, an impossible slot length or a cleanly retired ring all report `NoTail`. No exception escapes `TryWrite`. **Verified** (`CrashTail.cs`, `CrashTailSnapshot.TryWrite`, `samples/Docs/DocsMonitorCommon.cs` printed `missing ring: TryWrite=-1`, `foreign magic: TryWrite=-1 wrong version: TryWrite=-1` and `unwritable output: TryWrite=-2`).

File naming solves a second problem. Several instances of one game, or a reused pid, must not collide, and a dump must be matchable to the log of the same run. Every file of a run carries `<name>.<start time>.<pid>`. **Verified** (`MonitorFileNames.cs`, `MonitorFileNames.Stem`, `Stem` returns `gruntz.251027-143000.4242` in `samples/Docs/DocsMonitorCommon.cs`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `CrashTailSnapshot` | `Brutal.Monitor.Common` | Public reader that converts a ring file into a text file and reports how many lines it recovered. | **Verified** (`CrashTail.cs`, `CrashTailSnapshot`) |
| `CrashTailRing` | `Brutal.Monitor.Common` | Internal memory-mapped ring of the most recent log lines. | **Verified** (`CrashTail.cs`, `CrashTailRing`) |
| `DumpType` | `Brutal.Monitor.Common` | Enum that picks the dump kind for first-chance and last-chance collection. | **Verified** (`Shared.cs`, `DumpType`) |
| `CollectorOptions` | `Brutal.Monitor.Common` | Struct of dump directory, two dump kinds, retention count and write timeout. | **Verified** (`Shared.cs`, `CollectorOptions`) |
| `LoggerOptions` | `Brutal.Monitor.Common` | Struct of log directory, flush interval and archive retention. | **Verified** (`Shared.cs`, `LoggerOptions`) |
| `MonitorFileNames` | `Brutal.Monitor.Common` | Internal run-stamp and file-name parsing rules. | **Verified** (`MonitorFileNames.cs`, `MonitorFileNames`) |
| `ProcessResponseReader` | `Brutal.Monitor.Common` | Internal background reader that serves tagged response lines by command name. | **Verified** (`ProcessResponseReader.cs`, `ProcessResponseReader`) |
| `ProcessExtension` | `Brutal.Monitor.Common` | Internal `WriteLineSync` extension that never throws on a dead child. | **Verified** (`ProcessExtension.cs`, `ProcessExtension.WriteLineSync`) |

## Lifecycle

1. Fill the options with `new CollectorOptions { … }` and `new LoggerOptions { … }`. The structs do not validate or create the directories they name. **Verified** (`Shared.cs`, both structs, and `samples/Docs/DocsMonitorCommon.cs` prints `DumpPath=""` and `LogDirectory=""` before they are set).
2. Create the log directory. The host's writer throws `DirectoryNotFoundException` when `LoggerOptions.LogDirectory` does not exist. **Verified** (`Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `BackgroundLogWriter.Open`).
3. Name the run with `MonitorFileNames.Stem(name, MonitorFileNames.ProcessStamp, Environment.ProcessId)`. `ProcessStamp` is this process's start time, formatted as `yyMMdd-HHmmss`, and falls back to `DateTime.Now` when the OS refuses the start time. **Verified** (`MonitorFileNames.cs`, `MonitorFileNames.ProcessStamp`, `MonitorFileNames.CurrentProcessStart`, and the sample prints a valid `ProcessStamp` for its own process).
4. The host creates the ring at `<log file>.ring`, so the run's ring is `<name>.<stamp>.<pid>.log.ring`. It then writes every log line into the ring. **Verified** (`Brutal.Monitor.Host/Logging/MonitorLogger.cs`, `MonitorLogger.Configure`, `new CrashTailRing(logFilePath + ".ring")`).
5. A crash preserves the ring. `MonitorLogger` subscribes `AppDomain.CurrentDomain.UnhandledException` and calls `CrashTailRing.Preserve` before the unwind reaches `Dispose`. **Verified** (`MonitorLogger.cs`, `MonitorLogger.OnUnhandledException`, `MonitorLogger.PreserveCrashTail`).
6. A clean exit retires the ring. `Dispose` zeroes the magic, flushes, and deletes the file unless `Preserve` was called. **Verified** (`CrashTail.cs`, `CrashTailRing.Dispose`, and the sample asserts the file is gone after `Dispose` and still present after `Preserve`).
7. The next start sweeps `<name>.*.ring`. A ring whose stem is a run file is passed to `CrashTailSnapshot.TryWrite` with the output `<stem>.previous-crash.log`. A recovered count above zero is logged. A `SnapshotFailed` result keeps the ring for a retry. Any other result deletes the ring. **Verified** (`Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `BackgroundLogWriter.SweepDeadRuns`).
8. A subprocess conversation uses the process helpers. The host writes a command with `Process.WriteLineSync` and reads the answer with `ProcessResponseReader.WaitFor`. **Verified** (`Brutal.Monitor.Host/Monitor.cs`, `Monitor.Start` creates `new ProcessResponseReader(_monitorProcess)`, `CollectFirstChanceDump` calls `process.WriteLineSync("FirstChance")`).

## Crash-tail file format

The ring file is a fixed layout. The first 64 bytes hold a `long` magic of `0x4C49415452424D42`, an `int` version of 1, an `int` slot count and an `int` slot size. Each slot starts with a 12-byte header holding a `long` sequence and an `int` payload length, followed by the UTF-8 payload. **Verified** (`CrashTail.cs`, `CrashTailRing.Magic`, `Version`, `HeaderSize`, `SlotHeaderSize`, and the sample prints `Magic=0x4C49415452424D42 Version=1 HeaderSize=64 SlotHeaderSize=12`).

The default ring is 1024 slots of 4096 bytes, which makes the file 4,194,368 bytes. **Verified** (`CrashTailRing.DefaultSlotCount`, `DefaultSlotSize`, and the sample prints `DefaultSlotCount=1024 DefaultSlotSize=4096`).

A write increments `Sequence`, picks slot `(Sequence - 1) % SlotCount`, stores sequence zero, encodes the message, stores the length, then publishes the new sequence with a release store. The slot therefore stays invalid while it is being rewritten. The write allocates nothing. **Verified** (`CrashTailRing.Write`, and the sample reads `Sequence=4` after four writes into a three-slot ring).

A message longer than the payload is clipped and marked. The encoder leaves 12 bytes for the marker ` [truncated]`, so a 64-byte slot holds 52 payload bytes. **Verified** (`CrashTailRing.Write`, `CrashTailRing.TruncatedMarker`, and the sample asserts a 200-character line becomes exactly 52 bytes and ends with ` [truncated]`).

The snapshot walks every slot. It skips a slot whose sequence is not positive, skips a length outside the payload, copies the payload, rechecks the sequence, and drops the record if the slot moved. It then sorts the records by sequence and writes the header `[Brutal.Monitor] the most recent <count> log lines - full history in <log name>`, where the log name is the ring file name with one extension removed. A ring named `<stem>.log.ring` therefore names `<stem>.log`. **Verified** (`CrashTailSnapshot.TryWrite`, and the sample prints `header="[Brutal.Monitor] the most recent 4 log lines - full history in synthetic.log"`).

The ring is opened with `FileShare.ReadWrite` and the snapshot reads it with `MemoryMappedFileAccess.Read`, so a snapshot can run while the writer still holds the file. **Verified** (`CrashTailRing` constructor, `CrashTailSnapshot.TryWrite`, and the sample snapshots a live ring and reads back `beta`, the truncated line and `delta`).

## Process helpers

The host talks to its dump subprocess over redirected standard input and standard output. A command is one line on stdin, written with `ProcessExtension.WriteLineSync`. That method takes a lock on `StandardInput`, writes the line, and swallows `IOException`, `ObjectDisposedException` and `InvalidOperationException`, so a command sent to a child that already died costs nothing at the call site. The host's commands carry tab-separated arguments, so a path with spaces stays one command. **Verified** (`ProcessExtension.cs`, `WriteLineSync`, `Brutal.Monitor.Host/Monitor.cs`, `CollectFirstChanceDump`, `Monitor.AddCollector`, and the sample prints `WriteLineSync on an unstarted process threw=False`).

`ProcessResponseReader` owns the only reader of the child's stdout. Its constructor starts a background thread named `Brutal.Monitor.ResponseReader`, which blocks in `ReadLine`. Each non-empty line is split at its first space into a command tag and the rest, and the pair is stored in a `ConcurrentDictionary` keyed by tag. A line without a space is a tag with an empty response, and an empty line is ignored. **Verified** (`ProcessResponseReader.cs`, the constructor, `ReadLoop`, `TrySplitResponse`, and the sample prints `split: tagged=True command="FirstChance" response="OK C:\dumps\a.dmp"`).

`WaitFor(command, timeOut)` polls the dictionary every 5 ms until the deadline, then removes and returns the matching response. It returns null when the deadline passes or when stdout closed, which is why a dead subprocess costs no wait. **Verified** (`ProcessResponseReader.WaitFor`, `PollMs`, `_finished`, and the sample prints `WaitFor on a dead child: null`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Used by `Brutal.Monitor.Host` logging | `MonitorLogger.Configure` owns the ring, `MonitorLogger.CrashTailPath` exposes its path, `BackgroundLogWriter.SweepDeadRuns` recovers and deletes rings, and `LogArchiver.Rotate` parses archive names. See [monitor-host](monitor-host.md). | **Verified** (`Brutal.Monitor.Host/Logging/MonitorLogger.cs`, `MonitorLogger.Configure`, `Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `SweepDeadRuns`, `LogArchiver.Rotate`) |
| Used by `Brutal.Monitor.Host` collection | The host forwards `CollectorOptions` to its subprocess as one tab-separated `AddCollector` line and waits for the answer with `ProcessResponseReader.WaitFor`. The subprocess is not in this checkout, so what it does with the fields is not documented here. | **Verified** (`Brutal.Monitor.Host/Monitor.cs`, `Monitor.Start`, `collectorOptions.DumpPath`, `FirstChance`, `LastChance`, `KeepCount`, `DumpTimeoutMs`) |
| Used by `Brutal.Monitor.Host` naming | The writer builds `<name>.<stamp>.<pid>.log` from `MonitorFileNames.Stem` and `ProcessStamp`, the archiver matches `<name>.<yyMMdd>.<index>.log` with `MonitorFileNames.TryParseArchive`, and `Monitor.Start` passes the host's pid, name and `ProcessStamp` to the subprocess as arguments. | **Verified** (`BackgroundLogWriter.Open`, `LogArchiver.Rotate`, `Brutal.Monitor.Host/Monitor.cs`, `Monitor.Start`, `MonitorFileNames.TryParseArchive`) |
| Consumed by logging | The host's `BackgroundLogWriter` floors `LoggerOptions.FlushIntervalMs` at its own 100 ms drain wait, passes `MaxArchives` to the sweep, and keeps every recovered tail when `MaxArchives` is zero or negative. This library itself references no logging type. See [logging](logging.md). | **Verified** (`BackgroundLogWriter.cs`, `DrainWaitMs`, `Open`, `SweepDeadRuns`, `PruneRecoveredTails`) |

## Related pages

- [logging](logging.md) and [logging API](../api/logging.md)
- [monitor-common API](../api/monitor-common.md)

## Constraints and gotchas

- `default(CollectorOptions)` and `default(LoggerOptions)` skip the field initializers, so they report `KeepCount` 0, `DumpTimeoutMs` 0, `FlushIntervalMs` 0, `MaxArchives` 0, and a null `DumpPath` or `LogDirectory`. Only `new CollectorOptions()` and `new LoggerOptions()` apply the documented defaults. **Verified** (`Shared.cs`, both explicit parameterless constructors, and the sample asserts `default(CollectorOptions) leaves DumpPath null` and `default(LoggerOptions) leaves LogDirectory null`).
- `CollectorOptions.DumpPath` and `LoggerOptions.LogDirectory` are not created or checked by this library. The host checks both: `Monitor.AddCollector` and `BackgroundLogWriter.Open` throw `DirectoryNotFoundException` when the directory is missing. **Verified** (`Shared.cs` has no method, `Brutal.Monitor.Host/Monitor.cs`, `Monitor.AddCollector`, `BackgroundLogWriter.Open`).
- The `FirstChance` subfolder under `DumpPath` is created by the packaged subprocess and holds first-chance dumps. **Verified (package)** (`samples/Docs/DocsMonitorHost.cs` printed a dump path under `dumps/FirstChance`). The `LastChance` subfolder and the meaning of `KeepCount` are stated only in field comments. No code in this checkout reads them apart from forwarding the values to the subprocess. **Unverified** (`Shared.cs`, the comments on `DumpPath` and `KeepCount`).
- `CrashTailSnapshot.TryWrite` returns the recovered line count, `0` for a ring with no records, `NoTail` (`-1`) when there is nothing to recover, or `SnapshotFailed` (`-2`) when the read or the write failed. `0` and `NoTail` write no output file because the file is created only after at least one record passes validation. **Verified** (`CrashTail.cs`, `CrashTailSnapshot.TryWrite`, and the sample prints `empty ring: TryWrite=0 wroteFile=False` and `missing ring: TryWrite=-1 wroteFile=False`).
- A retired ring is detected by a zero magic. A clean `Dispose` writes that zero before it tries to delete the file, so a failed delete still reads as a clean exit. **Verified** (`CrashTailRing.Dispose`, and the sample prints `retired ring: TryWrite=-1`).
- `Preserve` cannot be undone. There is no method that clears it, so a ring preserved by a crash handler stays on disk until the next sweep deletes it. **Verified** (`CrashTailRing.Preserve` is the only writer of the field, and `BackgroundLogWriter.SweepDeadRuns` is the only remover).
- A truncated line is marked, not dropped, and the marker counts toward the slot size. Plan slot size around the longest stack trace that must survive. **Verified** (`CrashTailRing.Write`, `TruncatedMarker`, and the sample asserts the 52-byte result for a 64-byte slot).
- The ring overwrites its oldest slots and never rotates. `Sequence` keeps counting past `SlotCount`, so the count is not a record count. **Verified** (`CrashTailRing.Sequence`, `Write`, and the sample reads `Sequence=4` with `SlotCount=3`).
- `ProcessResponseReader.WaitFor` removes the response it returns, so one response serves one wait. A second wait for the same tag returns null unless the child sends that tag again. **Verified** (`ProcessResponseReader.WaitFor`, `_responses.TryRemove`).
- Response tags are compared with `StringComparer.Ordinal`, so `FirstChance` and `firstchance` are different commands. **Verified** (`ProcessResponseReader`, the `_responses` field initializer).
- `ProcessResponseReader.Dispose` only sets a stop flag. It does not join the background thread, and the thread dies with the process because it is a background thread. **Verified** (`ProcessResponseReader.Dispose`, the constructor's `IsBackground = true`).
- `Process.WriteLineSync` swallows `IOException`, `ObjectDisposedException` and `InvalidOperationException`, so a dead child costs nothing at the call site. **Verified** (`ProcessExtension.cs`, `WriteLineSync`, and the sample prints `WriteLineSync on an unstarted process threw=False`).
- `MonitorFileNames.OwnedSuffix` compares the name with `StringComparison.Ordinal`, so `gruntz` does not own `GRUNTZ.*` files. It returns the dot-separated parts after `<name>.`, which is why a run check also requires exactly two parts. **Verified** (`MonitorFileNames.OwnedSuffix`, and the sample prints `OwnedSuffix(GRUNTZ)=null` and three parts for `Gruntz.client.…`).
- A run stamp contains a dash, which no archive part may contain, so `TryParseArchive` rejects a run file. **Verified** (`MonitorFileNames.StampFormat`, `MonitorFileNames.TryParseArchive`, and the sample prints `runAsArchive=False`).
- `CrashTailRing` rejects a slot count below 1 and a slot size below 25, the 12-byte slot header plus the 12-byte marker plus one payload byte. **Verified** (`CrashTailRing` constructor, and the sample catches `ArgumentOutOfRangeException` for both).

## Minimal example

```csharp
var collector = new CollectorOptions
{
    DumpPath = Path.Combine(workDir, "crashes"),
    FirstChance = DumpType.Mini,
    LastChance = DumpType.Full,
    KeepCount = 3,
    DumpTimeoutMs = 1500,
};

var recovered = CrashTailSnapshot.TryWrite(ringPath, outputPath);
// 4 for a ring holding four records
// outputPath starts with:
// [Brutal.Monitor] the most recent 4 log lines - full history in synthetic.log
```

The excerpt is copied from [`samples/Docs/DocsMonitorCommon.cs`](../../samples/Docs/DocsMonitorCommon.cs).

## Inferences

None.

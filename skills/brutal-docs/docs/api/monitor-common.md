# Brutal.Monitor.Common API

**Namespace:** `Brutal.Monitor.Common`
**Library:** `Brutal.Monitor.Common`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Monitor.Common@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Monitor.Common@2026.10.3`: None found.

The library has four public types, all hand-written and all in one namespace. The other four types in the assembly are internal: `CrashTailRing`, `MonitorFileNames`, `ProcessResponseReader` and `ProcessExtension`. They are documented on the [concept page](../concepts/monitor-common.md) because they define the crash-tail file format and the run-file naming rules, but they are not part of the public surface. **Verified** (`Brutal.Monitor.Common/Shared.cs`, `CrashTail.cs`, `MonitorFileNames.cs`, `ProcessResponseReader.cs`, `ProcessExtension.cs`).

The checkout has no project files, so this page documents the source. `samples/Docs/DocsMonitorCommon.cs` pins `Ahwoo.Brutal.Monitor.Common@2026.10.3`, so every result quoted from the run verifies that package, not this checkout. **Verified** (repository root contains no `.sln`, `.csproj` or `Directory.*` file, and `dotnet run samples/Docs/DocsMonitorCommon.cs` exited 0 with 80 `PASS` lines).

The comparison covered the type list and the member list. **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.Monitor.Common --version 2026.10.3 --assembly Brutal.Monitor.Common --library Brutal.Monitor.Common` printed `checkout types: 4`, `package types: 4`, `missing from checkout index: 0`, `missing from package: 0`, and a reflection dump of every public constant, field, constructor and method of the pinned assembly matched the source declarations).

## Hand-written types

### Namespace `Brutal.Monitor.Common`

#### `CrashTailSnapshot`

```csharp
public static class CrashTailSnapshot
{
    public const int NoTail = -1;
    public const int SnapshotFailed = -2;

    public static int TryWrite(string ringPath, string outputPath);
}
```

- **Parameters:** `ringPath` is the memory-mapped ring file to read. `outputPath` is the text file to create when lines are recovered.
- **Returns:** the number of log lines recovered. `NoTail` (`-1`) when the ring is missing, foreign, of another version, or cleanly retired. `SnapshotFailed` (`-2`) when the read or the write threw. `0` when the ring holds no complete record.
- **Behavior:** validates the 64-byte header, walks every slot, and skips a slot whose sequence is not positive, whose length falls outside the payload, or whose sequence changes between the two reads. Surviving records are sorted by sequence and written oldest first under the header `[Brutal.Monitor] the most recent <count> log lines - full history in <log name>`, where the log name is `Path.GetFileNameWithoutExtension(ringPath)`. No output file is created for `0` or `NoTail`. A retired ring is recognised by a zero magic, which a clean `Dispose` writes before it deletes the file.
- **Threading or ordering:** opens the ring with `FileShare.ReadWrite` and reads it through a read-only memory-mapped view, so a snapshot can run while the writer holds the ring. A slot being rewritten is skipped rather than read torn. Records reach the output in ascending sequence order regardless of slot order.
- **Exceptions:** none. Every failure is caught and reported as `SnapshotFailed`.
- **Verified** (`Brutal.Monitor.Common/CrashTail.cs`, `CrashTailSnapshot.TryWrite`, `CrashTailRing.Magic`, `CrashTailRing.Dispose`, `samples/Docs/DocsMonitorCommon.cs` printed `TryWrite=4`, `header="[Brutal.Monitor] the most recent 4 log lines - full history in synthetic.log"`, `empty ring: TryWrite=0 wroteFile=False`, `missing ring: TryWrite=-1`, `retired ring: TryWrite=-1`, `foreign magic: TryWrite=-1 wrong version: TryWrite=-1`, `corrupt length: TryWrite=1` and `unwritable output: TryWrite=-2`).

#### `CollectorOptions`

```csharp
public struct CollectorOptions
{
    public string DumpPath = "";

    public DumpType FirstChance = DumpType.None;
    public DumpType LastChance = DumpType.None;

    public int KeepCount = 5;

    public int DumpTimeoutMs = 60000;

    public CollectorOptions() { }
}
```

| Field | Type | `new CollectorOptions()` | `default(CollectorOptions)` |
| --- | --- | --- | --- |
| `DumpPath` | `string` | `""` | `null` |
| `FirstChance` | `DumpType` | `DumpType.None` | `DumpType.None` |
| `LastChance` | `DumpType` | `DumpType.None` | `DumpType.None` |
| `KeepCount` | `int` | `5` | `0` |
| `DumpTimeoutMs` | `int` | `60000` | `0` |

- **Behavior:** plain data. The struct validates nothing, creates no directory and starts no collection. `DumpPath` names the directory the collector is told to use, `FirstChance` and `LastChance` select a dump kind for each handler, `KeepCount` is a retention count, and `DumpTimeoutMs` is the time a dying host waits for a dump write.
- **Threading or ordering:** none. The host copies the struct into a field and forwards it to its subprocess. **Verified** (`Brutal.Monitor.Host/Monitor.cs`, `Monitor.AddCollector`, the tab-separated `AddCollector` line).
- **Verified** (`Brutal.Monitor.Common/Shared.cs`, `CollectorOptions`, and `samples/Docs/DocsMonitorCommon.cs` prints `new: DumpPath="" FirstChance=None LastChance=None KeepCount=5 DumpTimeoutMs=60000` and `default: DumpPath="" KeepCount=0 DumpTimeoutMs=0`, and asserts `default(CollectorOptions) leaves DumpPath null`).
- **Verified** (`Brutal.Monitor.Host/Monitor.cs`, `Monitor.AddCollector` throws `DirectoryNotFoundException` when `DumpPath` does not exist, so the directory must be created by the game).
- **Verified (package):** the packaged subprocess creates `<DumpPath>/FirstChance` and writes first-chance dumps there (`samples/Docs/DocsMonitorHost.cs`, printed `firstChance=...\FirstChance\...dmp`).
- **Unverified** (`Shared.cs`, the field comments: the `LastChance` subfolder and the retention meaning of `KeepCount` appear in comments only. No code in this checkout creates that subfolder or enforces the count. The host forwards all five fields to its subprocess).

#### `DumpType`

```csharp
public enum DumpType
{
    None = 0,
    Triage,
    Mini,
    Full,
    Heap,
}
```

| Member | Value |
| --- | --- |
| `None` | 0 |
| `Triage` | 1 |
| `Mini` | 2 |
| `Full` | 3 |
| `Heap` | 4 |

- **Behavior:** a plain tag with no `[Flags]` attribute and no methods. `CollectorOptions.FirstChance` and `CollectorOptions.LastChance` carry it. `None` disables the handler the host registers for that field, and any other value registers it. The library assigns no other meaning to the members.
- **Verified** (`Brutal.Monitor.Common/Shared.cs`, `DumpType`, `samples/Docs/DocsMonitorCommon.cs` printed `None=0 Triage=1 Mini=2 Full=3 Heap=4`, and `Brutal.Monitor.Host/Monitor.cs`, `Monitor.AddCollector` compares both fields against `DumpType.None`).

#### `LoggerOptions`

```csharp
public struct LoggerOptions
{
    public string LogDirectory = "";

    public int FlushIntervalMs = 100;

    public int MaxArchives = 10;

    public LoggerOptions() { }
}
```

| Field | Type | `new LoggerOptions()` | `default(LoggerOptions)` |
| --- | --- | --- | --- |
| `LogDirectory` | `string` | `""` | `null` |
| `FlushIntervalMs` | `int` | `100` | `0` |
| `MaxArchives` | `int` | `10` | `0` |

- **Behavior:** plain data. `LogDirectory` is the directory the log and its ring are created in, `FlushIntervalMs` bounds how long a buffered line can sit before it reaches the OS, and `MaxArchives` is a retention count for archives and recovered tails. The struct validates nothing and creates no directory.
- **Threading or ordering:** none. The host reads the values when it opens its writer and never keeps them for a later read. **Verified** (`Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `BackgroundLogWriter.Open`).
- **Verified** (`Brutal.Monitor.Common/Shared.cs`, `LoggerOptions`, and `samples/Docs/DocsMonitorCommon.cs` prints `new: LogDirectory="" FlushIntervalMs=100 MaxArchives=10` and `default: FlushIntervalMs=0 MaxArchives=0`, and asserts `default(LoggerOptions) leaves LogDirectory null`).
- **Verified** (`Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `DrainWaitMs` is 100 and `Open` computes `Math.Max(options.FlushIntervalMs, DrainWaitMs)`, so the interval never drops below 100 ms. `PruneRecoveredTails` and `LogArchiver.Rotate` return before deleting when `MaxArchives <= 0`, so zero keeps every archive and recovered tail).
- **Verified** (`BackgroundLogWriter.Open` throws `DirectoryNotFoundException` when `LogDirectory` does not exist, so the game creates the directory).

## Generated bindings

None. All five source files are hand-written, the library declares no `LibraryImport` or `DllImport`, and `Brutal.Monitor.Common/` contains no `Generated/` directory and no `.gen.cs` file. **Verified** (the source tree, and the reflection dump of the pinned assembly lists only the four public types above).

## Skipped public types

| Type | Reason |
| --- | --- |
| None | All four public types are documented above. |

## Full type index

The library is hand-written, so the index is inlined rather than generated into `docs/api/monitor-common.index.md`. **Verified** (source tree, and `python docs/tools/gen_type_index.py Brutal.Monitor.Common` listed the same four types).

| Type | Arity | Kind | Namespace | File |
| --- | --- | --- | --- | --- |
| [`CollectorOptions`](#collectoroptions) | 0 | struct | `Brutal.Monitor.Common` | `Brutal.Monitor.Common/Shared.cs` |
| [`CrashTailSnapshot`](#crashtailsnapshot) | 0 | class | `Brutal.Monitor.Common` | `Brutal.Monitor.Common/CrashTail.cs` |
| [`DumpType`](#dumptype) | 0 | enum | `Brutal.Monitor.Common` | `Brutal.Monitor.Common/Shared.cs` |
| [`LoggerOptions`](#loggeroptions) | 0 | struct | `Brutal.Monitor.Common` | `Brutal.Monitor.Common/Shared.cs` |

The complete enum member list with values is the `DumpType` table above. The library declares no other enum and no generated enum appendix.

## Inferences

None.

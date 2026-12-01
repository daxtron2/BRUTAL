/*
 * DocsMonitorCommon
 *
 * Covers Brutal.Monitor.Common: CollectorOptions and LoggerOptions defaults and
 * round trips, every DumpType value, the run-file naming rules behind MonitorFileNames,
 * and CrashTailSnapshot.TryWrite against hand-built ring files (missing, retired,
 * foreign, empty, corrupt, sorted, and truncated). The internal CrashTailRing is driven
 * through reflection to show sequence numbers, slot reuse, truncation markers, clean
 * retirement, Preserve, idempotent Dispose and argument checks. Also checks the
 * process helpers: response-line splitting, a wait against a dead reader, and a sync
 * write to an unstarted process. Prints each result and asserts it.
 */

#:package Ahwoo.Brutal.Monitor.Common@2026.10.3

using System.Diagnostics;
using System.Reflection;
using System.Text;
using Brutal.Monitor.Common;

var assembly = typeof(CrashTailSnapshot).Assembly;
var fileNames = assembly.GetType("Brutal.Monitor.Common.MonitorFileNames", true)!;
var ringType = assembly.GetType("Brutal.Monitor.Common.CrashTailRing", true)!;
var readerType = assembly.GetType("Brutal.Monitor.Common.ProcessResponseReader", true)!;
var extensionType = assembly.GetType("Brutal.Monitor.Common.ProcessExtension", true)!;

var workDir = Path.Combine(Path.GetTempPath(), "brutal-monitor-docs-" + Environment.ProcessId);
if (Directory.Exists(workDir))
    Directory.Delete(workDir, recursive: true);
Directory.CreateDirectory(workDir);

// The ring layout the snapshot reader expects, taken from the shipped internal constants.
var magic = (long)ringType.GetField("Magic", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
var version = (int)ringType.GetField("Version", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
var headerSize = (int)ringType.GetField("HeaderSize", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
var slotHeaderSize = (int)ringType.GetField("SlotHeaderSize", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;

Console.WriteLine("== ring and file-name constants ==");
Console.WriteLine($"Magic=0x{magic:X16} Version={version} HeaderSize={headerSize} SlotHeaderSize={slotHeaderSize}");
Check(magic == 0x4C49_4154_5242_4D42, "the ring magic is 0x4C49415452424D42");
Check(version == 1, "the ring format version is 1");
Check(headerSize == 64, "the header is 64 bytes");
Check(slotHeaderSize == 12, "a slot header is 12 bytes (long sequence, int length)");

var defaultSlotCount = (int)ringType.GetField("DefaultSlotCount", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
var defaultSlotSize = (int)ringType.GetField("DefaultSlotSize", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
var stampFormat = (string)fileNames.GetField("StampFormat", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
Console.WriteLine($"DefaultSlotCount={defaultSlotCount} DefaultSlotSize={defaultSlotSize} StampFormat=\"{stampFormat}\"");
Check(defaultSlotCount == 1024, "the default ring holds 1024 slots");
Check(defaultSlotSize == 4096, "the default slot size is 4096 bytes");
Check(stampFormat == "yyMMdd-HHmmss", "a run stamp is yyMMdd-HHmmss");

Console.WriteLine("== DumpType ==");
Console.WriteLine($"None={(int)DumpType.None} Triage={(int)DumpType.Triage} Mini={(int)DumpType.Mini} Full={(int)DumpType.Full} Heap={(int)DumpType.Heap}");
Check((int)DumpType.None == 0, "DumpType.None is 0");
Check((int)DumpType.Triage == 1, "DumpType.Triage is 1");
Check((int)DumpType.Mini == 2, "DumpType.Mini is 2");
Check((int)DumpType.Full == 3, "DumpType.Full is 3");
Check((int)DumpType.Heap == 4, "DumpType.Heap is 4");
Check(Enum.GetValues<DumpType>().Length == 5, "DumpType declares five values");

Console.WriteLine("== CollectorOptions ==");
var newCollector = new CollectorOptions();
Console.WriteLine($"new: DumpPath=\"{newCollector.DumpPath}\" FirstChance={newCollector.FirstChance} LastChance={newCollector.LastChance} KeepCount={newCollector.KeepCount} DumpTimeoutMs={newCollector.DumpTimeoutMs}");
Check(newCollector.DumpPath == "", "DumpPath defaults to the empty string");
Check(newCollector.FirstChance == DumpType.None, "FirstChance defaults to DumpType.None");
Check(newCollector.LastChance == DumpType.None, "LastChance defaults to DumpType.None");
Check(newCollector.KeepCount == 5, "KeepCount defaults to 5");
Check(newCollector.DumpTimeoutMs == 60000, "DumpTimeoutMs defaults to 60000");

var defaultCollector = default(CollectorOptions);
Console.WriteLine($"default: DumpPath=\"{defaultCollector.DumpPath}\" KeepCount={defaultCollector.KeepCount} DumpTimeoutMs={defaultCollector.DumpTimeoutMs}");
Check(defaultCollector.KeepCount == 0, "default(CollectorOptions) bypasses the field initializers and keeps zero count");
Check(defaultCollector.DumpTimeoutMs == 0, "default(CollectorOptions) bypasses the field initializers and keeps zero timeout");
Check(defaultCollector.DumpPath is null, "default(CollectorOptions) leaves DumpPath null");

var collector = new CollectorOptions
{
    DumpPath = Path.Combine(workDir, "crashes"),
    FirstChance = DumpType.Mini,
    LastChance = DumpType.Full,
    KeepCount = 3,
    DumpTimeoutMs = 1500,
};
Check(collector.DumpPath.EndsWith("crashes", StringComparison.Ordinal), "DumpPath stores the directory it was given");
Check(collector.FirstChance == DumpType.Mini && collector.LastChance == DumpType.Full, "the two chance fields are independent");
Check(collector.KeepCount == 3 && collector.DumpTimeoutMs == 1500, "KeepCount and DumpTimeoutMs store the assigned values");

Console.WriteLine("== LoggerOptions ==");
var newLogger = new LoggerOptions();
Console.WriteLine($"new: LogDirectory=\"{newLogger.LogDirectory}\" FlushIntervalMs={newLogger.FlushIntervalMs} MaxArchives={newLogger.MaxArchives}");
Check(newLogger.LogDirectory == "", "LogDirectory defaults to the empty string");
Check(newLogger.FlushIntervalMs == 100, "FlushIntervalMs defaults to 100");
Check(newLogger.MaxArchives == 10, "MaxArchives defaults to 10");

var defaultLogger = default(LoggerOptions);
Console.WriteLine($"default: FlushIntervalMs={defaultLogger.FlushIntervalMs} MaxArchives={defaultLogger.MaxArchives}");
Check(defaultLogger.FlushIntervalMs == 0, "default(LoggerOptions) bypasses the field initializers and keeps a zero flush interval");
Check(defaultLogger.MaxArchives == 0, "default(LoggerOptions) bypasses the field initializers and keeps zero archives");
Check(defaultLogger.LogDirectory is null, "default(LoggerOptions) leaves LogDirectory null");

var logger = new LoggerOptions
{
    LogDirectory = Path.Combine(workDir, "logs"),
    FlushIntervalMs = 250,
    MaxArchives = 4,
};
Check(logger.FlushIntervalMs == 250 && logger.MaxArchives == 4, "LoggerOptions stores the assigned values");

Console.WriteLine("== run file names ==");
var stamp = (string)CallStatic(fileNames, "Stamp", new DateTime(2025, 10, 27, 14, 30, 0))!;
var stem = (string)CallStatic(fileNames, "Stem", "gruntz", stamp, 4242)!;
var processStamp = (string)fileNames.GetProperty("ProcessStamp", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
var stampIsStamp = (bool)CallStatic(fileNames, "IsStamp", stamp)!;
var processStampIsStamp = (bool)CallStatic(fileNames, "IsStamp", processStamp)!;
Console.WriteLine($"Stamp={stamp} Stem={stem} ProcessStamp={processStamp}");
Check(stamp == "251027-143000", "Stamp formats a start time as yyMMdd-HHmmss");
Check(stem == "gruntz.251027-143000.4242", "Stem joins name, stamp and pid with dots");
Check(processStamp.Length == stamp.Length && processStampIsStamp, "ProcessStamp is a valid run stamp for this process");
Check(stampIsStamp, "IsStamp accepts a run stamp");
Check(!(bool)CallStatic(fileNames, "IsStamp", "20251027")!, "IsStamp rejects a date without a time");
Check(!(bool)CallStatic(fileNames, "IsStamp", "251027-143000.4")!, "IsStamp rejects a suffix that only starts like a stamp");

var owned = (string[]?)CallStatic(fileNames, "OwnedSuffix", "gruntz.251027-143000.4242.log", "gruntz");
var clientOwned = (string[]?)CallStatic(fileNames, "OwnedSuffix", "Gruntz.client.251027-143000.4242.log", "Gruntz");
var foreign = (string[]?)CallStatic(fileNames, "OwnedSuffix", "other.251027-143000.4242.log", "gruntz");
var wrongCase = (string[]?)CallStatic(fileNames, "OwnedSuffix", "gruntz.251027-143000.4242.log", "GRUNTZ");
Console.WriteLine($"OwnedSuffix(gruntz run)=[{(owned is null ? "null" : string.Join(",", owned))}] OwnedSuffix(Gruntz.client)=[{(clientOwned is null ? "null" : string.Join(",", clientOwned))}] OwnedSuffix(other)={(foreign is null ? "null" : string.Join(",", foreign))} OwnedSuffix(GRUNTZ)={(wrongCase is null ? "null" : string.Join(",", wrongCase))}");
Check(owned is { Length: 2 } && owned[0] == "251027-143000" && owned[1] == "4242", "OwnedSuffix splits the two parts after the name");
Check(clientOwned is { Length: 3 }, "OwnedSuffix returns three parts for Gruntz.client under the name Gruntz");
Check(foreign is null, "OwnedSuffix returns null for a file of another name");
Check(wrongCase is null, "OwnedSuffix compares the name ordinally, so case matters");

static bool TryParseArchive(Type type, string fileName, string name, out int timeStamp, out int index)
{
    var method = type.GetMethod("TryParseArchive", BindingFlags.Public | BindingFlags.Static, null,
        [typeof(string), typeof(string), typeof(int).MakeByRefType(), typeof(int).MakeByRefType()], null)!;
    object?[] arguments = [fileName, name, 0, 0];
    var matched = (bool)method.Invoke(null, arguments)!;
    timeStamp = (int)arguments[2]!;
    index = (int)arguments[3]!;
    return matched;
}

var archiveOk = TryParseArchive(fileNames, "gruntz.251027.3.log", "gruntz", out var archiveStamp, out var archiveIndex);
var runNotArchive = TryParseArchive(fileNames, "gruntz.251027-143000.4242.log", "gruntz", out _, out _);
var clientNotArchive = TryParseArchive(fileNames, "Gruntz.client.251027.3.log", "Gruntz", out _, out _);
Console.WriteLine($"archive: ok={archiveOk} stamp={archiveStamp} index={archiveIndex} runAsArchive={runNotArchive} clientAsArchive={clientNotArchive}");
Check(archiveOk && archiveStamp == 251027 && archiveIndex == 3, "TryParseArchive reads an all-numeric stamp and index");
Check(!runNotArchive, "TryParseArchive rejects a run name");
Check(!clientNotArchive, "TryParseArchive rejects a three-part name");

var runRing = Path.Combine(workDir, stem + ".log");
Check(Path.GetFileNameWithoutExtension(runRing) == stem, "a ring file is the run stem plus .log");

Console.WriteLine("== CrashTailSnapshot: synthetic ring ==");
var snapshotOut = Path.Combine(workDir, "snapshot.txt");
// The host names a ring "<stem>.log.ring", so the header's one-extension-off name is the log file.
var synthetic = Path.Combine(workDir, "synthetic.log.ring");
// Four slots, six writes, so the ring holds the last four records and reorders the slots.
BuildRing(synthetic, magic, version, slotCount: 4, slotSize: 64,
[
    (0, 5, "line 5"),
    (1, 6, "line 6"),
    (2, 3, "line 3"),
    (3, 4, "line 4"),
]);
var recovered = CrashTailSnapshot.TryWrite(synthetic, snapshotOut);
var snapshotText = File.ReadAllLines(snapshotOut);
Console.WriteLine($"TryWrite={recovered} lines={snapshotText.Length} header=\"{snapshotText[0]}\"");
Check(recovered == 4, "TryWrite returns the number of recovered lines");
Check(snapshotText[0] == "[Brutal.Monitor] the most recent 4 log lines - full history in synthetic.log", "the snapshot header counts the lines and names the log file");
Check(snapshotText[1] == "line 3" && snapshotText[2] == "line 4" && snapshotText[3] == "line 5" && snapshotText[4] == "line 6", "records are written oldest first by sequence number");
Check(snapshotText.Length == 5, "the file holds the header and one line per record");

var missingOut = Path.Combine(workDir, "missing.txt");
var missing = CrashTailSnapshot.TryWrite(Path.Combine(workDir, "absent.log"), missingOut);
Console.WriteLine($"missing ring: TryWrite={missing} NoTail={CrashTailSnapshot.NoTail} wroteFile={File.Exists(missingOut)}");
Check(missing == CrashTailSnapshot.NoTail, "TryWrite returns NoTail for a missing ring");
Check(CrashTailSnapshot.NoTail == -1, "NoTail is -1");
Check(!File.Exists(missingOut), "TryWrite writes nothing when there is no tail");

var retired = Path.Combine(workDir, "retired.log");
BuildRing(retired, magic, version, slotCount: 2, slotSize: 64, [(0, 1, "gone"), (1, 2, "gone too")]);
using (var stream = new FileStream(retired, FileMode.Open, FileAccess.Write))
    stream.Write(BitConverter.GetBytes(0L));
var retiredResult = CrashTailSnapshot.TryWrite(retired, Path.Combine(workDir, "retired.txt"));
Console.WriteLine($"retired ring: TryWrite={retiredResult}");
Check(retiredResult == CrashTailSnapshot.NoTail, "TryWrite returns NoTail for a cleanly retired ring");

var foreignRing = Path.Combine(workDir, "foreign.log");
BuildRing(foreignRing, 0x1234_5678_9ABC_DEF0, version, slotCount: 2, slotSize: 64, [(0, 1, "x")]);
var wrongVersionRing = Path.Combine(workDir, "wrongversion.log");
BuildRing(wrongVersionRing, magic, version + 1, slotCount: 2, slotSize: 64, [(0, 1, "x")]);
Console.WriteLine($"foreign magic: TryWrite={CrashTailSnapshot.TryWrite(foreignRing, Path.Combine(workDir, "foreign.txt"))} wrong version: TryWrite={CrashTailSnapshot.TryWrite(wrongVersionRing, Path.Combine(workDir, "wrongversion.txt"))}");
Check(CrashTailSnapshot.TryWrite(foreignRing, Path.Combine(workDir, "foreign.txt")) == CrashTailSnapshot.NoTail, "TryWrite returns NoTail for a foreign magic");
Check(CrashTailSnapshot.TryWrite(wrongVersionRing, Path.Combine(workDir, "wrongversion.txt")) == CrashTailSnapshot.NoTail, "TryWrite returns NoTail for another ring version");

var emptyRing = Path.Combine(workDir, "empty.log");
BuildRing(emptyRing, magic, version, slotCount: 2, slotSize: 64, []);
var emptyOut = Path.Combine(workDir, "empty.txt");
var emptyResult = CrashTailSnapshot.TryWrite(emptyRing, emptyOut);
Console.WriteLine($"empty ring: TryWrite={emptyResult} wroteFile={File.Exists(emptyOut)}");
Check(emptyResult == 0, "TryWrite returns zero for a ring with no records");
Check(!File.Exists(emptyOut), "TryWrite writes no file for an empty ring");

var corruptRing = Path.Combine(workDir, "corrupt.log");
BuildRing(corruptRing, magic, version, slotCount: 2, slotSize: 64, [(0, 2, "kept")]);
using (var stream = new FileStream(corruptRing, FileMode.Open, FileAccess.Write))
{
    // Slot 1 claims a payload longer than a slot holds and is skipped; slot 0 survives.
    stream.Position = headerSize + 64L + 8;
    stream.Write(BitConverter.GetBytes(4096));
}
var corruptResult = CrashTailSnapshot.TryWrite(corruptRing, Path.Combine(workDir, "corrupt.txt"));
Console.WriteLine($"corrupt length: TryWrite={corruptResult} text=\"{File.ReadAllLines(Path.Combine(workDir, "corrupt.txt")).LastOrDefault()}\"");
Check(corruptResult == 1, "a slot with an impossible length is skipped and the rest are kept");

var badOutput = Path.Combine(workDir, "no-such-directory", "snapshot.txt");
var failed = CrashTailSnapshot.TryWrite(synthetic, badOutput);
Console.WriteLine($"unwritable output: TryWrite={failed} SnapshotFailed={CrashTailSnapshot.SnapshotFailed}");
Check(failed == CrashTailSnapshot.SnapshotFailed, "TryWrite returns SnapshotFailed when the output cannot be written");
Check(CrashTailSnapshot.SnapshotFailed == -2, "SnapshotFailed is -2");

Console.WriteLine("== CrashTailRing ==");
var ringCtor = ringType.GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, [typeof(string), typeof(int), typeof(int)], null)!;
var liveRingPath = Path.Combine(workDir, "live.log");
using (var ring = (IDisposable)ringCtor.Invoke([liveRingPath, 3, 64]))
{
    Method(ring, "Write", [typeof(string)]).Invoke(ring, ["alpha"]);
    Method(ring, "Write", [typeof(string)]).Invoke(ring, ["beta"]);
    Method(ring, "Write", [typeof(string)]).Invoke(ring, [new string('g', 200)]);
    Method(ring, "Write", [typeof(string)]).Invoke(ring, ["delta"]);
    var sequence = (long)ringType.GetProperty("Sequence")!.GetValue(ring)!;
    var slotCount = (int)ringType.GetProperty("SlotCount")!.GetValue(ring)!;
    var slotSize = (int)ringType.GetProperty("SlotSize")!.GetValue(ring)!;
    var filePath = (string)ringType.GetProperty("FilePath")!.GetValue(ring)!;
    Console.WriteLine($"Sequence={sequence} SlotCount={slotCount} SlotSize={slotSize} FilePath=\"{Path.GetFileName(filePath)}\"");
    Check(sequence == 4, "Sequence counts every write, not only the retained slots");
    Check(slotCount == 3 && slotSize == 64, "SlotCount and SlotSize report the constructor values");
    Check(Path.GetFileName(filePath) == "live.log", "FilePath is the path the ring was created with");
    Check(new FileInfo(liveRingPath).Length == headerSize + 3L * 64, "the mapped file is the header plus one slot per record");

    var liveOut = Path.Combine(workDir, "live-snapshot.txt");
    var liveCount = CrashTailSnapshot.TryWrite(liveRingPath, liveOut);
    var liveLines = File.ReadAllLines(liveOut);
    Console.WriteLine($"snapshot of an open ring: TryWrite={liveCount} last=\"{liveLines[^1]}\" truncated={liveLines[2].EndsWith(" [truncated]", StringComparison.Ordinal)}");
    Check(liveCount == 3, "a three-slot ring retains the last three writes");
    Check(liveLines[1] == "beta" && liveLines[^1] == "delta", "the ring keeps the newest records in sequence order");
    Check(liveLines[2].EndsWith(" [truncated]", StringComparison.Ordinal), "a line longer than the slot is marked truncated");
    Check(liveLines[2].Length == 64 - slotHeaderSize, "a truncated line fills the payload including the marker");

    ring.Dispose();
    Check(!File.Exists(liveRingPath), "Dispose deletes the ring file when nothing preserved it");
    Check(CrashTailSnapshot.TryWrite(liveRingPath, Path.Combine(workDir, "live-again.txt")) == CrashTailSnapshot.NoTail, "a deleted ring leaves nothing to recover");
}

var keptRingPath = Path.Combine(workDir, "kept.log");
var keptRing = (IDisposable)ringCtor.Invoke([keptRingPath, 2, 64]);
Method(keptRing, "Write", [typeof(string)]).Invoke(keptRing, ["kept-one"]);
Method(keptRing, "Write", [typeof(string)]).Invoke(keptRing, ["kept-two"]);
Method(keptRing, "Preserve", Type.EmptyTypes).Invoke(keptRing, null);
keptRing.Dispose();
var keptCount = CrashTailSnapshot.TryWrite(keptRingPath, Path.Combine(workDir, "kept-snapshot.txt"));
var keptLines = File.ReadAllLines(Path.Combine(workDir, "kept-snapshot.txt"));
Console.WriteLine($"preserved ring: exists={File.Exists(keptRingPath)} TryWrite={keptCount} lines=\"{string.Join("/", keptLines[1..])}\"");
Check(File.Exists(keptRingPath), "Preserve keeps the ring file after Dispose");
Check(keptCount == 2 && keptLines[1] == "kept-one" && keptLines[2] == "kept-two", "a preserved ring still yields its tail");

Method(keptRing, "Dispose", Type.EmptyTypes).Invoke(keptRing, null);
Check(File.Exists(keptRingPath), "a second Dispose neither throws nor retires the preserved ring");

var badCountThrew = false;
try
{
    ringCtor.Invoke([Path.Combine(workDir, "bad-count.log"), 0, 64]);
}
catch (TargetInvocationException ex) when (ex.InnerException is ArgumentOutOfRangeException)
{
    badCountThrew = true;
}
Check(badCountThrew, "a slot count below one throws ArgumentOutOfRangeException");

var badSizeThrew = false;
try
{
    ringCtor.Invoke([Path.Combine(workDir, "bad-size.log"), 2, slotHeaderSize + 12]);
}
catch (TargetInvocationException ex) when (ex.InnerException is ArgumentOutOfRangeException)
{
    badSizeThrew = true;
}
Check(badSizeThrew, "a slot size too small for the header and marker throws ArgumentOutOfRangeException");

Console.WriteLine("== process helpers ==");
static bool TrySplitResponse(Type type, string? line, out string command, out string response)
{
    var method = type.GetMethod("TrySplitResponse", BindingFlags.NonPublic | BindingFlags.Static, null,
        [typeof(string), typeof(string).MakeByRefType(), typeof(string).MakeByRefType()], null)!;
    object?[] arguments = [line, "", ""];
    var split = (bool)method.Invoke(null, arguments)!;
    command = (string)arguments[1]!;
    response = (string)arguments[2]!;
    return split;
}

var tagged = TrySplitResponse(readerType, "FirstChance OK C:\\dumps\\a.dmp", out var command, out var response);
var bare = TrySplitResponse(readerType, "Ready", out var bareCommand, out var bareResponse);
var blank = TrySplitResponse(readerType, "", out _, out _);
Console.WriteLine($"split: tagged={tagged} command=\"{command}\" response=\"{response}\" bare=\"{bareCommand}\" bareResponseEmpty={bareResponse.Length == 0} blank={blank}");
Check(tagged && command == "FirstChance" && response == "OK C:\\dumps\\a.dmp", "TrySplitResponse splits the tag at the first space");
Check(bare && bareCommand == "Ready" && bareResponse == "", "a line without a space is a tag with an empty response");
Check(!blank, "an empty line is not a response");

var deadProcess = new Process();
deadProcess.StartInfo.RedirectStandardInput = true;
deadProcess.StartInfo.RedirectStandardOutput = true;
var readerCtor = readerType.GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, [typeof(Process)], null)!;
var reader = readerCtor.Invoke([deadProcess]);
var wait = (string?)readerType.GetMethod("WaitFor", [typeof(string), typeof(int)])!.Invoke(reader, ["Ping", 300]);
Console.WriteLine($"WaitFor on a dead child: {(wait is null ? "null" : wait)}");
Check(wait is null, "WaitFor returns null when the child never answers");
readerType.GetMethod("Dispose", Type.EmptyTypes)!.Invoke(reader, null);

var wroteThrough = true;
try
{
    extensionType.GetMethod("WriteLineSync", [typeof(Process), typeof(string)])!.Invoke(null, [deadProcess, "Ping"]);
}
catch (TargetInvocationException)
{
    wroteThrough = false;
}
Console.WriteLine($"WriteLineSync on an unstarted process threw={!wroteThrough}");
Check(wroteThrough, "WriteLineSync swallows the error of a process with no input stream");
deadProcess.Dispose();
readerType.GetMethod("Dispose", Type.EmptyTypes)!.Invoke(reader, null);

Directory.Delete(workDir, recursive: true);
Console.WriteLine("all monitor-common checks passed");

static object? CallStatic(Type type, string name, params object?[] arguments)
{
    var method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null,
        arguments.Select(a => a!.GetType()).ToArray(), null)!;
    return method.Invoke(null, arguments);
}

static MethodInfo Method(object target, string name, Type[] parameters) =>
    target.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, parameters, null)!;

static void BuildRing(string path, long magic, int version, int slotCount, int slotSize, (int Slot, long Sequence, string Line)[] records)
{
    var bytes = new byte[64 + (long)slotCount * slotSize];
    BitConverter.GetBytes(magic).CopyTo(bytes, 0);
    BitConverter.GetBytes(version).CopyTo(bytes, 8);
    BitConverter.GetBytes(slotCount).CopyTo(bytes, 12);
    BitConverter.GetBytes(slotSize).CopyTo(bytes, 16);

    foreach (var (slot, sequence, line) in records)
    {
        var offset = 64 + slot * slotSize;
        var payload = Encoding.UTF8.GetBytes(line);
        BitConverter.GetBytes(sequence).CopyTo(bytes, offset);
        BitConverter.GetBytes(payload.Length).CopyTo(bytes, offset + 8);
        payload.CopyTo(bytes, offset + 12);
    }

    File.WriteAllBytes(path, bytes);
}

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException("FAILED: " + message);

    Console.WriteLine("PASS " + message);
}

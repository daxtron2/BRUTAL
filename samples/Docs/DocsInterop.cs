/*
 * DocsInterop
 *
 * Marshals a generated [InteropHandle] struct through [LibraryImport] in both directions,
 * then sends a managed string to native code as UTF-8 with InteropStringMarshaller.
 * The native side copies the bytes into an unmanaged buffer, the sample reads them back,
 * and strchr returns a suffix that the marshaller decodes as UTF-8.
 *
 * Windows only: the native targets are kernel32.dll and ucrtbase.dll.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.BRUTAL.Interop@2026.10.2
#:package Ahwoo.Brutal.Core@2026.10.4

using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using Brutal.Interop;

var expectedPid = (uint)Environment.ProcessId;

// Return direction: the generated handle is converted from the native handle value.
var process = Native.GetCurrentProcess();
Console.WriteLine($"GetCurrentProcess(): pointer={process.Pointer.Value} isNull={process.IsNull()}");

if (process.IsNull())
    throw new InvalidOperationException("GetCurrentProcess() returned a null handle.");
if (process.Pointer.Value != -1)
    throw new InvalidOperationException($"Expected the current-process pseudo handle (-1), got {process.Pointer.Value}.");

// Parameter direction: the generated handle is converted to the native handle value.
var reportedPid = Native.GetProcessId(process);
Console.WriteLine($"GetProcessId(handle)={reportedPid} Environment.ProcessId={expectedPid} equal={reportedPid == expectedPid}");

if (reportedPid != expectedPid)
    throw new InvalidOperationException($"GetProcessId returned {reportedPid}, expected {expectedPid}.");

// The marshaller itself is a pair of static conversions.
var unmanaged = InteropHandleMarshaller<ProcessHandle, ProcessHandle.Handle>.ConvertToUnmanaged(process);
var roundTripped = InteropHandleMarshaller<ProcessHandle, ProcessHandle.Handle>.ConvertToManaged(unmanaged);
Console.WriteLine($"marshaller round trip: pointer={roundTripped.Pointer.Value} equal={roundTripped.Pointer.Value == process.Pointer.Value}");

if (roundTripped.Pointer.Value != process.Pointer.Value)
    throw new InvalidOperationException("InteropHandleMarshaller round trip changed the handle value.");

var empty = default(ProcessHandle);
Console.WriteLine($"default(ProcessHandle).IsNull()={empty.IsNull()}");

if (!empty.IsNull())
    throw new InvalidOperationException("A zeroed handle did not report IsNull().");

// The generator adds [NativeMarshalling] with the generic handle marshaller.
var marshalling = (NativeMarshallingAttribute?)Attribute.GetCustomAttribute(typeof(ProcessHandle), typeof(NativeMarshallingAttribute));
Console.WriteLine($"ProcessHandle [NativeMarshalling]={marshalling?.NativeType}");

if (marshalling?.NativeType.GetGenericTypeDefinition() != typeof(InteropHandleMarshaller<,>))
    throw new InvalidOperationException("ProcessHandle does not carry the InteropHandleMarshaller attribute.");

unsafe
{
    // The generator also adds an implicit conversion from the raw native pointer.
    ProcessHandle fromPointer = (void*)process.Pointer.Value;
    Console.WriteLine($"implicit (void*) -> ProcessHandle: pointer={fromPointer.Pointer.Value}");

    if (fromPointer.Pointer.Value != process.Pointer.Value)
        throw new InvalidOperationException("The implicit pointer conversion changed the handle value.");
}

// The generated struct holds only its nested Handle value, so Unsafe.As maps the same bits.
var handleFields = typeof(ProcessHandle).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
var handleSize = Unsafe.SizeOf<ProcessHandle>();
var innerSize = Unsafe.SizeOf<ProcessHandle.Handle>();
Console.WriteLine($"ProcessHandle: instance fields={handleFields.Length} field type={handleFields[0].FieldType.Name} sizeof={handleSize} sizeof(Handle)={innerSize}");

if (handleFields.Length != 1 || handleFields[0].FieldType != typeof(ProcessHandle.Handle))
    throw new InvalidOperationException("ProcessHandle does not hold exactly one nested Handle field.");
if (handleSize != innerSize)
    throw new InvalidOperationException($"ProcessHandle is {handleSize} bytes but ProcessHandle.Handle is {innerSize} bytes.");

unsafe
{
    ProcessHandle arbitrary = (void*)0x1234;
    var roundTrip = InteropHandleMarshaller<ProcessHandle, ProcessHandle.Handle>.ConvertToManaged(
        InteropHandleMarshaller<ProcessHandle, ProcessHandle.Handle>.ConvertToUnmanaged(arbitrary));
    var bitsKept = roundTrip.Pointer.Value == 0x1234;
    Console.WriteLine($"marshaller round trip 0x1234: pointer=0x{roundTrip.Pointer.Value:X} equal={bitsKept}");

    if (!bitsKept)
        throw new InvalidOperationException("InteropHandleMarshaller did not preserve the 0x1234 handle bits.");
}

// Parameter direction for strings: a managed string reaches native code as UTF-8 bytes.
const string Source = "Grüße|世界";
unsafe
{
    var byteCount = Encoding.UTF8.GetByteCount(Source);
    var buffer = (byte*)NativeMemory.Alloc((nuint)(byteCount + 1));
    try
    {
        var copyResult = Native.CopyUtf8(buffer, (nuint)(byteCount + 1), Source);
        Console.WriteLine($"strcpy_s result={copyResult}");

        if (copyResult != 0)
            throw new InvalidOperationException($"strcpy_s failed with errno {copyResult}.");

        var observed = new ReadOnlySpan<byte>(buffer, byteCount + 1).ToArray();
        var expectedBytes = Encoding.UTF8.GetBytes(Source);
        Console.WriteLine($"native bytes  = {Convert.ToHexString(observed)}");
        Console.WriteLine($"managed bytes = {Convert.ToHexString(expectedBytes)}00");

        var bytesMatch = observed.AsSpan(0, byteCount).SequenceEqual(expectedBytes);
        var terminated = observed[byteCount] == 0;
        Console.WriteLine($"bytes equal={bytesMatch} null terminated={terminated} byte count={byteCount}");

        if (!bytesMatch)
            throw new InvalidOperationException("The native buffer does not hold the UTF-8 encoding of the managed string.");
        if (!terminated)
            throw new InvalidOperationException("The marshalled string is not null terminated.");

        // Return direction for strings: a native byte pointer comes back as a managed string.
        var suffix = Native.FindCharacter(buffer, '|');
        Console.WriteLine($"strchr('|') result='{suffix}'");

        if (suffix != "|世界")
            throw new InvalidOperationException($"Expected the UTF-8 suffix '|世界', got '{suffix}'.");

        // A NULL return becomes an empty string for InteropStringMarshaller...
        var missing = Native.FindCharacter(buffer, 'z');
        Console.WriteLine($"InteropStringMarshaller NULL result: length={missing.Length} isNull={missing is null}");

        if (!string.IsNullOrEmpty(missing))
            throw new InvalidOperationException("A NULL native pointer did not become an empty string.");

        // ...and stays null for InteropNullableStringMarshaller.
        var missingNullable = Native.FindCharacterNullable(buffer, 'z');
        Console.WriteLine($"InteropNullableStringMarshaller NULL result: isNull={missingNullable is null}");

        if (missingNullable is not null)
            throw new InvalidOperationException("A NULL native pointer did not stay null.");
    }
    finally
    {
        NativeMemory.Free(buffer);
    }
}

Console.WriteLine($"InteropStringMarshaller.ManagedToUnmanagedIn.BufferSize={InteropStringMarshaller.ManagedToUnmanagedIn.BufferSize}");

// The 3 * Length estimate in FromManaged must never under-count the UTF-8 byte count.
var boundCases = new (string Label, string Value)[]
{
    ("ascii", "abc"),
    ("mixed", "Grüße|世界"),
    ("three-byte", "\uFFFF\uFFFF"),
    ("surrogate-pairs", "\uD83D\uDE00\uD83D\uDE00"),
};

foreach (var (label, value) in boundCases)
{
    var utf8Bytes = Encoding.UTF8.GetByteCount(value);
    var bound = 3 * value.Length;
    var estimateHolds = utf8Bytes <= bound;

    if (!estimateHolds)
        throw new InvalidOperationException($"{label}: UTF-8 needs {utf8Bytes} bytes but the estimate allows only {bound}.");

    // A buffer sized from the estimate has to hold the whole string.
    var sized = new byte[bound + 1];
    var stackPathInBuffer = false;
    var stackPathBytesEqual = false;
    var stackPathTerminated = false;
    unsafe
    {
        fixed (byte* pinned = sized)
        {
            var marshaller = new InteropStringMarshaller.ManagedToUnmanagedIn();
            marshaller.FromManaged(value, new Span<byte>(pinned, sized.Length));
            var pointer = marshaller.ToUnmanaged();
            stackPathInBuffer = pointer >= pinned && pointer < pinned + sized.Length;
            stackPathBytesEqual = new ReadOnlySpan<byte>(pointer, utf8Bytes).SequenceEqual(Encoding.UTF8.GetBytes(value));
            stackPathTerminated = pointer[utf8Bytes] == 0;
            marshaller.Free();
        }
    }

    // A buffer one byte short of the encoded length forces the allocation path.
    var small = new byte[utf8Bytes];
    var allocPathOutsideBuffer = false;
    var allocPathBytesEqual = false;
    var allocPathTerminated = false;
    unsafe
    {
        fixed (byte* pinned = small)
        {
            var marshaller = new InteropStringMarshaller.ManagedToUnmanagedIn();
            marshaller.FromManaged(value, new Span<byte>(pinned, small.Length));
            var pointer = marshaller.ToUnmanaged();
            allocPathOutsideBuffer = pointer < pinned || pointer >= pinned + small.Length;
            allocPathBytesEqual = new ReadOnlySpan<byte>(pointer, utf8Bytes).SequenceEqual(Encoding.UTF8.GetBytes(value));
            allocPathTerminated = pointer[utf8Bytes] == 0;
            marshaller.Free();
        }
    }

    Console.WriteLine($"{label}: units={value.Length} utf8 bytes={utf8Bytes} bound={bound} bound holds={estimateHolds} stack path in buffer={stackPathInBuffer} terminated={stackPathTerminated} bytes equal={stackPathBytesEqual} alloc path outside buffer={allocPathOutsideBuffer} terminated={allocPathTerminated} bytes equal={allocPathBytesEqual}");

    if (!stackPathInBuffer || !stackPathBytesEqual || !stackPathTerminated)
        throw new InvalidOperationException($"{label}: the estimate-sized buffer did not hold the marshalled string.");
    if (!allocPathOutsideBuffer || !allocPathBytesEqual || !allocPathTerminated)
        throw new InvalidOperationException($"{label}: the undersized buffer did not take the allocation path.");
}

[InteropHandle]
public readonly unsafe partial struct ProcessHandle
{
}

internal static unsafe partial class Native
{
    [LibraryImport("kernel32.dll")]
    internal static partial ProcessHandle GetCurrentProcess();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    internal static partial uint GetProcessId(ProcessHandle process);

    [LibraryImport("ucrtbase.dll", EntryPoint = "strcpy_s", StringMarshalling = StringMarshalling.Custom, StringMarshallingCustomType = typeof(InteropStringMarshaller))]
    internal static partial int CopyUtf8(byte* destination, nuint destinationSize, string source);

    [LibraryImport("ucrtbase.dll", EntryPoint = "strchr")]
    [return: MarshalUsing(typeof(InteropStringMarshaller))]
    internal static partial string FindCharacter(byte* value, int character);

    [LibraryImport("ucrtbase.dll", EntryPoint = "strchr")]
    [return: MarshalUsing(typeof(InteropNullableStringMarshaller))]
    internal static partial string? FindCharacterNullable(byte* value, int character);
}

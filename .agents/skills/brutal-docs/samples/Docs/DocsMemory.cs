/*
 * DocsMemory
 *
 * Allocates unmanaged memory with Mem, writes, fills, copies, clears and
 * reallocates it, frees it, and exercises PtrOwner<T> ownership through
 * Value, the indexer, AsSpan, Offset, Swap, Release, Reset and Dispose.
 * Prints every observed size and value, then asserts them.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Memory@2026.10.2

using Brutal;
using Brutal.Memory;
using Brutal.Pointers;

const int Elements = 4;

Console.WriteLine($"ByteSize.Of<int>()={ByteSize.Of<int>().Bytes} bytes ByteSize.Of<long>()={ByteSize.Of<long>().Bytes} bytes");

// --- one typed value -------------------------------------------------------
var single = Mem.Alloc<int>();
Check(!single.IsNull(), "Mem.Alloc<int>() returned a non-null pointer");
single.Value = 42;
Check(single.Value == 42, "Ptr<int>.Value round-trips a write");
Console.WriteLine($"Mem.Alloc<int>(): non-null={!single.IsNull()} value={single.Value} bytes={ByteSize.Of<int>().Bytes}");

var copied = Mem.AllocAndCopy(1234);
Check(copied.Value == 1234, "Mem.AllocAndCopy<int>(T) copies the value into the new block");
Console.WriteLine($"Mem.AllocAndCopy(1234): value={copied.Value}");

unsafe
{
    Mem.Free(single);
    Mem.Free(copied);
}

// Mem.Free does not clear the wrapper it was given.
Check(!copied.IsNull(), "Mem.Free leaves the Ptr<T> wrapper unchanged and non-null");
Console.WriteLine($"after Mem.Free: copied.IsNull()={copied.IsNull()} (dangling, do not dereference)");

// --- zeroed span -----------------------------------------------------------
var zeroed = Mem.AllocZeroed<long>(Elements);
Check(zeroed.Length == Elements, "Mem.AllocZeroed<long>(4) returned a span of four elements");
Check(zeroed.ToArray().All(v => v == 0), "Mem.AllocZeroed<long> returned zeroed bytes");
Console.WriteLine($"Mem.AllocZeroed<long>({Elements}): length={zeroed.Length} bytes={ByteSize.Of(zeroed).Bytes} allZero={zeroed.ToArray().All(v => v == 0)}");

for (var i = 0; i < zeroed.Length; i++)
    zeroed[i] = (i + 1) * 100;
Check(zeroed[3] == 400, "The zeroed span is writable through its indexer");
Console.WriteLine($"filled span: [{string.Join(", ", zeroed.ToArray())}]");

unsafe
{
    Mem.Free(zeroed);
}

// --- untyped block: fill, copy, clear --------------------------------------
var blockSource = Mem.Alloc(ByteSize.Of(16));
var blockDestination = Mem.Alloc(ByteSize.Of(16));

Mem.Fill(blockSource, ByteSize.Of(16), 0xAB);
Mem.Copy(blockSource, blockDestination, ByteSize.Of(16));
Check(blockDestination.AsSpan<byte>(16).ToArray().All(b => b == 0xAB), "Mem.Copy(Ptr, Ptr, ByteSize) copied every filled byte");
Console.WriteLine($"Mem.Fill(0xAB) then Mem.Copy(16 bytes): destination[0]=0x{blockDestination.AsSpan<byte>(16)[0]:X2}");

Mem.Clear(blockDestination, ByteSize.Of(16));
Check(blockDestination.AsSpan<byte>(16).ToArray().All(b => b == 0), "Mem.Clear zeroed the 16-byte block");
Console.WriteLine($"after Mem.Clear: destination[0]=0x{blockDestination.AsSpan<byte>(16)[0]:X2}");

// --- typed element copy ----------------------------------------------------
var typedSource = Mem.Alloc(ByteSize.Of<int>(Elements)).Cast<int>();
var typedDestination = Mem.Alloc(ByteSize.Of<int>(Elements)).Cast<int>();
for (var i = 0; i < Elements; i++)
    typedSource[i] = (i + 1) * 10;

Mem.Copy(typedSource, typedDestination, Elements);
Check(typedDestination.AsSpan(Elements).SequenceEqual(typedSource.AsSpan(Elements)), "Mem.Copy<int>(Ptr, Ptr, ElementCount) copied all four elements");
Console.WriteLine($"typed copy: [{string.Join(", ", typedDestination.AsSpan(Elements).ToArray())}]");

// --- realloc ---------------------------------------------------------------
var buffer = Mem.Alloc(ByteSize.Of(4));
var narrow = buffer.AsSpan<byte>(4);
narrow[0] = 1; narrow[1] = 2; narrow[2] = 3; narrow[3] = 4;

buffer = Mem.Realloc(buffer, ByteSize.Of(8));
var grown = buffer.AsSpan<byte>(8);
Check(grown.Length == 8, "Mem.Realloc resized the block to eight bytes");
Check(grown[0] == 1 && grown[1] == 2 && grown[2] == 3 && grown[3] == 4, "Mem.Realloc preserved the first four bytes");
Console.WriteLine($"Mem.Realloc 4 -> 8 bytes: first four bytes {grown[0]},{grown[1]},{grown[2]},{grown[3]}; length={grown.Length}");

var typedBuffer = Mem.Alloc(ByteSize.Of<int>(Elements)).Cast<int>();
typedBuffer[0] = 77;
typedBuffer = Mem.Realloc(typedBuffer, Elements * 2);
Check(typedBuffer.AsSpan(Elements * 2)[0] == 77, "Mem.Realloc<int>(Ptr<int>, ElementCount) kept the stored element");
Console.WriteLine($"Mem.Realloc<int> {Elements} -> {Elements * 2} elements: first element={typedBuffer.AsSpan(Elements * 2)[0]}");

// No overload records an element count. A Ptr<int> over a four-byte block
// builds spans of any length the caller names, with no check.
var singleIntBlock = Mem.Alloc<int>();
var declaredFour = singleIntBlock.AsSpan(4);
var declaredEight = singleIntBlock.AsSpan(8);
Check(declaredFour.Length == 4 && declaredEight.Length == 8,
    "Ptr<T>.AsSpan returned the caller's element count without checking the block size");
Console.WriteLine($"four-byte block gave spans of length {declaredFour.Length} and {declaredEight.Length} with no exception");

unsafe
{
    Mem.Free(blockSource);
    Mem.Free(blockDestination);
    Mem.Free(buffer);
    Mem.Free(typedSource);
    Mem.Free(typedDestination);
    Mem.Free(typedBuffer);
    Mem.Free(singleIntBlock);
}

// --- PtrOwner<T> ownership -------------------------------------------------
var owner = new PtrOwner<int>(7);
Check(!owner.IsNull(), "new PtrOwner<int>(7) allocated a block");
Console.WriteLine($"new PtrOwner<int>(7): value={owner.Value} IsNull={owner.IsNull()} addressIsZero={(nint)owner == 0}");

owner.Value = 11;
Check(owner.Value == 11, "PtrOwner<T>.Value is a writable reference");

owner[0] = 13;
Check(owner.Value == 13, "PtrOwner<T> indexer writes the owned element");

var view = owner.AsSpan(1);
view[0] = 17;
Check(owner.Value == 17, "PtrOwner<T>.AsSpan(1) aliases the owned block");

var offset = owner.Offset(1);
Check((nint)offset == (nint)owner.Ptr + sizeof(int), "PtrOwner<T>.Offset(1) moves one element past the start");
Console.WriteLine($"owner: value={owner.Value} span[0]={view[0]} offsetAddressDelta={(nint)offset - (nint)owner.Ptr}");

// Swap hands back the previous pointer, which still points at the old block.
var replacement = Mem.AllocAndCopy(23);
var oldPointer = owner.Swap(replacement);
Check((nint)owner.Ptr == (nint)replacement, "PtrOwner<T>.Swap installed the new pointer");
Check((nint)oldPointer != (nint)replacement, "PtrOwner<T>.Swap returned the previous pointer");
Check(owner.Value == 23, "PtrOwner<T>.Swap changed the value the owner reads");
Console.WriteLine($"Swap: value={owner.Value} oldPointerIsNull={oldPointer.IsNull()}");
unsafe
{
    Mem.Free(oldPointer);
}

// Release drops ownership without freeing.
var released = owner.Release();
Check(owner.IsNull(), "PtrOwner<T>.Release leaves the owner null");
Check(!released.IsNull(), "PtrOwner<T>.Release returned the pointer it held");
Console.WriteLine($"Release: owner.IsNull()={owner.IsNull()} released.IsNull()={released.IsNull()}");
unsafe
{
    Mem.Free(released);
}

// Reset adopts a new pointer. Release inside Reset drops the previous pointer
// without freeing it, so free it first when you still have the address.
var resetOwner = new PtrOwner<int>(31);
var dropped = resetOwner.Release();
unsafe
{
    Mem.Free(dropped);
}

var fresh = Mem.AllocAndCopy(37);
resetOwner.Reset(fresh);
Check(resetOwner.Value == 37, "PtrOwner<T>.Reset adopted the new pointer");
Check((nint)resetOwner.Ptr == (nint)fresh, "PtrOwner<T>.Reset keeps the adopted address");
Console.WriteLine($"Reset: value={resetOwner.Value} sameAddress={(nint)resetOwner.Ptr == (nint)fresh}");
resetOwner.Dispose();

// Dispose frees and nulls the pointer, and a second Dispose does not throw.
var disposable = new PtrOwner<int>(29);
var disposableAddress = (nint)disposable.Ptr;
disposable.Dispose();
Check(disposable.IsNull(), "PtrOwner<T>.Dispose nulls Ptr");
Console.WriteLine($"Dispose: addressBefore={disposableAddress} IsNullAfter={disposable.IsNull()}");
disposable.Dispose();
Check(disposable.IsNull(), "A second Dispose leaves the owner null and does not throw");
Console.WriteLine("second Dispose: ok");

// An undisposed PtrOwner runs its finalizer, which is what frees the block.
var weak = CreateUndisposedOwner();
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();
Check(!weak.IsAlive, "an undisposed PtrOwner was finalized and collected");
Console.WriteLine($"undisposed PtrOwner collected after finalization: {!weak.IsAlive}");

// --- ISize and ISize2D -----------------------------------------------------
ISize bufferSize = new BufferSize(64);
ISize2D imageSize = new ImageSize(320, 240);
Check(bufferSize.Size == 64, "ISize.Size returns the implementing value");
Check(imageSize.Width == 320 && imageSize.Height == 240, "ISize2D exposes Width and Height");
Console.WriteLine($"ISize.Size={bufferSize.Size} ISize2D={imageSize.Width}x{imageSize.Height}");

// --- span copy length check ------------------------------------------------
var sourceValues = new[] { 1, 2, 3 };
var shortDestination = new int[2];
var rejected = false;
var rejection = "";
try
{
    Mem.Copy<int>((ReadOnlySpan<int>)sourceValues, shortDestination);
}
catch (ArgumentException exception)
{
    rejected = true;
    rejection = exception.Message;
}

Check(rejected, "Mem.Copy(ReadOnlySpan<T>, Span<T>) rejects a short destination");
Console.WriteLine($"short destination rejected: {rejection}");

Console.WriteLine("all memory checks passed");

static WeakReference CreateUndisposedOwner()
{
    var leaked = new PtrOwner<int>(41);
    return new WeakReference(leaked);
}

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException($"check failed: {message}");
    Console.WriteLine($"  ok: {message}");
}

sealed class BufferSize(int size) : ISize
{
    public int Size { get; } = size;
}

sealed class ImageSize(int width, int height) : ISize2D
{
    public int Width { get; } = width;
    public int Height { get; } = height;
}

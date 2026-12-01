/*
 * DocsCollections
 *
 * Exercises the Brutal.Collections types: untyped NativeList growth, insertion,
 * removal, span views and the indexer stub, NativeList<T> with its indexer,
 * slices and enumerator, NativeStrideList and NativeStrideSpan stride access,
 * ScratchSpan<T> stack-or-rent buffering, FreeListIndexPool index reuse, and
 * Name<T> / Namespace<T> pooling. Prints every observed count, capacity and
 * value, then asserts them.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Collections@2026.10.2
#:package Ahwoo.Brutal.Core@2026.10.4

using System.Buffers;
using System.Runtime.CompilerServices;
using Brutal;
using Brutal.Collections;
using Brutal.Collections.Experimental;

// ---------------------------------------------------------------------------
// NativeList: untyped, measured in bytes
// ---------------------------------------------------------------------------
Console.WriteLine("== NativeList (untyped) ==");

using var raw = new NativeList(ByteSize.Of(4));
Console.WriteLine($"new NativeList(4): size={raw.Size.Bytes} capacity={raw.Capacity.Bytes} isNull={raw.IsNull()} isEmpty={raw.IsEmpty}");
Check((int)raw.Size.Bytes == 0 && (int)raw.Capacity.Bytes == 4, "the constructor allocates the requested byte capacity");
Check(!raw.IsNull(), "a non-zero initial capacity allocates memory");

raw.Add<int>(7);
Console.WriteLine($"Add<int>(7): size={raw.Size.Bytes} capacity={raw.Capacity.Bytes}");
Check((int)raw.Size.Bytes == 4, "Add<T> grows Size by sizeof(T)");
Check((int)raw.Capacity.Bytes == 4, "Add<T> fits inside the existing capacity");

raw.Add<int>(9);
Console.WriteLine($"Add<int>(9): size={raw.Size.Bytes} capacity={raw.Capacity.Bytes}");
Check((int)raw.Capacity.Bytes == 8, "a full 4-byte list doubles its capacity to 8");

raw.Add<long>(11);
Console.WriteLine($"Add<long>(11): size={raw.Size.Bytes} capacity={raw.Capacity.Bytes}");
Check((int)raw.Capacity.Bytes == 16, "a full 8-byte list doubles its capacity to 16");

Console.WriteLine($"AsSpan<int>(): length={raw.AsSpan<int>().Length} [{string.Join(", ", raw.AsSpan<int>().ToArray())}]");
Check(raw.AsSpan<int>().Length == 4, "AsSpan<int>() retypes the byte range, so its length is Size / sizeof(int)");

raw.RemoveAt(ByteSize.Of(4), ByteSize.Of(4));
Console.WriteLine($"RemoveAt(4, 4): size={raw.Size.Bytes} span<int>=[{string.Join(", ", raw.AsSpan<int>().ToArray())}]");
Check((int)raw.Size.Bytes == 12, "RemoveAt(ByteSize, ByteSize) removes the requested number of bytes");
Check(raw.AsSpan<int>().ToArray() is [7, 11, 0], "RemoveAt shifts the later bytes down");

using var byteRemove = new NativeList(new ReadOnlySpan<byte>([10, 20, 30, 40]));
byteRemove.RemoveAt(ByteSize.Of(1));
Console.WriteLine($"byte list RemoveAt(1): size={byteRemove.Size.Bytes} capacity={byteRemove.Capacity.Bytes} span<byte>=[{string.Join(", ", byteRemove.AsSpan<byte>().ToArray())}]");
Check((int)byteRemove.Size.Bytes == 3, "RemoveAt(ByteSize) removes one byte");
Check(byteRemove.AsSpan<byte>().ToArray() is [10, 30, 40], "RemoveAt(ByteSize) shifts the tail down by one byte");
Check((int)byteRemove.Capacity.Bytes == 4, "the ReadOnlySpan<byte> constructor sets the capacity to the span length");

raw.Insert<int>(ByteSize.Of(0), 5);
Console.WriteLine($"Insert<int>(0, 5): size={raw.Size.Bytes} capacity={raw.Capacity.Bytes} span<int>=[{string.Join(", ", raw.AsSpan<int>().ToArray())}]");
Check(raw.AsSpan<int>().ToArray() is [5, 7, 11, 0], "Insert<T> shifts later bytes up and writes the value");
Check((int)raw.Size.Bytes == 16, "Insert<T> grows Size by the stride");

raw.Insert<int>(ByteSize.Of(4), 13);
Console.WriteLine($"Insert<int>(4, 13) past capacity: size={raw.Size.Bytes} capacity={raw.Capacity.Bytes} span<int>=[{string.Join(", ", raw.AsSpan<int>().ToArray())}]");
Check(raw.AsSpan<int>().ToArray() is [5, 13, 7, 11, 0], "the reallocating Insert<T> path still inserts at the right index");
Check((int)raw.Size.Bytes == 20 && (int)raw.Capacity.Bytes == 16, "the reallocating Insert<T> path leaves Capacity below Size");

using var byteInsert = new NativeList(ByteSize.Of(4));
byteInsert.Insert(ByteSize.Zero, (byte)0xAA);
Console.WriteLine($"Insert(0, 0xAA): size={byteInsert.Size.Bytes} isNull={byteInsert.IsNull()}");
Check((int)byteInsert.Size.Bytes == 0, "Insert(ByteSize, byte) writes the byte without increasing Size");
byteInsert.Add<byte>(0xBB);
Check(byteInsert[0] == 0xBB, "because Size did not move, the next Add overwrites the inserted byte");

raw.AddRange(new ReadOnlySpan<byte>([0xEE, 0xFF]));
Console.WriteLine($"AddRange(byte[2]): size={raw.Size.Bytes} capacity={raw.Capacity.Bytes} last=[0x{raw[20]:X2}, 0x{raw[21]:X2}]");
Check(raw[20] == 0xEE && raw[21] == 0xFF, "AddRange(ReadOnlySpan<byte>) appends at the end");
Check((int)raw.Capacity.Bytes == 32, "AddRange grows the capacity to fit the new size");

// Doubling growth: the reallocation count tracks log2(n), so the copies per Add stay bounded.
using var growthProbe = new NativeList();
var growthCapacities = new List<int>();
var lastGrowthCapacity = 0;
const int GrowthAdds = 4096;
for (var i = 0; i < GrowthAdds; i++)
{
    growthProbe.Add((byte)(i & 0xFF));
    var capacity = (int)growthProbe.Capacity.Bytes;
    if (capacity != lastGrowthCapacity)
    {
        growthCapacities.Add(capacity);
        lastGrowthCapacity = capacity;
    }
}
Console.WriteLine($"growth over {GrowthAdds} byte Adds: capacities=[{string.Join(", ", growthCapacities)}] size={growthProbe.Size.Bytes} final={growthProbe.Capacity.Bytes}");
Check((int)growthProbe.Size.Bytes == GrowthAdds, "the growth probe holds one byte per Add");
Check(growthCapacities[0] == 4, "the first growth allocates the default capacity of 4 bytes");
var exactDoubling = true;
for (var i = 1; i < growthCapacities.Count; i++)
    exactDoubling &= growthCapacities[i] == growthCapacities[i - 1] * 2;
Check(exactDoubling, "every capacity increase doubles the previous capacity");
Check(growthCapacities[^1] == GrowthAdds, "the final capacity is the power-of-two size that holds 4096 bytes");
Check(growthCapacities.Count <= 12, "4096 Adds reallocate at most 12 times, so Add stays amortized constant time");

raw.TrimExcess();
Console.WriteLine($"TrimExcess(): size={raw.Size.Bytes} capacity={raw.Capacity.Bytes}");
Check((int)raw.Capacity.Bytes == 22, "TrimExcess shrinks the capacity to Size");

using var ragged = new NativeList(new ReadOnlySpan<byte>([1, 2, 3]));
var raggedView = ragged.AsSpan<int>();
Console.WriteLine($"AsSpan<int>() over 3 bytes: length={raggedView.Length} (Size is not a multiple of sizeof(int))");
Check(raggedView.Length == 0, "AsSpan<T> truncates a byte Size that is not a multiple of sizeof(T)");

var boundsRejected = false;
try { _ = raw[22]; } catch (IndexOutOfRangeException) { boundsRejected = true; }
Check(boundsRejected, "the NativeList indexer getter throws IndexOutOfRangeException past Size");

var setterStub = false;
try { raw[0] = 1; } catch (NotImplementedException) { setterStub = true; }
Check(setterStub, "the NativeList indexer setter throws NotImplementedException");

raw.Dispose();
Console.WriteLine($"Dispose(): size={raw.Size.Bytes} capacity={raw.Capacity.Bytes} isNull={raw.IsNull()}");
Check(raw.IsNull() && (int)raw.Size.Bytes == 0 && (int)raw.Capacity.Bytes == 0, "Dispose frees the block and resets Size and Capacity");

var freedTwice = true;
try { raw.Dispose(); raw.Free(); } catch (Exception) { freedTwice = false; }
Check(freedTwice, "Dispose and Free tolerate a second call");

// ---------------------------------------------------------------------------
// INativeList: the explicit members of the untyped list
// ---------------------------------------------------------------------------
Console.WriteLine("== INativeList members ==");

using var ifaceProbe = new NativeList(ByteSize.Of(8));
ifaceProbe.Add<int>(1);
INativeList ifaceView = ifaceProbe;
Console.WriteLine($"INativeList.Count={ifaceView.Count.Value} INativeList.Capacity={ifaceView.Capacity.Value} actual capacity=8");
Check(ifaceView.Count.Value == 4, "INativeList.Count reports the size in bytes");
Check(ifaceView.Capacity.Value == 4, "INativeList.Capacity reports the size in bytes, not the byte capacity");

// ---------------------------------------------------------------------------
// NativeList<T>: typed list measured in elements
// ---------------------------------------------------------------------------
Console.WriteLine("== NativeList<T> ==");

using var typed = new NativeList<int>(ElementCount.Of(2));
Console.WriteLine($"new NativeList<int>(2): count={typed.Count.Value} capacity={typed.Capacity.Value} stride={typed.Stride.Bytes} isEmpty={typed.IsEmpty}");
Check(typed.Count.Value == 0 && typed.Capacity.Value == 2, "the typed constructor takes an element capacity");
Check((int)typed.Stride.Bytes == 4, "Stride is sizeof(T)");

typed.Add(1);
typed.Add(2);
Console.WriteLine($"two Adds: count={typed.Count.Value} capacity={typed.Capacity.Value}");
Check(typed.Count.Value == 2 && typed.Capacity.Value == 2, "two Adds fill the two-element capacity");

typed.Add(3);
Console.WriteLine($"third Add: count={typed.Count.Value} capacity={typed.Capacity.Value}");
Check(typed.Capacity.Value == 4, "a full typed list doubles its capacity in elements");

Check(typed[0] == 1 && typed[^1] == 3, "the ref indexer accepts Index values, including from the end");

typed.Insert(ElementCount.Of(1), 9);
Console.WriteLine($"Insert(1, 9): count={typed.Count.Value} [{string.Join(", ", typed.AsSpan().ToArray())}]");
Check(typed.AsSpan().ToArray() is [1, 9, 2, 3], "Insert shifts later elements up");

typed.RemoveAt(ElementCount.Of(0));
Console.WriteLine($"RemoveAt(0): count={typed.Count.Value} [{string.Join(", ", typed.AsSpan().ToArray())}]");
Check(typed.AsSpan().ToArray() is [9, 2, 3], "RemoveAt shifts later elements down");

typed.AddRange(new ReadOnlySpan<int>([4, 5]));
Console.WriteLine($"AddRange([4, 5]): count={typed.Count.Value} capacity={typed.Capacity.Value}");
Check(typed.Count.Value == 5 && typed.Capacity.Value == 8, "AddRange appends and grows the capacity");

Console.WriteLine($"Slice(1, 2)=[{string.Join(", ", typed.Slice(ElementCount.Of(1), ElementCount.Of(2)).ToArray())}] Slice(3)=[{string.Join(", ", typed.Slice(ElementCount.Of(3)).ToArray())}] [1..3]=[{string.Join(", ", typed[1..3].ToArray())}]");
Check(typed.Slice(ElementCount.Of(1), ElementCount.Of(2)).ToArray() is [2, 3], "Slice(ElementCount, ElementCount) returns a span view");
Check(typed.Slice(ElementCount.Of(3)).ToArray() is [4, 5], "Slice(ElementCount) returns the tail as a span view");
Check(typed[1..3].ToArray() is [2, 3], "the Range indexer returns a span view");

var sum = 0;
foreach (var value in typed)
    sum += value;
Console.WriteLine($"foreach sum={sum}");
Check(sum == 23, "foreach visits every element in order");

var enumerator = new NativeListEnumerator<int>(typed);
var seen = new List<int>();
while (enumerator.MoveNext())
    seen.Add(enumerator.Current);
Console.WriteLine($"NativeListEnumerator<T>: [{string.Join(", ", seen)}]");
Check(seen is [9, 2, 3, 4, 5], "NativeListEnumerator<T> walks the list from the first element");
enumerator.Reset();
Check(enumerator.MoveNext() && enumerator.Current == 9, "Reset rewinds the enumerator");

var iterator = typed.GetEnumerator();
Console.WriteLine($"GetEnumerator(): runtimeTypeIsStruct={iterator.GetType().IsValueType}");
Check(iterator is not NativeListEnumerator<int>, "GetEnumerator returns a compiler-generated iterator, not NativeListEnumerator<T>");
Check(typeof(NativeListEnumerator<int>).IsValueType, "NativeListEnumerator<T> is a struct that callers construct directly");
iterator.Dispose();

var nativeView = typed.AsNativeSpan();
Console.WriteLine($"AsNativeSpan(): length={nativeView.Length.Value} stride={nativeView.Stride.Bytes} bytes={nativeView.ByteSize.Bytes}");
Check(nativeView.Length.Value == 5 && (int)nativeView.Stride.Bytes == 4 && (int)nativeView.ByteSize.Bytes == 20, "AsNativeSpan exposes count, stride and total bytes");

typed.TrimExcess();
Console.WriteLine($"TrimExcess(): count={typed.Count.Value} capacity={typed.Capacity.Value}");
Check(typed.Capacity.Value == 5, "TrimExcess sets the capacity to the element count");

typed.Count = ElementCount.Of(2);
Check(typed.AsSpan().Length == 2, "the Count setter truncates the list");

using var emptyTyped = new NativeList<int>();
Console.WriteLine($"new NativeList<int>(): count={emptyTyped.Count.Value} capacity={emptyTyped.Capacity.Value} isNull={emptyTyped.IsNull()}");
Check(emptyTyped.IsNull() && emptyTyped.Count.Value == 0 && emptyTyped.Capacity.Value == 0, "the default typed constructor allocates nothing");
var pinRejected = false;
try { emptyTyped.GetPinnableReference(); } catch (IndexOutOfRangeException) { pinRejected = true; }
Check(pinRejected, "GetPinnableReference on an empty list throws IndexOutOfRangeException");

typed.Dispose();
Check(typed.IsNull(), "NativeList<T>.Dispose frees the block");

// ---------------------------------------------------------------------------
// NativeStrideList: elements measured in bytes of stride
// ---------------------------------------------------------------------------
Console.WriteLine("== NativeStrideList (stride 12) ==");

using var strided = new NativeStrideList(ByteSize.Of<Vec3>(), ElementCount.Of(2));
Console.WriteLine($"new NativeStrideList(12, 2): stride={strided.Stride.Bytes} count={strided.Count.Value} capacity={strided.Capacity.Value}");
Check((int)strided.Stride.Bytes == 12, "the constructor records the stride");
Check(strided.Count.Value == 0 && strided.Capacity.Value == 2, "capacity is counted in strides");

strided.Add(new Vec3(1, 0, 0));
strided.Add(new Vec3(2, 0, 0));
Console.WriteLine($"two Adds: count={strided.Count.Value} capacity={strided.Capacity.Value}");
Check(strided.Count.Value == 2 && strided.Capacity.Value == 2, "Add<T> appends one stride at a time");

strided.AddRange(new ReadOnlySpan<Vec3>([new Vec3(3, 0, 0), new Vec3(4, 0, 0)]));
Console.WriteLine($"AddRange(Vec3[2]): count={strided.Count.Value} capacity={strided.Capacity.Value}");
Check(strided.Count.Value == 4, "AddRange appends two strides");
Check(strided.Capacity.Value == 4, "AddRange doubles the 24-byte capacity to 48 bytes, which is 4 elements");
Check(strided.AsSpan<Vec3>().Length == 4, "AsSpan<Vec3>() returns one span entry per stride");

strided.Insert(ElementCount.Of(1), new Vec3(9, 0, 0));
Console.WriteLine($"Insert(1, Vec3(9,0,0)): count={strided.Count.Value} capacity={strided.Capacity.Value} values=[{string.Join(", ", ElementXs(strided.AsSpan<Vec3>()))}]");
Check(strided.Count.Value == 5, "Insert adds one stride");
Check(strided.Capacity.Value == 4, "the reallocating Insert path leaves Capacity below Count");
Check(ElementXs(strided.AsSpan<Vec3>()) is [1, 9, 2, 3, 4], "Insert shifts later elements up");

strided.RemoveAt<Vec3>(ElementCount.Of(0));
Console.WriteLine($"RemoveAt<Vec3>(0): count={strided.Count.Value} values=[{string.Join(", ", ElementXs(strided.AsSpan<Vec3>()))}]");
Check(strided.Count.Value == 4 && ElementXs(strided.AsSpan<Vec3>()) is [9, 2, 3, 4], "RemoveAt<Vec3> shifts later elements down");

var strideRejected = false;
var strideMessage = string.Empty;
try { strided.Add(5); } catch (ArgumentException e) { strideRejected = true; strideMessage = e.Message; }
Console.WriteLine($"Add<int> on a 12-byte stride: {strideMessage}");
Check(strideRejected, "Add<T> rejects a type whose size is not the list stride");

var byteRangeRejected = false;
var byteRangeMessage = string.Empty;
try { strided.AddRange(new ReadOnlySpan<byte>([1, 2, 3, 4])); } catch (ArgumentException e) { byteRangeRejected = true; byteRangeMessage = e.Message; }
Console.WriteLine($"AddRange(byte[4]) on a 12-byte stride: {byteRangeMessage}");
Check(byteRangeRejected, "AddRange(ReadOnlySpan<byte>) rejects a length that is not a multiple of the stride");

strided.Count = ElementCount.Of(6);
Console.WriteLine($"Count=6: count={strided.Count.Value} capacity={strided.Capacity.Value} values=[{string.Join(", ", ElementXs(strided.AsSpan<Vec3>()))}]");
Check(strided.Count.Value == 6 && strided.Capacity.Value == 8, "the Count setter grows the count and the capacity");
Check(strided.AsSpan<Vec3>()[5].X == 0 && strided.AsSpan<Vec3>()[1].X == 2, "the Count setter zero-fills the new elements");

Console.WriteLine($"AsSpan<int>() on the 12-byte stride list: length={strided.AsSpan<int>().Length}");
Check(strided.AsSpan<int>().Length == 18, "NativeStrideList.AsSpan<T> retypes the bytes and does not check the stride");

using var fromSpan = NativeStrideList.FromSpan<Vec3>(new ReadOnlySpan<Vec3>([new Vec3(5, 0, 0), new Vec3(6, 0, 0)]));
Console.WriteLine($"FromSpan(Vec3[2]): stride={fromSpan.Stride.Bytes} count={fromSpan.Count.Value} capacity={fromSpan.Capacity.Value}");
Check((int)fromSpan.Stride.Bytes == 12 && fromSpan.Count.Value == 2, "FromSpan infers the stride from the element type and copies the span");
Check(fromSpan.AsSpan<Vec3>()[1].X == 6, "FromSpan preserves the values");

// ---------------------------------------------------------------------------
// NativeStrideSpan: a raw span with a stride
// ---------------------------------------------------------------------------
Console.WriteLine("== NativeStrideSpan ==");

using var spanSource = NativeStrideList.FromSpan<Vec3>(new ReadOnlySpan<Vec3>([new Vec3(1, 0, 0), new Vec3(2, 0, 0), new Vec3(3, 0, 0)]));
var nativeSpan = spanSource.AsNativeSpan();
Console.WriteLine($"AsNativeSpan: length={nativeSpan.Length.Value} stride={nativeSpan.Stride.Bytes} bytes={nativeSpan.ByteSize.Bytes} isEmpty={nativeSpan.IsEmpty} isNull={nativeSpan.IsNull()}");
Check(nativeSpan.Length.Value == 3 && (int)nativeSpan.Stride.Bytes == 12 && (int)nativeSpan.ByteSize.Bytes == 36, "a stride span reports length, stride and total bytes");

var middle = nativeSpan.Slice(1, 2);
Console.WriteLine($"Slice(1, 2): length={middle.Length.Value} firstX={middle.AsSpan<Vec3>()[0].X}");
Check(middle.Length.Value == 2 && middle.AsSpan<Vec3>()[0].X == 2, "Slice offsets the pointer by whole strides");

Check(nativeSpan[0, 2].Length.Value == 2, "the two-argument indexer slices start to end");
Check(nativeSpan.WithStride(ByteSize.Of<int>()).Length.Value == 9, "WithStride reinterprets the same 36 bytes at a 4-byte stride");
Check(nativeSpan.AsSpan<Vec3>().Length == 3, "AsSpan<T> accepts a type whose size matches the stride");
Check(nativeSpan.AsSpan<byte>().Length == 36, "AsSpan<byte>() returns one entry per byte whatever the stride");

var strideSpanRejected = false;
try { _ = nativeSpan.AsSpan<double>(); } catch (InvalidOperationException) { strideSpanRejected = true; }
Check(strideSpanRejected, "AsSpan<T> rejects a type whose size does not match the stride");

unsafe
{
    var local = stackalloc Vec3[2];
    local[0] = new Vec3(7, 0, 0);
    local[1] = new Vec3(8, 0, 0);
    var fromStack = NativeStrideSpan.FromSpan(new Span<Vec3>(local, 2));
    Console.WriteLine($"FromSpan(Span<Vec3>): length={fromStack.Length.Value} stride={fromStack.Stride.Bytes} lastX={fromStack.AsSpan<Vec3>()[1].X}");
    Check(fromStack.Length.Value == 2 && fromStack.AsSpan<Vec3>()[1].X == 8, "FromSpan reads the stride from the element type");
}

// ---------------------------------------------------------------------------
// ScratchSpan<T>: stack buffer when it fits, ArrayPool otherwise
// ---------------------------------------------------------------------------
Console.WriteLine("== ScratchSpan<T> ==");

unsafe
{
    Span<int> stackBuffer = stackalloc int[8];

    using (var small = new ScratchSpan<int>(4, stackBuffer))
    {
        var onStack = Unsafe.AreSame(ref small.Span[0], ref stackBuffer[0]);
        for (var i = 0; i < small.Span.Length; i++)
            small.Span[i] = i * 10;
        Console.WriteLine($"ScratchSpan<int>(4, stackalloc[8]): length={small.Span.Length} onStack={onStack} values=[{string.Join(", ", small.Span.ToArray())}]");
        Check(small.Span.Length == 4, "a request that fits the stack buffer gets exactly the requested length");
        Check(onStack, "a request that fits the stack buffer is backed by that buffer");
    }

    var large = new ScratchSpan<int>(1024, stackBuffer);
    var largeSpan = large.Span;
    Console.WriteLine($"ScratchSpan<int>(1024, stackalloc[8]): length={largeSpan.Length} onStack={Unsafe.AreSame(ref largeSpan[0], ref stackBuffer[0])}");
    Check(largeSpan.Length == 1024, "a request larger than the stack buffer gets exactly the requested length");
    Check(!Unsafe.AreSame(ref largeSpan[0], ref stackBuffer[0]), "a large request is not backed by the stack buffer");
    largeSpan[0] = 111;
    largeSpan[^1] = 222;
    Check(largeSpan[0] == 111 && largeSpan[^1] == 222, "the rented span is writable across its whole length");
    large.Dispose();

    var probe = ArrayPool<int>.Shared.Rent(1024);
    var reused = Unsafe.AreSame(ref probe[0], ref largeSpan[0]);
    Console.WriteLine($"ArrayPool<int>.Shared.Rent(1024) after Dispose: sameArray={reused}");
    Check(reused, "Dispose returns the rented array to ArrayPool<int>.Shared");
    ArrayPool<int>.Shared.Return(probe);

    var outputForm = new ScratchSpan<int>(6, stackBuffer, out var outSpan);
    Span<int> converted = outputForm;
    Console.WriteLine($"ScratchSpan<int>(6, stackalloc[8], out span): outLength={outSpan.Length} convertedLength={converted.Length}");
    Check(outSpan.Length == 6 && converted.Length == 6, "the out-parameter form and the implicit conversion expose the same span");
    outputForm.Dispose();
}

// ---------------------------------------------------------------------------
// FreeListIndexPool: index reuse
// ---------------------------------------------------------------------------
Console.WriteLine("== FreeListIndexPool ==");

var pool = new FreeListIndexPool(4, true);
Console.WriteLine($"new FreeListIndexPool(4, true): capacity={pool.Capacity} allowResize={pool.AllowResize}");
Check(pool.Capacity == 4 && pool.AllowResize, "the constructor records the capacity and the resize policy");

var first = pool.Add();
var second = pool.Add();
Console.WriteLine($"Add() twice: [{first}, {second}] isEmpty(first)={pool.IsEmpty(first)}");
Check(first == 0 && second == 1, "Add hands out ascending indices");
Check(pool.IsEmpty(first), "IsEmpty reports true for a freshly handed-out index because its slot holds -1");

pool.Remove(first);
pool.Remove(second);
Console.WriteLine($"Remove({first}) then Remove({second}): slot[{second}]={pool[second]} isEmpty(second)={pool.IsEmpty(second)}");
Check(pool[second] == first, "Remove links the freed slot to the previous free-list head");
Check(!pool.IsEmpty(second), "IsEmpty reports false for a freed slot that links to another free index");

var reusedFirst = pool.Add();
var reusedSecond = pool.Add();
Console.WriteLine($"Add() after the Remove calls: [{reusedFirst}, {reusedSecond}]");
Check(reusedFirst == second && reusedSecond == first, "Add reuses freed indices last-in first-out");

pool.Clear();
Check(pool.Add() == 0, "Clear resets the pool and the next Add restarts at 0");

IFreeListIndexPool poolView = pool;
Check(poolView.Add() == 1, "IFreeListIndexPool exposes Add, IsEmpty, Remove, Clear and Capacity");

var fixedPool = new FreeListIndexPool(2, false);
Check(fixedPool.Add() == 0 && fixedPool.Add() == 1, "a non-growing pool hands out indices up to its capacity");
Check(!fixedPool.TryAdd(out var overflowIndex) && overflowIndex == -1, "TryAdd returns false and -1 when a non-growing pool is full");

var addThrew = false;
var addMessage = string.Empty;
try { fixedPool.Add(); } catch (Exception e) { addThrew = true; addMessage = e.Message; }
Console.WriteLine($"Add() on a full non-growing pool: {addMessage}");
Check(addThrew, "Add throws when a non-growing pool is full");

var capacityRejected = false;
try { fixedPool.Capacity = 1; } catch (ArgumentOutOfRangeException) { capacityRejected = true; }
Check(capacityRejected, "the Capacity setter rejects a value below the index count");

// ---------------------------------------------------------------------------
// Name<T> / Namespace<T>: pooled string identities
// ---------------------------------------------------------------------------
Console.WriteLine("== Name<T> and Namespace<T> ==");

var alpha1 = new Name<Widget>("alpha");
var alpha2 = new Name<Widget>("alpha");
Console.WriteLine($"two new Name<Widget>(\"alpha\"): equal={alpha1 == alpha2} sameString={ReferenceEquals(alpha1.Value, alpha2.Value)}");
Check(alpha1 == alpha2, "two Names with the same text resolve to the same pooled string");
Check(ReferenceEquals(alpha1.Value, alpha2.Value), "Name equality is reference equality on the pooled string");
Check(alpha1 == "alpha" && "alpha" == alpha1, "Name compares to a string by content");
Check(alpha1.ToString() == "alpha", "ToString returns the pooled string");

var ns = new Namespace<Widget>();
var beta1 = new Name<Widget>("beta", ns);
var beta2 = new Name<Widget>("beta", ns);
Console.WriteLine($"namespace names: beta1==beta2={beta1 == beta2} beta1==alpha1={beta1 == alpha1} containsBeta={ns.Contains("beta")} containsAlpha={ns.Contains("alpha")}");
Check(beta1 == beta2, "a custom namespace pools its own names");
Check(beta1 != alpha1, "names from different namespaces are not equal");
Check(ns.Contains("beta"), "Contains finds a name that was added to that namespace");
Check(!ns.Contains("alpha"), "Contains does not see names from the shared namespace");

var betaFound = ns.TryGet("beta", out var fromTryGet);
var sharedBeta = new Name<Widget>("beta");
Console.WriteLine($"TryGet(\"beta\"): found={betaFound} found==sharedBeta={fromTryGet == sharedBeta} found==beta1={fromTryGet == beta1}");
Check(betaFound, "TryGet finds a name that the pool contains");
Check(fromTryGet == sharedBeta, "TryGet builds its Name from the shared namespace, so it matches a shared name");
Check(fromTryGet != beta1, "TryGet does not return the instance stored in the queried namespace");

var implicitAlpha = (Name<Widget>)"alpha";
Check(implicitAlpha == alpha1, "the implicit conversion from string uses the shared namespace");
Check(default(Name<Widget>).Value is null, "a default Name has a null Value");
Check(default(Name<Widget>).ToString() is null, "a default Name returns null from ToString");

var toStringOverloads = 0;
foreach (var method in typeof(Name<Widget>).GetMethods())
    if (method.Name == "ToString" && method.GetParameters().Length == 0)
        toStringOverloads++;
Console.WriteLine($"typeof(Name<Widget>) parameterless ToString methods: {toStringOverloads}");
Check(toStringOverloads == 1, "the package exposes one parameterless ToString on Name<T>");

Console.WriteLine("all collections checks passed");

static int[] ElementXs(ReadOnlySpan<Vec3> span)
{
    var values = new int[span.Length];
    for (var i = 0; i < span.Length; i++)
        values[i] = (int)span[i].X;
    return values;
}

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException($"check failed: {message}");
    Console.WriteLine($"  ok: {message}");
}

struct Vec3
{
    public float X;
    public float Y;
    public float Z;

    public Vec3(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
    }
}

sealed class Widget
{
}

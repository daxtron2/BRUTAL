# Collections

**Subsystem:** `collections`
**Libraries:** `Brutal.Collections` (`Brutal.Collections`, `Brutal.Collections.Experimental`)
**Sample:** [`samples/Docs/DocsCollections.cs`](../../samples/Docs/DocsCollections.cs) pinned to `Ahwoo.Brutal.Collections@2026.10.2`

**Package differences:** Pinned `Ahwoo.Brutal.Collections@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Collections@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

`Brutal.Collections` stores growable lists in unmanaged memory. A list holds a `Ptr` and a byte count. The caller frees the block with `Free` or `Dispose`. **Verified** (`Brutal.Collections/NativeList/NativeList.cs`, `NativeList.Ptr`, `NativeList.Free`).

Three wrappers work on the same byte buffer. `NativeList` counts in bytes and takes any unmanaged element type per call. `NativeStrideList` adds a fixed element stride and counts in strides. `NativeList<T>` fixes the element type and counts in elements. **Verified** (`NativeList.cs`, `NativeList._byteSize`, `NativeStrideList.cs`, `NativeStrideList.Stride` and `_nativeList`, `NativeListOfT.cs`, `NativeList<TValueType>._nativeList`).

`NativeStrideSpan` is a `ref struct` view of a pointer with a length and a stride. It reads the same memory as any of the lists. **Verified** (`Brutal.Collections/Span/NativeStrideSpan.cs`, `NativeStrideSpan`, `NativeListOfT.cs`, `AsNativeSpan`).

The library also provides a scratch buffer that uses the stack when it fits and `ArrayPool<T>` otherwise. **Verified** (`Brutal.Collections/Span/ScratchSpan.cs`, `ScratchSpan<T>` constructor).

Two small identity helpers sit in the same library. `FreeListIndexPool` hands out and recycles integer indices. `Name<T>` and `Namespace<T>` give one string instance per distinct identifier. **Verified** (`Brutal.Collections/FreeList.cs`, `FreeListIndexPool`, `Brutal.Collections/Name/Name.cs`, `Name<T>`, `Brutal.Collections/Name/Namespace.cs`, `Namespace<T>`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `NativeList` | `Brutal.Collections` | Untyped list measured in bytes. Every other list stores its data in one of these. | **Verified** (`NativeList.cs`, `NativeList`) |
| `INativeList` | `Brutal.Collections` | Contract for a disposable list with `Count`, `Capacity`, `Clear`, `TrimExcess`, `EnsureCapacity` and `Free`. | **Verified** (`Brutal.Collections/NativeList/INativeList.cs`, `INativeList`) |
| `INativeList<T>` | `Brutal.Collections` | Typed contract with a `ref` indexer, `Add`, `AddRange`, `Insert` and `RemoveAt`. | **Verified** (`INativeList.cs`, `INativeList<T>`) |
| `NativeList<TValueType>` | `Brutal.Collections` | Typed list measured in elements, with span, slice and enumerator support. | **Verified** (`NativeListOfT.cs`, `NativeList<TValueType>`) |
| `NativeListEnumerator<T>` | `Brutal.Collections` | Struct enumerator over a `NativeList<T>`. | **Verified** (`Brutal.Collections/NativeList/NativeListEnumerator.cs`, `NativeListEnumerator<T>`) |
| `NativeStrideList` | `Brutal.Collections` | List with a fixed stride, measured in strides. | **Verified** (`NativeStrideList.cs`, `NativeStrideList`) |
| `NativeStrideSpan` | `Brutal.Collections` | `ref struct` view over a pointer, a length and a stride. | **Verified** (`NativeStrideSpan.cs`, `NativeStrideSpan`) |
| `ScratchSpan<T>` | `Brutal.Collections.Experimental` | Stack-or-pool buffer of an exact requested length. | **Verified** (`ScratchSpan.cs`, `ScratchSpan<T>`) |
| `IFreeListIndexPool` | `Brutal.Collections` | Contract for an index allocator. | **Verified** (`FreeList.cs`, `IFreeListIndexPool`) |
| `FreeListIndexPool` | `Brutal.Collections` | Index allocator backed by a `List<int>` and a free-list chain. | **Verified** (`FreeList.cs`, `FreeListIndexPool`) |
| `Name<T>` | `Brutal.Collections` | Unique identifier held as a pooled `string`. | **Verified** (`Name.cs`, `Name<T>`) |
| `Namespace<T>` | `Brutal.Collections` | Pool of identifiers for one type parameter. | **Verified** (`Namespace.cs`, `Namespace<T>`) |

## Lifecycle

1. Construct with a capacity. A zero capacity allocates nothing. A non-zero capacity allocates that many bytes for `NativeList`, or that many strides for `NativeStrideList` and `NativeList<T>`. **Verified** (`NativeList.cs`, `NativeList(ByteSize)` and `Capacity` setter, `NativeStrideList.cs`, `NativeStrideList(ByteSize, ElementCount)`, `samples/Docs/DocsCollections.cs` printed `isNull=False capacity=4` for `new NativeList(ByteSize.Of(4))` and `isNull=True count=0 capacity=0` for `new NativeList<int>()`).
2. Fill the list with `Add`, `AddRange`, `Insert`, or by assigning `Size`, `Count` or `Capacity`. Growing a `Size` or `Count` zero-fills the new bytes. **Verified** (`NativeList.cs`, `Size` setter calls `Mem.Fill`, `samples/Docs/DocsCollections.cs` set `Count=6` on a stride list and read `values=[9, 2, 3, 4, 0, 0]`).
3. Read the memory through `AsSpan<T>`, `AsSpan()` on the typed list, `Slice`, the `Range` indexer, or `AsNativeSpan`. **Verified** (`NativeList.cs`, `AsSpan<T>`, `NativeListOfT.cs`, `Slice` and `this[Range]`, `samples/Docs/DocsCollections.cs` printed `Slice(1, 2)=[2, 3] Slice(3)=[4, 5] [1..3]=[2, 3]`).
4. Shrink with `RemoveAt`, `Clear` or `TrimExcess`. `Clear` keeps the capacity. `TrimExcess` reallocates to the current size. **Verified** (`NativeList.cs`, `RemoveAt`, `Clear`, `TrimExcess`, `samples/Docs/DocsCollections.cs` printed `TrimExcess(): size=22 capacity=22`).
5. Release with `Dispose` or `Free`. Both tolerate a second call, and `NativeList` also frees from its finalizer. **Verified** (`NativeList.cs`, `Free`, `Dispose`, `~NativeList()`, `samples/Docs/DocsCollections.cs` called `Dispose` and `Free` after a `Dispose` and printed `Dispose and Free tolerate a second call`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| `core` | `Ptr`, `ByteSize`, `ElementCount`, `ISpanLike`, `ISpanLike<T>` and the `[Fixed]` attribute come from `Brutal.Core`. The [core](core.md) page documents those types; this page names them without restating them. | **Verified** (`NativeList.cs`, `using Brutal.Pointers;`, `using Brutal.Attributes;`, `INativeList : ISpanLike`, `Brutal.Core/Pointers/Ptr.cs`, `Ptr`, `Brutal.Core/Types/ByteSize.cs`, `ByteSize`, `Brutal.Core/Types/ElementCount.cs`, `ElementCount`, `Brutal.Core/Interfaces/ISpanLike.cs`, `ISpanLike`, `Brutal.Core/Attributes.cs`, `FixedAttribute`) |
| `memory` | `Mem.Alloc`, `Mem.Copy`, `Mem.Fill` and `Mem.Free` move and release the bytes. See [`docs/concepts/memory.md`](memory.md) and [`docs/api/memory.md`](../api/memory.md). | **Verified** (`NativeList.cs`, `_Reallocate` and `Free`, `Brutal.Memory/Mem.cs`, `Mem.Alloc`, `Mem.Copy`, `Mem.Fill`, `Mem.Free`) |
| `core` pointer extensions | `NativeStrideSpan.FromSpan` and `NativeList` obtain addresses from spans with `AsPointer`. | **Verified** (`NativeStrideSpan.cs`, `FromSpan` calls `span.AsPointer()`, `Brutal.Core/Pointers/PointerExtensions.cs`, `AsPointer`) |
| `CommunityToolkit.HighPerformance` | `NativeList.AsSpan<T>` retypes a byte span with `MemoryExtensions.Cast`. `Namespace<T>` pools strings with `StringPool`. | **Verified** (`NativeList.cs`, `Ptr.AsSpan<byte>(...).Cast<byte, T>()`, `using CommunityToolkit.HighPerformance;`, `Namespace.cs`, `private readonly StringPool _pool`) |

No other BRUTAL library is referenced. **Verified** (the `using` directives across `Brutal.Collections/` name only `Brutal.Attributes`, `Brutal.Memory`, `Brutal.Pointers`, `Brutal.Pointers.Extensions` and `CommunityToolkit.HighPerformance`).

## Related pages

- [core](../concepts/core.md)
- [`docs/concepts/memory.md`](memory.md) — `Mem` allocation and `PtrOwner<T>`.
- [`docs/api/memory.md`](../api/memory.md) — `Mem` and `PtrOwner<T>` members.

## Constraints and gotchas

- `NativeList.this[int]` has a working getter and a setter that throws `NotImplementedException`. **Verified** (`NativeList.cs`, indexer `set => throw new NotImplementedException();`, `samples/Docs/DocsCollections.cs` caught `NotImplementedException` from `raw[0] = 1`).
- The `NativeList` indexer counts bytes and rejects an index equal to `Size`. **Verified** (`NativeList.cs`, getter tests `index >= (int)Size.Bytes`, `samples/Docs/DocsCollections.cs` caught `IndexOutOfRangeException` from `raw[22]` on a 22-byte list).
- `NativeList.Add<T>` does not check the element type against the bytes already stored. It writes one `sizeof(T)` block at the end. **Verified** (`NativeList.cs`, `Add<T>` writes `Ptr.Offset(offset).Cast<T>().Value` with no stride check).
- `NativeList.AsSpan<T>` divides `Size` by `sizeof(T)` and truncates. Three bytes read back as an `int` span of length 0. **Verified** (`NativeList.cs`, `AsSpan<T>`, `samples/Docs/DocsCollections.cs` printed `AsSpan<int>() over 3 bytes: length=0`).
- `NativeList.Insert(ByteSize, byte)` writes the byte and shifts the tail but never increases `Size`. The next `Add` writes over the inserted byte. **Verified** (`NativeList.cs`, `Insert(ByteSize, byte)` has no `_byteSize` update, `samples/Docs/DocsCollections.cs` printed `Insert(0, 0xAA): size=0` and then read `0xBB` at index 0).
- The `Insert<T>` path that reallocates replaces `Ptr` without updating the byte capacity. `Capacity` then reports less than `Size` until the next grow. **Verified** (`NativeList.cs`, `Insert<T>` else branch assigns `Ptr = newPtr` and skips `_byteCapacity`, `samples/Docs/DocsCollections.cs` printed `Insert<int>(4, 13) past capacity: size=20 capacity=16`).
- `INativeList.Count` and `INativeList.Capacity` on a `NativeList` both read and write the byte size. `Capacity` does not report the byte capacity. **Verified** (`NativeList.cs`, both explicit properties use `_byteSize` and assign `Size`, `samples/Docs/DocsCollections.cs` printed `INativeList.Count=4 INativeList.Capacity=4 actual capacity=8`).
- `RemoveAt(ByteSize)` removes one byte. It does not clear the vacated bytes. **Verified** (`NativeList.cs`, `RemoveAt(ByteSize)` calls `RemoveAt(index, ByteSize.One)`, which copies down and adjusts `_byteSize` only, `samples/Docs/DocsCollections.cs` printed `byte list RemoveAt(1): size=3 capacity=4 span<byte>=[10, 30, 40]`).
- The `NativeList.Capacity` setter throws `ArgumentOutOfRangeException` when the new value is below `Size`. **Verified** (`NativeList.cs`, `Capacity` setter).
- `NativeStrideList.Add<T>`, `AddRange<T>`, `Insert<T>` and `RemoveAt<T>` reject a type whose size differs from `Stride`. `AddRange(ReadOnlySpan<byte>)` rejects a length that is not a multiple of `Stride`. **Verified** (`NativeStrideList.cs`, `CheckStride` and the byte-range check, `samples/Docs/DocsCollections.cs` printed `NativeStrideList expected stride: 12 B, but got: 4 B` and `Items length must be a multiple of stride (Parameter 'items')`).
- `NativeStrideList.AsSpan<T>` does not check the stride. A 72-byte list with stride 12 exposes 18 `int` entries. **Verified** (`NativeStrideList.cs`, `AsSpan<T>` forwards to `_nativeList.AsSpan<T>()`, `samples/Docs/DocsCollections.cs` printed `AsSpan<int>() on the 12-byte stride list: length=18`).
- `NativeStrideList` uses the reallocating `Insert<T>` path too, so `Capacity` can report fewer entries than `Count`. **Verified** (`NativeStrideList.cs`, `Insert<T>` calls `_nativeList.Insert`, `samples/Docs/DocsCollections.cs` printed `Insert(1, Vec3(9,0,0)): count=5 capacity=4`).
- `NativeStrideSpan.AsSpan<T>` accepts any `T` when `T` is `byte`. Otherwise `sizeof(T)` must equal `Stride`, and a mismatch throws `InvalidOperationException`. **Verified** (`NativeStrideSpan.cs`, `AsSpan<T>`, `samples/Docs/DocsCollections.cs` caught `InvalidOperationException` from `nativeSpan.AsSpan<double>()` on a 12-byte stride).
- `NativeStrideSpan.WithStride` throws `ArgumentOutOfRangeException` for a stride of zero or less. **Verified** (`NativeStrideSpan.cs`, `WithStride`).
- `NativeStrideSpan.this[Range]` reads `Index.Value` on both ends, so it handles absolute offsets only. **Verified** (`NativeStrideSpan.cs`, `this[Range]` calls `Slice(start.Start.Value, start.End.Value - start.Start.Value)`).
- `NativeStrideSpan.FromSpan` takes the address of a managed span without pinning. The span must stay reachable and must not move while the stride span is used. **Verified** (`NativeStrideSpan.cs`, `FromSpan` calls `span.AsPointer()` and stores the result).
- `ScratchSpan<T>.Span` always has exactly the requested length. A request that fits the given stack buffer is backed by that buffer, and a larger request rents from `ArrayPool<T>.Shared`. **Verified** (`ScratchSpan.cs`, constructor, `samples/Docs/DocsCollections.cs` printed `length=4 onStack=True` and `length=1024 onStack=False`).
- `ScratchSpan<T>.Dispose` returns a rented array to `ArrayPool<T>.Shared` and does nothing for the stack case. It holds no flag against a second call. **Verified** (`ScratchSpan.cs`, `Dispose` tests `_rented != null` only, `samples/Docs/DocsCollections.cs` saw the same array returned by `ArrayPool<int>.Shared.Rent(1024)` after `Dispose`).
- `FreeListIndexPool.IsEmpty(int)` returns `true` for a slot that was just handed out, because `Add` writes `-1` into it. The name is inverted relative to the check. **Verified** (`FreeList.cs`, `OCCUPIED = -1`, `Add`/`TryAdd` write `OCCUPIED`, `IsEmpty` tests `== OCCUPIED`, `samples/Docs/DocsCollections.cs` printed `Add() twice: [0, 1] isEmpty(first)=True`).
- `FreeListIndexPool.Capacity` is the capacity of the backing `List<int>`, not the number of live indices. **Verified** (`FreeList.cs`, `Capacity` get returns `_list.Capacity`, `samples/Docs/DocsCollections.cs` printed `new FreeListIndexPool(4, true): capacity=4` before any `Add`).
- `FreeListIndexPool.Remove` does not check whether an index is already free. It writes the current head into the slot and makes the index the new head. **Verified** (`FreeList.cs`, `Remove`).
- `FreeListIndexPool.Add` throws a plain `Exception` when the pool cannot grow. `TryAdd` reports the same condition with `false` and an index of `-1`. **Verified** (`FreeList.cs`, `Add`, `TryAdd`, `samples/Docs/DocsCollections.cs` printed `FreeListIndexPool is full, and is not allowed to grow`).
- `Name<T>` equality is reference equality on the pooled string, so the same text is equal only inside one pool. **Verified** (`Name.cs`, `Equals` calls `ReferenceEquals`, `samples/Docs/DocsCollections.cs` printed `beta1==beta2=True` for two names from one pool and `found==beta1=False` for the same text from two pools).
- `Namespace<T>.TryGet` builds its result with the shared namespace, not with the pool that was queried. The result does not equal the `Name<T>` created in that pool. **Verified** (`Namespace.cs`, `TryGet` calls `new Name<T>(key)`, `samples/Docs/DocsCollections.cs` printed `found==sharedBeta=True found==beta1=False`).
- `Name<T>.GetHashCode` hashes the string reference, so equal text from different pools hashes differently. **Verified** (`Name.cs`, `GetHashCode` calls `RuntimeHelpers.GetHashCode(Value)`).
- A default `Name<T>` has a null `Value` and returns null from `ToString`. **Verified** (`Name.cs`, `Value` field and `ToString`, `samples/Docs/DocsCollections.cs` printed the two checks `a default Name has a null Value` and `a default Name returns null from ToString`).
- `NativeList` and `NativeList<T>` free their block from their finalizers. **Verified** (`NativeList.cs`, `~NativeList()` calls `Free`, `NativeListOfT.cs`, `~NativeList()` calls `Dispose`).
- `NativeStrideList`'s finalizer calls `Dispose(false)`, and that method returns before freeing. A stride list dropped without `Dispose` keeps its block until the inner `NativeList` is finalized. **Verified** (`NativeStrideList.cs`, `~NativeStrideList()` and `Dispose(bool)`, `NativeList.cs`, `~NativeList()` calls `Free`).
- `foreach` over `NativeList<T>` enumerates through a compiler-generated iterator object, not `NativeListEnumerator<T>`. The struct is used only when constructed directly. **Verified** (`NativeListOfT.cs`, `GetEnumerator` returns `IEnumerator<TValueType>` from a `yield return` body, `samples/Docs/DocsCollections.cs` printed `GetEnumerator(): runtimeTypeIsStruct=False`).
- Only `Namespace<T>` synchronizes its members. Every list and the index pool leave concurrent use to the caller. **Verified** (`Namespace.cs`, `private readonly Lock _lock` in `GetOrAdd`, `TryGet`, `Contains`, no lock or interlocked call in `NativeList.cs`, `NativeStrideList.cs` or `FreeList.cs`).
- `NativeStrideList` cannot be default constructed, and its only public constructor requires a stride of at least one byte. **Verified** (`NativeStrideList.cs`, private parameterless constructor throws `InvalidOperationException`, public constructor throws `ArgumentOutOfRangeException` for `stride < 1`).

## Minimal example

```csharp
using var typed = new NativeList<int>(ElementCount.Of(2));
typed.Add(1);
typed.Add(2);
typed.Add(3);
typed.Insert(ElementCount.Of(1), 9);
typed.RemoveAt(ElementCount.Of(0));
typed.AddRange(new ReadOnlySpan<int>([4, 5]));
var sum = 0;
foreach (var value in typed)
    sum += value;
```

The sample continues with `Slice`, the `Range` indexer, `NativeListEnumerator<T>`, `AsNativeSpan`, `TrimExcess` and the `Count` setter. It printed `count=5 capacity=8`, `Slice(1, 2)=[2, 3]` and `foreach sum=23`. The full file also covers the untyped list, stride spans, scratch buffers, the index pool and name pooling: [`samples/Docs/DocsCollections.cs`](../../samples/Docs/DocsCollections.cs). It built with `dotnet build samples/Docs/DocsCollections.cs` and ran with `dotnet run samples/Docs/DocsCollections.cs`. **Verified** (run output ended with `all collections checks passed` and exit code 0).

## Inferences

None.

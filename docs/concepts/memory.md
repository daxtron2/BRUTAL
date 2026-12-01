# Memory

**Subsystem:** `memory`
**Libraries:** `Brutal.Memory` (`Brutal.Memory`)
**Sample:** [`samples/Docs/DocsMemory.cs`](../../samples/Docs/DocsMemory.cs) pinned to `Ahwoo.Brutal.Memory@2026.10.2`

**Package differences:** Pinned `Ahwoo.Brutal.Memory@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Memory@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

`Brutal.Memory` allocates, copies, resizes and frees unmanaged memory. **Verified** (`Brutal.Memory/Mem.cs`, `Mem.Alloc`, `Mem.Copy`, `Mem.Realloc`, `Mem.Free`).

`Mem` is a static class that forwards each operation to `System.Runtime.InteropServices.NativeMemory`. It adds typed overloads that take `ByteSize`, `ElementCount` and `Ptr<T>` in place of raw counts. **Verified** (`Brutal.Memory/Mem.cs`, `Mem`, `Mem.Alloc(ByteSize)`, `Mem.Alloc(ElementCount, ByteSize)` both return `NativeMemory.Alloc`).

`PtrOwner<T>` wraps one `Ptr<T>` and frees that block in `Dispose()` and in a finalizer. It also hands out the elements through `Value`, an indexer and `AsSpan`. **Verified** (`Brutal.Memory/PtrOwner.cs`, `PtrOwner<TValueType>`, `Dispose`, the `~PtrOwner()` finalizer).

The library also defines two size contracts. `ISize` reports one `int` size. `ISize2D` reports a width and a height. **Verified** (`Brutal.Memory/Partition/IPartitioner.cs`, `ISize`, `ISize2D`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Mem` | `Brutal.Memory` | Static allocation, zeroed allocation, copy, fill, clear, reallocate and free. | **Verified** (`Mem.cs`, `Mem`) |
| `PtrOwner<TValueType>` | `Brutal.Memory` | Owning `Ptr<T>` that frees on `Dispose` or finalization, with transfer operations `Swap`, `Release` and `Reset`. | **Verified** (`PtrOwner.cs`, `PtrOwner<TValueType>`) |
| `ISize` | `Brutal.Memory` | Read-only `int Size` contract for a sized object. | **Verified** (`Partition/IPartitioner.cs`, `ISize`) |
| `ISize2D` | `Brutal.Memory` | Read-only `int Width` and `int Height` contract. | **Verified** (`Partition/IPartitioner.cs`, `ISize2D`) |

## Lifecycle

1. Allocate. `Mem.Alloc(ByteSize)` returns an untyped `Ptr`. `Mem.Alloc<T>()` returns `Ptr<T>`. `Mem.Alloc<T>(ElementCount)` returns `Span<T>`. `Mem.AllocZeroed` has the same four overloads and leaves the block zeroed. **Verified** (`Mem.cs`, `Mem.Alloc`, `Mem.AllocZeroed`, `Mem.Alloc<T>`, `samples/Docs/DocsMemory.cs` printed `bytes=4` for `Alloc<int>()` and `allZero=True` for `AllocZeroed<long>(4)`).
2. Or wrap a value directly. `Mem.AllocAndCopy(T)` returns a `Ptr<T>` holding a copy of the value. `Mem.AllocAndCopy(ReadOnlySpan<T>)` returns a `Span<T>` holding a copy of the elements. **Verified** (`Mem.cs`, `Mem.AllocAndCopy`, `samples/Docs/DocsMemory.cs` read back `1234`).
3. Use the block. `Ptr<T>.Value`, `Ptr<T>[index]` and `AsSpan(length)` read and write elements. `Mem.Fill`, `Mem.Clear` and `Mem.Copy` work on byte counts or element counts. **Verified** (`Mem.cs`, `Mem.Fill`, `Mem.Clear`, `Mem.Copy`, `samples/Docs/DocsMemory.cs` printed destination byte `0xAB` after fill and copy, then `0x00` after clear).
4. Resize. `Mem.Realloc(Ptr, ByteSize)` takes a byte count. `Mem.Realloc<T>(Ptr<T>, ElementCount)` takes an element count. Both return the pointer to the resized block. **Verified** (`Mem.cs`, `Mem.Realloc`, `samples/Docs/DocsMemory.cs` grew 4 bytes to 8 and kept bytes `1,2,3,4`).
5. Free. `Mem.Free(Ptr)` takes the untyped pointer. `Mem.Free<T>(Span<T>)` takes a typed span and frees the block behind its first element. **Verified** (`Mem.cs`, `Mem.Free`, `Mem.Free<T>`).
6. Or let an owner free it. `new PtrOwner<T>(value)` allocates and copies. `new PtrOwner<T>(Ptr<T>)` adopts a pointer that is already allocated. `Dispose()` frees the block and writes a null `Ptr`, and the finalizer frees a block that was never disposed. **Verified** (`PtrOwner.cs`, both constructors, `Dispose`, `~PtrOwner()`, `samples/Docs/DocsMemory.cs` printed `IsNullAfter=True` and collected an undisposed owner after finalization).
7. Transfer ownership with `Swap`, `Release` or `Reset`. `Swap` installs a new pointer and returns the old one. `Release` returns the pointer and leaves the owner null. `Reset` adopts a new pointer. **Verified** (`PtrOwner.cs`, `Swap`, `Release`, `Reset`, `samples/Docs/DocsMemory.cs` printed `sameAddress=True` after `Reset`).

## Interactions

The library depends on `core` for the pointer and count types. `Ptr<T>`, `Ptr`, `ByteSize`, `ElementCount` and `INullable` are defined in `Brutal.Core`. **Verified** (`PtrOwner.cs`, `using Brutal.Pointers;` and the `INullable` base interface, `Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<TValueType>`, `Brutal.Core/Types/ByteSize.cs`, `ByteSize`, `Brutal.Core/Types/ElementCount.cs`, `ElementCount`, `Brutal.Core/Interfaces/INullable.cs`, `INullable`).

The [core](core.md) page documents those types. This page names them but does not restate them.

`Mem.Free<T>(Span<T>)` obtains the address through `Brutal.Pointers.Extensions.PointerExtensions.AsPointer`. **Verified** (`Mem.cs`, `Mem.Free<T>`, `Brutal.Core/Pointers/PointerExtensions.cs`, `AsPointer`).

`PtrOwner<T>.AsSpan` is marked `[Fixed]`, which comes from `Brutal.Attributes`. **Verified** (`PtrOwner.cs`, `AsSpan`).

No other BRUTAL library is referenced. **Verified** (`Mem.cs` and `PtrOwner.cs` import only `Brutal.Attributes`, `Brutal.Pointers` and `Brutal.Pointers.Extensions`).

## Constraints and gotchas

- `Mem.Free` does not change the pointer it is given. The wrapper stays non-null, so a later read is a use-after-free. **Verified** (`Mem.cs`, `Mem.Free`, `samples/Docs/DocsMemory.cs` printed `copied.IsNull()=False` after freeing).
- `PtrOwner<T>.Dispose` frees the block and then sets `Ptr` to null. A second `Dispose` frees null and does not throw. **Verified** (`PtrOwner.cs`, `Dispose`, `samples/Docs/DocsMemory.cs` ran two disposals).
- Reading `PtrOwner<T>.Value` after `Dispose` dereferences the null `Ptr`. **Verified** (`PtrOwner.cs`, `Value` returns `ref Ptr.Value`, `Dispose` writes a null `Ptr`).
- `PtrOwner<T>.Reset` does not free the pointer it replaces. Its comment says it frees the existing pointer, but the body calls `Release()` and discards the pointer that `Release` returns. **Verified** (`PtrOwner.cs`, `Reset` calls `Release(); Swap(newValue);`, and `Release` returns the old pointer without freeing it).
- `Swap` and `Release` return memory that the owner no longer tracks. The caller must free it. **Verified** (`PtrOwner.cs`, `Swap`, `Release`, `samples/Docs/DocsMemory.cs` frees both returned pointers).
- `Mem.Realloc` returns the resized pointer instead of updating the argument. The caller has to assign the result back. Pointers, spans and references taken before the call are not updated. **Verified** (`Mem.cs`, `Mem.Realloc`, `samples/Docs/DocsMemory.cs` assigned the result back to `buffer` before reading the new span).
- `Mem.Realloc` adds no zeroing of its own. It returns the `NativeMemory.Realloc` result and nothing else. **Verified** (`Mem.cs`, `Mem.Realloc`).
- `Mem.Alloc<T>(ElementCount)` and `Mem.AllocZeroed<T>(ElementCount)` return `Span<T>`, which does not own the block. Free it with `Mem.Free<T>` and pass the same span that was returned. **Verified** (`Mem.cs`, `Mem.Alloc<T>`, `Mem.Free<T>` uses `span.AsPointer()`).
- No `Mem` member and no `Ptr<T>` stores an element count or a block size. `Ptr<T>.AsSpan(n)` builds a span of `n` elements from the address alone, so it accepts a length larger than the block and does not check it. The caller keeps the count in step with the block. **Verified** (`Mem.cs` has no fields and every member takes the count as an argument, `Brutal.Core/Pointers/PtrOfT.cs`, `AsSpan` returns `new Span<TValueType>(Pointer, length)`, `samples/Docs/DocsMemory.cs` printed `four-byte block gave spans of length 4 and 8 with no exception`).
- `Mem.Copy(ReadOnlySpan<T>, Span<T>)` throws `ArgumentException` when the destination is shorter than the source. The other `Mem.Copy` overloads do not check lengths. **Verified** (`Mem.cs`, `Mem.Copy<T>(ReadOnlySpan<T>, Span<T>)`, `samples/Docs/DocsMemory.cs` printed `Destination span is not long enough to hold the source span.`).
- `PtrOwner<T>` has no synchronization. Concurrent use of one instance is not safe. **Verified** (`PtrOwner.cs` contains no lock or interlocked call).
- `PtrOwner<TValueType>` requires `TValueType : unmanaged`. **Verified** (`PtrOwner.cs`, class constraint).
- `Mem.Alloc` and `Mem.AllocZeroed` forward to different `NativeMemory` calls. The zeroed overload is the one the sample observed returning zero bytes. **Verified** (`Mem.cs`, `Mem.Alloc`, `Mem.AllocZeroed`, `samples/Docs/DocsMemory.cs` printed `allZero=True` for `AllocZeroed<long>` and wrote to `Alloc<int>()` before reading it).

## Related pages

- [core](../concepts/core.md)
- [memory API](../api/memory.md)

## Minimal example

```csharp
var buffer = Mem.Alloc(ByteSize.Of(4));
var narrow = buffer.AsSpan<byte>(4);
narrow[0] = 1; narrow[1] = 2; narrow[2] = 3; narrow[3] = 4;

buffer = Mem.Realloc(buffer, ByteSize.Of(8));
var grown = buffer.AsSpan<byte>(8);
```

This is an excerpt from the compiled sample, which also covers typed allocation, zeroed allocation, fill, copy, clear, the caller-owned element count, `PtrOwner<T>` ownership and the size interfaces: [`samples/Docs/DocsMemory.cs`](../../samples/Docs/DocsMemory.cs). It built and ran with `dotnet build samples/Docs/DocsMemory.cs` and `dotnet run samples/Docs/DocsMemory.cs`. **Verified** (run output printed `Mem.Realloc 4 -> 8 bytes: first four bytes 1,2,3,4; length=8` and `four-byte block gave spans of length 4 and 8 with no exception`).

## Inferences

None.

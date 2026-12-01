# Brutal.Memory API

**Namespace:** `Brutal.Memory`
**Library:** `Brutal.Memory`
**Package version:** `2026.10.2` (sample only)

**Package differences:** Pinned `Ahwoo.Brutal.Memory@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Memory@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

All public types in this library are hand-written. The library has three source files and no `Generated/` folder or `*.gen.cs` file. **Verified** (`Brutal.Memory/` contains `Mem.cs`, `PtrOwner.cs` and `Partition/IPartitioner.cs`).

Version match with this checkout is Unknown. The root has no version file, changelog or project file. **Verified** (root listing: no `VERSION`, `CHANGELOG` or `*.csproj`).

## Hand-written types

### Namespace `Brutal.Memory`

#### `ISize`

```csharp
public interface ISize
{
    public int Size { get; }
}
```

- **Returns:** `Size` is the size of the object's internals as an `int`.
- **Behavior:** a contract only. The interface holds no default implementation and no members besides the getter.
- **Verified** (`Brutal.Memory/Partition/IPartitioner.cs`, `ISize`, `samples/Docs/DocsMemory.cs` read `64` through the interface).

#### `ISize2D`

```csharp
public interface ISize2D
{
    public int Width { get; }
    public int Height { get; }
}
```

- **Returns:** `Width` and `Height` as `int`.
- **Behavior:** a contract only, with two getters and no members. `ISize2D` does not inherit `ISize`. **Verified** (`Brutal.Memory/Partition/IPartitioner.cs`, `ISize2D` declaration line, `samples/Docs/DocsMemory.cs` read `320x240` through the interface).

#### `Mem`

```csharp
public static class Mem
{
    public static unsafe Ptr Alloc(ByteSize byteSize);
    public static unsafe Ptr Alloc(ElementCount count, ByteSize stride);
    public static unsafe Ptr AllocZeroed(ByteSize byteSize);
    public static unsafe Ptr AllocZeroed(ElementCount count, ByteSize stride);
    public static unsafe void Copy(Ptr source, Ptr destination, ByteSize byteSize);
    public static unsafe void Fill(Ptr destination, ByteSize byteSize, byte value);
    public static unsafe void Clear(Ptr destination, ByteSize byteSize);
    public static unsafe Ptr Realloc(Ptr source, ByteSize byteSize);

    public static Ptr<T> AllocAndCopy<T>(T val) where T : unmanaged;
    public static Ptr<T> Alloc<T>() where T : unmanaged;
    public static Span<T> Alloc<T>(ElementCount count) where T : unmanaged;
    public static Ptr<T> AllocZeroed<T>() where T : unmanaged;
    public static Span<T> AllocZeroed<T>(ElementCount count) where T : unmanaged;
    public static Ptr<T> Realloc<T>(Ptr<T> source, ElementCount count) where T : unmanaged;
    public static void Clear<T>(Ptr<T> source, ElementCount count) where T : unmanaged;
    public static unsafe void Clear<T>(ReadOnlySpan<T> span) where T : unmanaged;
    public static unsafe void Free(Ptr ptr);
    public static unsafe void Free<T>(Span<T> ptr) where T : unmanaged;
    public static void Copy<T>(Ptr<T> source, Ptr<T> destination, ElementCount count) where T : unmanaged;
    public static Span<T> AllocAndCopy<T>(ReadOnlySpan<T> values) where T : unmanaged;
    public static Span<T> AllocAndCopy<T>(Span<T> values) where T : unmanaged;
    public static unsafe void Copy<T>(ReadOnlySpan<T> source, Span<T> destination) where T : unmanaged;
    public static void Copy<T>(Span<T> source, Span<T> destination) where T : unmanaged;
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `Alloc(ByteSize byteSize)` | Byte count. Returns an untyped `Ptr`. | Returns `NativeMemory.Alloc((nuint)byteSize)`. **Verified** (`Mem.cs`, `Mem.Alloc(ByteSize)`) |
| `Alloc(ElementCount count, ByteSize stride)` | Element count and stride. Returns an untyped `Ptr`. | Returns `NativeMemory.Alloc((nuint)count, (nuint)stride)`. **Verified** (`Mem.cs`, `Mem.Alloc(ElementCount, ByteSize)`) |
| `AllocZeroed(ByteSize byteSize)` | Byte count. Returns an untyped `Ptr`. | Returns `NativeMemory.AllocZeroed((nuint)byteSize)`. **Verified** (`Mem.cs`, `Mem.AllocZeroed(ByteSize)`) |
| `AllocZeroed(ElementCount count, ByteSize stride)` | Element count and stride. Returns an untyped `Ptr`. | Returns `NativeMemory.AllocZeroed((nuint)count, (nuint)stride)`. **Verified** (`Mem.cs`, `Mem.AllocZeroed(ElementCount, ByteSize)`) |
| `Copy(Ptr source, Ptr destination, ByteSize byteSize)` | Source, destination, byte count. Returns `void`. | Copies with `NativeMemory.Copy`. Source and destination order matches `NativeMemory.Copy`. **Verified** (`Mem.cs`, `Mem.Copy(Ptr, Ptr, ByteSize)`, `samples/Docs/DocsMemory.cs` copied `0xAB` bytes between two blocks) |
| `Fill(Ptr destination, ByteSize byteSize, byte value)` | Destination, byte count, fill byte. Returns `void`. | Fills with `NativeMemory.Fill`. **Verified** (`Mem.cs`, `Mem.Fill`, `samples/Docs/DocsMemory.cs` read `0xAB`) |
| `Clear(Ptr destination, ByteSize byteSize)` | Destination and byte count. Returns `void`. | Clears with `NativeMemory.Clear`. **Verified** (`Mem.cs`, `Mem.Clear`, `samples/Docs/DocsMemory.cs` read `0x00`) |
| `Realloc(Ptr source, ByteSize byteSize)` | Source pointer and new byte count. Returns the resized `Ptr`. | Returns `NativeMemory.Realloc`. The argument is not updated. **Verified** (`Mem.cs`, `Mem.Realloc`) |
| `Alloc<T>()` | No parameters. Returns `Ptr<T>`. | Allocates `ByteSize.Of<T>()` bytes and casts the block to `Ptr<T>`. **Verified** (`Mem.cs`, `Mem.Alloc<T>()`, `samples/Docs/DocsMemory.cs` printed `bytes=4` for `int`) |
| `Alloc<T>(ElementCount count)` | Element count. Returns `Span<T>`. | Allocates `count * ByteSize.Of<T>()` bytes and returns a span of `count` elements. Nothing records the count. **Verified** (`Mem.cs`, `Mem.Alloc<T>(ElementCount)`) |
| `AllocZeroed<T>()` | No parameters. Returns `Ptr<T>`. | The zeroed form of `Alloc<T>()`. **Verified** (`Mem.cs`, `Mem.AllocZeroed<T>()`) |
| `AllocZeroed<T>(ElementCount count)` | Element count. Returns `Span<T>`. | The zeroed form of `Alloc<T>(ElementCount)`. **Verified** (`Mem.cs`, `Mem.AllocZeroed<T>(ElementCount)`, `samples/Docs/DocsMemory.cs` printed `allZero=True`) |
| `AllocAndCopy<T>(T val)` | A value. Returns `Ptr<T>`. | Allocates one element and writes `val` into it. **Verified** (`Mem.cs`, `Mem.AllocAndCopy<T>(T)`, `samples/Docs/DocsMemory.cs` read back `1234`) |
| `AllocAndCopy<T>(ReadOnlySpan<T> values)` | A span. Returns `Span<T>`. | Allocates `values.Length` elements and copies the span into them. **Verified** (`Mem.cs`, `Mem.AllocAndCopy<T>(ReadOnlySpan<T>)`) |
| `AllocAndCopy<T>(Span<T> values)` | A span. Returns `Span<T>`. | Forwards to the `ReadOnlySpan<T>` overload. **Verified** (`Mem.cs`, `Mem.AllocAndCopy<T>(Span<T>)`) |
| `Realloc<T>(Ptr<T> source, ElementCount count)` | Typed pointer and new element count. Returns `Ptr<T>`. | Calls `Realloc(source, ByteSize.Of<T>(count))` and casts the result. **Verified** (`Mem.cs`, `Mem.Realloc<T>`, `samples/Docs/DocsMemory.cs` kept the stored element across a grow from 4 to 8) |
| `Clear<T>(Ptr<T> source, ElementCount count)` | Typed pointer and element count. Returns `void`. | Calls the byte-level `Clear` with `ByteSize.Of<T>(count)`. **Verified** (`Mem.cs`, `Mem.Clear<T>(Ptr<T>, ElementCount)`) |
| `Clear<T>(ReadOnlySpan<T> span)` | A span. Returns `void`. | Pins the span, then clears `ByteSize.Of(span)` bytes from its first element. **Verified** (`Mem.cs`, `Mem.Clear<T>(ReadOnlySpan<T>)`) |
| `Free(Ptr ptr)` | Untyped pointer. Returns `void`. | Calls `NativeMemory.Free`. The pointer value is not cleared, so the wrapper stays non-null. **Verified** (`Mem.cs`, `Mem.Free`, `samples/Docs/DocsMemory.cs` printed `copied.IsNull()=False` after the call) |
| `Free<T>(Span<T> ptr)` | Typed span. Returns `void`. | Calls `NativeMemory.Free(ptr.AsPointer())`, so it frees the address of the span's first element. **Verified** (`Mem.cs`, `Mem.Free<T>`, `Brutal.Core/Pointers/PointerExtensions.cs`, `AsPointer`) |
| `Copy<T>(Ptr<T> source, Ptr<T> destination, ElementCount count)` | Two typed pointers and an element count. Returns `void`. | Builds a span of `count` elements over each pointer and calls the span overload. Both spans have the same length, so the length check never fires. **Verified** (`Mem.cs`, `Mem.Copy<T>(Ptr<T>, Ptr<T>, ElementCount)`) |
| `Copy<T>(ReadOnlySpan<T> source, Span<T> destination)` | Source and destination spans. Returns `void`. | Throws `ArgumentException` when `source.Length > destination.Length`, then pins both spans and copies the source byte count. **Verified** (`Mem.cs`, `Mem.Copy<T>(ReadOnlySpan<T>, Span<T>)`, `samples/Docs/DocsMemory.cs` caught the exception message) |
| `Copy<T>(Span<T> source, Span<T> destination)` | Source and destination spans. Returns `void`. | Forwards to the `ReadOnlySpan<T>` overload. **Verified** (`Mem.cs`, `Mem.Copy<T>(Span<T>, Span<T>)`) |

- **Threading or ordering:** `Mem` holds no state. Each call is one `NativeMemory` call. Nothing in the class synchronizes callers, so two threads writing the same block race.
- **Exceptions:** `Copy<T>(ReadOnlySpan<T>, Span<T>)` throws `ArgumentException`. The other members do not check their arguments and pass counts through to `NativeMemory`.
- **Verified** (`Brutal.Memory/Mem.cs`, `Mem`, all members listed above, `samples/Docs/DocsMemory.cs` exercises at least one overload of each operation group).

#### `PtrOwner<TValueType>`

```csharp
public class PtrOwner<TValueType> : IDisposable, INullable
    where TValueType : unmanaged
{
    public Ptr<TValueType> Ptr { get; private set; }
    public ref TValueType Value { get; }

    public PtrOwner(TValueType value);
    public PtrOwner(Ptr<TValueType> ptr);

    public void Dispose();
    ~PtrOwner();

    public bool IsNull();
    public Ptr<TValueType> Offset(int count);

    [return: Fixed]
    public Span<TValueType> AsSpan(int length);

    public ref TValueType this[int index] { get; }

    public Ptr<TValueType> Swap(Ptr<TValueType> newPointer);
    public Ptr<TValueType> Release();
    public void Reset(Ptr<TValueType> newValue = default);

    public static implicit operator Ptr<TValueType>(PtrOwner<TValueType>? inPtrOwner);
    public static unsafe implicit operator TValueType*(PtrOwner<TValueType>? inPtrOwner);
    public static explicit operator nint(PtrOwner<TValueType> ptr);
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `PtrOwner(TValueType value)` | The value to store. | Allocates one element with `Mem.AllocAndCopy(value)`. **Verified** (`PtrOwner.cs`, `PtrOwner(TValueType)`, `samples/Docs/DocsMemory.cs` printed `value=7`) |
| `PtrOwner(Ptr<TValueType> ptr)` | An existing pointer. | Stores the pointer and takes ownership. It does not allocate or copy. **Verified** (`PtrOwner.cs`, `PtrOwner(Ptr<TValueType>)`) |
| `Ptr<TValueType>` property | Getter is public, setter is private. | The owned pointer. `Dispose` and `Release` write a null pointer here. **Verified** (`PtrOwner.cs`, `Ptr`, `Dispose`, `Release`) |
| `Value` | Returns `ref TValueType`. | A reference to the first element. Reads and writes go straight into the block. **Verified** (`PtrOwner.cs`, `Value`, `samples/Docs/DocsMemory.cs` wrote `11` through it) |
| `this[int index]` | Index. Returns `ref TValueType`. | Forwards to `Ptr[index]`. **Verified** (`PtrOwner.cs`, indexer, `samples/Docs/DocsMemory.cs` wrote `13` through it) |
| `AsSpan(int length)` | Element count. Returns `Span<TValueType>`. | Forwards to `Ptr.AsSpan(length)`. The span is marked `[Fixed]`. **Verified** (`PtrOwner.cs`, `AsSpan`, `samples/Docs/DocsMemory.cs` wrote `17` through the span and read it back from `Value`) |
| `Offset(int count)` | Element offset. Returns `Ptr<TValueType>`. | Forwards to `Ptr.Offset(count)`. The offset is in elements, not bytes. **Verified** (`PtrOwner.cs`, `Offset`, `samples/Docs/DocsMemory.cs` printed `offsetAddressDelta=4` for `int`) |
| `IsNull()` | Returns `bool`. | Returns `Ptr.IsNull()`. **Verified** (`PtrOwner.cs`, `IsNull`) |
| `Dispose()` | Returns `void`. | Frees `Ptr`, writes a null `Ptr`, then calls `GC.SuppressFinalize(this)`. A second call frees null and does not throw. **Verified** (`PtrOwner.cs`, `Dispose`, `samples/Docs/DocsMemory.cs` called it twice) |
| `~PtrOwner()` | Finalizer. | Frees `Ptr` if the instance was not disposed. The finalizer does not null the pointer. **Verified** (`PtrOwner.cs`, `~PtrOwner()`, `samples/Docs/DocsMemory.cs` collected an undisposed owner) |
| `Swap(Ptr<TValueType> newPointer)` | Replacement pointer. Returns the previous pointer. | Stores the new pointer and returns the old one. Ownership moves with the returned value. **Verified** (`PtrOwner.cs`, `Swap`, `samples/Docs/DocsMemory.cs` read the replacement value `23` and freed the returned pointer) |
| `Release()` | No parameters. Returns the pointer. | Calls `Swap(null)` and returns the pointer it held. The owner becomes null and is not freed. **Verified** (`PtrOwner.cs`, `Release`, `samples/Docs/DocsMemory.cs` printed `owner.IsNull()=True released.IsNull()=False`) |
| `Reset(Ptr<TValueType> newValue = default)` | Replacement pointer, default null. Returns `void`. | Calls `Release()` and discards the returned pointer, then calls `Swap(newValue)`. The previous block is not freed by this method, despite its comment. **Verified** (`PtrOwner.cs`, `Reset` body) |
| implicit `Ptr<TValueType>` | Source may be null. | Returns `inPtrOwner?.Ptr ?? null`. **Verified** (`PtrOwner.cs`, `operator Ptr<TValueType>`) |
| implicit `TValueType*` | Source may be null. | Returns the raw pointer or null. **Verified** (`PtrOwner.cs`, `operator TValueType*`) |
| explicit `nint` | Source is not checked for null. | Casts the stored `Ptr` to `nint`. A null owner reference throws `NullReferenceException`. **Verified** (`PtrOwner.cs`, `operator nint`, `samples/Docs/DocsMemory.cs` printed a non-zero address) |

- **Threading or ordering:** the class has no synchronization. `Dispose`, `Swap`, `Release` and `Reset` all rewrite `Ptr` without a lock.
- **Exceptions:** none of the members throw for a null `Ptr`. `Value`, the indexer and the `nint` cast dereference the stored pointer or owner and throw `NullReferenceException` when it is null.
- **Verified** (`Brutal.Memory/PtrOwner.cs`, `PtrOwner<TValueType>` and the members above, `samples/Docs/DocsMemory.cs` exercises every member except the raw-pointer constructor and the two implicit conversions).

## Generated bindings

None. The library has three hand-written source files and no generated file. **Verified** (`Brutal.Memory/` listing).

## Skipped public types

None. All four public types in `Brutal.Memory` are documented above.

## Full type index

| Type | Namespace | Kind | Source |
| --- | --- | --- | --- |
| [`ISize`](#isize) | `Brutal.Memory` | interface | `Brutal.Memory/Partition/IPartitioner.cs` |
| [`ISize2D`](#isize2d) | `Brutal.Memory` | interface | `Brutal.Memory/Partition/IPartitioner.cs` |
| [`Mem`](#mem) | `Brutal.Memory` | static class | `Brutal.Memory/Mem.cs` |
| [`PtrOwner<TValueType>`](#ptrowner-tvaluetype) | `Brutal.Memory` | class | `Brutal.Memory/PtrOwner.cs` |

This is the complete public surface of `Brutal.Memory`. The library is hand-written, so it has no generated type index and no enum appendix. **Verified** (the three source files in `Brutal.Memory/`).

## Related pages

- [core](../concepts/core.md)

## Inferences

None.

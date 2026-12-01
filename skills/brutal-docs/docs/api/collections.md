# Brutal.Collections API

**Namespace:** `Brutal.Collections`, `Brutal.Collections.Experimental`
**Library:** `Brutal.Collections`
**Package version:** `2026.10.2` (sample only)

**Package differences:** Pinned `Ahwoo.Brutal.Collections@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Collections@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

All public types in this library are hand-written. The library has ten source files and no `Generated/` folder or `*.gen.cs` file. **Verified** (`Brutal.Collections/` listing: `FreeList.cs`, `Name/Name.cs`, `Name/Namespace.cs`, `NativeList/INativeList.cs`, `NativeList/NativeList.cs`, `NativeList/NativeListEnumerator.cs`, `NativeList/NativeListOfT.cs`, `NativeList/NativeStrideList.cs`, `Span/NativeStrideSpan.cs`, `Span/ScratchSpan.cs`).

Version match with this checkout is Unknown. The root has no version file, changelog or project file. **Verified** (root listing).

The published package id is `Ahwoo.BRUTAL.Collections`. The sample pins `Ahwoo.Brutal.Collections@2026.10.2` and `Ahwoo.Brutal.Core@2026.10.4`, which restore case-insensitively. **Verified** (`samples/Docs/DocsCollections.cs`, `#:package` directives, `dotnet build` and `dotnet run`).

## Hand-written types

### Namespace `Brutal.Collections`

#### `FreeListIndexPool`

```csharp
public class FreeListIndexPool : IFreeListIndexPool
{
    public FreeListIndexPool();
    public FreeListIndexPool(int capacity, bool allowResize);

    public readonly bool AllowResize;
    public int Capacity { get; set; }
    public int this[int index] { get; set; }

    public bool IsEmpty(int index);
    public bool TryAdd(out int index);
    public int Add();
    public void Remove(int index);
    public void Clear();
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `FreeListIndexPool()` | No parameters. | Creates a `List<int>` with default capacity and sets `AllowResize` to `true`. **Verified** (`FreeList.cs`, `FreeListIndexPool()`) |
| `FreeListIndexPool(int, bool)` | Initial capacity and resize policy. | Creates `List<int>` with the given capacity and stores `allowResize`. **Verified** (`FreeList.cs`, `FreeListIndexPool(int, bool)`) |
| `AllowResize` | Public readonly field. | When `false`, the pool reports failure instead of growing. **Verified** (`FreeList.cs`, `AllowResize`, read by `TryAdd`) |
| `Capacity` | `int` get and set. | Forwards to `List<int>.Capacity`, so it is the backing array capacity, not the number of live indices. The setter throws `ArgumentOutOfRangeException` below the list count. **Verified** (`FreeList.cs`, `Capacity`, `samples/Docs/DocsCollections.cs` printed `capacity=4` before any `Add` and caught the exception from `Capacity = 1` with two indices) |
| `this[int index]` | Index. Returns or sets the raw slot. | Exposes the free-list link stored in the slot, which is `-1` for an occupied slot or the next free index. **Verified** (`FreeList.cs`, indexer, `samples/Docs/DocsCollections.cs` printed `slot[1]=0` after two `Remove` calls) |
| `IsEmpty(int index)` | Index. Returns `bool`. | Returns `_list[index] == -1`. `Add` writes `-1` into the slot it hands out, so a newly allocated index returns `true` and a freed slot that links onward returns `false`. **Verified** (`FreeList.cs`, `OCCUPIED = -1`, `IsEmpty`, `TryAdd`, `samples/Docs/DocsCollections.cs` printed `isEmpty(first)=True` and `isEmpty(second)=False`) |
| `TryAdd(out int index)` | Returns `bool`, outputs the index. | Reuses the free-list head, or appends `-1` and returns the new last index. Returns `false` and outputs `-1` when `AllowResize` is false and `Count == Capacity`. **Verified** (`FreeList.cs`, `TryAdd`, `samples/Docs/DocsCollections.cs` printed `TryAdd returns false and -1`) |
| `Add()` | Returns the index. | Calls `TryAdd`, and throws `Exception` with the message `FreeListIndexPool is full, and is not allowed to grow` when it fails. **Verified** (`FreeList.cs`, `Add`, `samples/Docs/DocsCollections.cs` printed that message) |
| `Remove(int index)` | Index. Returns `void`. | Writes the current head into the slot and makes the index the new head. Does not check whether the index is already free. **Verified** (`FreeList.cs`, `Remove`) |
| `Clear()` | Returns `void`. | Clears the backing list and resets the head to `-1`. **Verified** (`FreeList.cs`, `Clear`, `samples/Docs/DocsCollections.cs` printed `Clear resets the pool and the next Add restarts at 0`) |

- **Threading or ordering:** `Add` reuses freed indices last-in first-out. **Verified** (`FreeList.cs`, `Remove` prepends to `_firstFree`, `samples/Docs/DocsCollections.cs` printed `Add() after the Remove calls: [1, 0]`). The class has no synchronization. **Verified** (`FreeList.cs` contains no lock or interlocked call).
- **Exceptions:** `Add` throws `Exception`. `Remove`, `IsEmpty` and the indexer throw `IndexOutOfRangeException` for an index outside the backing list. The `Capacity` setter throws `ArgumentOutOfRangeException`. **Verified** (`FreeList.cs`, members above).
- **Verified** (`Brutal.Collections/FreeList.cs`, `FreeListIndexPool` and the members above).

#### `IFreeListIndexPool`

```csharp
public interface IFreeListIndexPool
{
    public int Capacity { get; set; }
    public int Add();
    public bool IsEmpty(int index);
    public void Remove(int index);
    public void Clear();
}
```

- **Behavior:** a contract for an index allocator. It does not declare `TryAdd` or the indexer, both of which `FreeListIndexPool` adds. **Verified** (`FreeList.cs`, `IFreeListIndexPool` declaration, `samples/Docs/DocsCollections.cs` called `Add` through the interface).
- **Verified** (`Brutal.Collections/FreeList.cs`, `IFreeListIndexPool`).

#### `INativeList`

```csharp
public interface INativeList : ISpanLike, IDisposable
{
    public ElementCount Count { get; set; }
    public ElementCount Capacity { get; set; }

    public void Clear();
    public void TrimExcess();
    public void EnsureCapacity(ElementCount capacity);
    public void Free();
}
```

- **Behavior:** the list contract. `ISpanLike` adds `Ptr`, `Length`, `Stride`, `IsEmpty` and `AsSpan<T>()`. `Dispose` comes from `IDisposable`. **Verified** (`INativeList.cs`, `INativeList`, `Brutal.Core/Interfaces/ISpanLike.cs`, `ISpanLike`).
- **Exceptions:** none declared by the interface. **Verified** (`INativeList.cs`).
- **Verified** (`Brutal.Collections/NativeList/INativeList.cs`, `INativeList`).

#### `INativeList<T>`

```csharp
public interface INativeList<T> : INativeList, ISpanLike<T>, IEnumerable<T>
    where T : unmanaged
{
    public ref T this[Index index] { get; }
    public void Add(T item);
    public void AddRange(ReadOnlySpan<T> items);
    public void Insert(ElementCount index, T item);
    public void RemoveAt(ElementCount index);
}
```

- **Behavior:** the typed list contract. The indexer returns `ref T`, so a caller can write through it. **Verified** (`INativeList.cs`, `INativeList<T>`).
- **Verified** (`Brutal.Collections/NativeList/INativeList.cs`, `INativeList<T>`).

#### `Name<T>`

```csharp
public readonly struct Name<T> : IEquatable<Name<T>>
{
    public readonly string Value;

    public Name(string id);
    public Name(string id, Namespace<T> pool);

    public bool Equals(Name<T> other);
    public override bool Equals(object? obj);
    public override int GetHashCode();
    public override string ToString();

    public static bool operator ==(Name<T> left, Name<T> right);
    public static bool operator !=(Name<T> left, Name<T> right);
    public static bool operator ==(Name<T> left, string right);
    public static bool operator !=(Name<T> left, string right);
    public static bool operator ==(string left, Name<T> right);
    public static bool operator !=(string left, Name<T> right);
    public static implicit operator Name<T>(string id);
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `Value` | Public readonly field. | The pooled string. `null` on a default instance. **Verified** (`Name.cs`, `Value`, `samples/Docs/DocsCollections.cs` printed `a default Name has a null Value`) |
| `Name(string id)` | Identifier text. | Resolves through `Namespace<T>.Shared`. **Verified** (`Name.cs`, constructor delegating to `this(id, Namespace<T>.Shared)`, `samples/Docs/DocsCollections.cs` read two equal `Name<Widget>("alpha")` values with the same string reference) |
| `Name(string id, Namespace<T> pool)` | Identifier text and pool. | Stores `pool.GetOrAdd(id)`. **Verified** (`Name.cs`, second constructor) |
| `Equals(Name<T>)` | Other name. Returns `bool`. | `ReferenceEquals` on `Value`, not text comparison. **Verified** (`Name.cs`, `Equals`, `samples/Docs/DocsCollections.cs` printed `beta1==beta2=True` and `beta1==alpha1=False` for names from different pools) |
| `Equals(object?)` | Other object. Returns `bool`. | Pattern-matches `Name<T>` and forwards. Compares the same reference. **Verified** (`Name.cs`, `Equals(object?)`) |
| `GetHashCode()` | Returns `int`. | `RuntimeHelpers.GetHashCode(Value)`, so the hash follows the string instance. **Verified** (`Name.cs`, `GetHashCode`) |
| `ToString()` | Returns `string`. | Returns `Value`, which is `null` for a default instance. **Verified** (`Name.cs`, `ToString`, `samples/Docs/DocsCollections.cs` printed `a default Name returns null from ToString`) |
| `== (Name<T>, Name<T>)` and `!=` | Two names. Return `bool`. | Forward to `Equals`, so reference equality on `Value`. **Verified** (`Name.cs`, both operators) |
| `== (Name<T>, string)` and `!= (Name<T>, string)` | Name and string. Return `bool`. | Compare `left.Value == right`, which is text comparison. **Verified** (`Name.cs`, operators, `samples/Docs/DocsCollections.cs` printed `alpha1 == "alpha"` and `"alpha" == alpha1`) |
| `== (string, Name<T>)` and `!= (string, Name<T>)` | String and name. Return `bool`. | Compare `left == right.Value`. **Verified** (`Name.cs`, operators) |
| `implicit operator Name<T>(string)` | Identifier text. | Constructs `new Name<T>(id)`, so it uses `Namespace<T>.Shared`. **Verified** (`Name.cs`, conversion, `samples/Docs/DocsCollections.cs` printed `the implicit conversion from string uses the shared namespace`) |

- **Threading or ordering:** the struct is immutable and holds no lock. Pool access through the constructors locks inside `Namespace<T>`. **Verified** (`Name.cs`, fields and constructors, `Namespace.cs`, `_lock`).
- **Verified** (`Brutal.Collections/Name/Name.cs`, `Name<T>` and the members above).

The text `public new string ToString()` sits inside the XML doc comment line that closes the preceding summary, so it is not a declaration. The only declaration is the `override` on line 101. **Verified** (`Brutal.Collections/Name/Name.cs:31` is a `///` line, `Brutal.Collections/Name/Name.cs:101`, `ToString`, the package exposes one parameterless `ToString`).

#### `Namespace<T>`

```csharp
public class Namespace<T>
{
    public static Namespace<T> Shared { get; }

    internal string GetOrAdd(ReadOnlySpan<char> id);
    public bool TryGet(ReadOnlySpan<char> id, [NotNullWhen(true)] out Name<T>? existing);
    public bool Contains(ReadOnlySpan<char> id);
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `Shared` | Static property. | One `Namespace<T>` per type parameter, created lazily by the property initializer. **Verified** (`Namespace.cs`, `Shared`) |
| `GetOrAdd(ReadOnlySpan<char>)` | Identifier text. Returns the pooled `string`. | Internal. Takes the lock, then returns `StringPool.GetOrAdd`. **Verified** (`Namespace.cs`, `GetOrAdd`, `_pool`) |
| `TryGet(ReadOnlySpan<char>, out Name<T>?)` | Identifier text. Returns `bool` and outputs a name. | Takes the lock and queries this pool. On a hit it builds `new Name<T>(key)`, which resolves through `Namespace<T>.Shared`, so the result is not the instance stored in this pool. **Verified** (`Namespace.cs`, `TryGet`, `samples/Docs/DocsCollections.cs` printed `found==sharedBeta=True found==beta1=False`) |
| `Contains(ReadOnlySpan<char>)` | Identifier text. Returns `bool`. | Takes the lock and queries `StringPool.TryGet` on this pool. **Verified** (`Namespace.cs`, `Contains`, `samples/Docs/DocsCollections.cs` printed `containsBeta=True containsAlpha=False`) |

- **Threading or ordering:** every member takes `private readonly Lock _lock`. **Verified** (`Namespace.cs`, `_lock`, and the `lock` statement in all three members).
- **Verified** (`Brutal.Collections/Name/Namespace.cs`, `Namespace<T>` and the members above).

#### `NativeList`

```csharp
public sealed class NativeList : INativeList
{
    public NativeList(ByteSize initialCapacity = default);
    public unsafe NativeList(ReadOnlySpan<byte> initialData);

    public Ptr Ptr { get; private set; }
    public ByteSize Size { get; set; }
    public ByteSize Capacity { get; set; }
    public bool IsEmpty { get; }
    public byte this[int index] { get; set; }

    public void Add<T>(T data) where T : unmanaged;
    public void Add(byte item);
    public void AddRange<T>(ReadOnlySpan<T> items) where T : unmanaged;
    public void AddRange<T>(T items) where T : ISpanLike, allows ref struct;
    public void Insert(ByteSize index, byte item);
    public void Insert<T>(ByteSize index, T item) where T : unmanaged;
    public void RemoveAt(ByteSize index);
    public void RemoveAt(ByteSize index, ByteSize numBytes);
    public void Clear();
    public void TrimExcess();
    public void EnsureCapacity(ByteSize capacity);
    public bool IsNull();
    public void Free();
    public void Dispose();

    [return: Fixed]
    public Span<T> AsSpan<T>() where T : unmanaged;

    ~NativeList();
}
```

Explicit interface members: `ISpanLike.Stride` (always `ByteSize.Zero`), `ISpanLike.Length`, `INativeList.Count`, `INativeList.Capacity` and `INativeList.EnsureCapacity(ElementCount)`. **Verified** (`NativeList.cs`, the explicit declarations).

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `NativeList(ByteSize)` | Initial byte capacity, default zero. | Assigns `Capacity`, which allocates. A zero capacity leaves `Ptr` null. **Verified** (`NativeList.cs`, constructor, `samples/Docs/DocsCollections.cs` printed `isNull=False capacity=4` for four bytes) |
| `NativeList(ReadOnlySpan<byte>)` | Initial bytes. | Sets capacity and size to the span length and copies the span with `Mem.AllocAndCopy`. An empty span allocates nothing. **Verified** (`NativeList.cs`, constructor, `samples/Docs/DocsCollections.cs` printed `size=3 capacity=4` after a removal from a four-byte list) |
| `Ptr` | Returns `Ptr`, private setter. | The block. `null` before the first allocation and after `Free`. **Verified** (`NativeList.cs`, `Ptr`) |
| `Size` | `ByteSize` get and set. | Setting a larger value than `Capacity` grows first, then `Mem.Fill` zeroes the new bytes. Setting a smaller value only lowers the count. **Verified** (`NativeList.cs`, `Size` setter, `samples/Docs/DocsCollections.cs` printed the zero-filled stride list `values=[9, 2, 3, 4, 0, 0]`) |
| `Capacity` | `ByteSize` get and set. | The setter throws `ArgumentOutOfRangeException` with the message `Capacity must be greater than or equal to Count.` when the value is below `Size`, and otherwise reallocates. **Verified** (`NativeList.cs`, `Capacity` setter) |
| `IsEmpty` | Returns `bool`. | `Size == 0`. **Verified** (`NativeList.cs`, `IsEmpty`) |
| `this[int index]` | Byte index. Returns or sets `byte`. | The getter counts bytes and throws `IndexOutOfRangeException` when the index is negative or equal to `Size.Bytes`. The setter is a stub that throws `NotImplementedException`. **Verified** (`NativeList.cs`, indexer, `samples/Docs/DocsCollections.cs` printed `the NativeList indexer setter throws NotImplementedException`) |
| `Add<T>(T)` | A value of an unmanaged type. | Writes one `sizeof(T)` block at `Size` and adds `sizeof(T)` to `Size`. Grows when the remaining capacity is smaller than `sizeof(T)`. Does not check the types already stored. **Verified** (`NativeList.cs`, `Add<T>`, `samples/Docs/DocsCollections.cs` printed `size=4 capacity=4` then `size=16 capacity=16` after `Add<int>`, `Add<int>`, `Add<long>`) |
| `Add(byte)` | One byte. | Forwards to `Add<byte>`. **Verified** (`NativeList.cs`, `Add(byte)`) |
| `AddRange<T>(ReadOnlySpan<T>)` | An unmanaged span. | Adds `ByteSize.Of(items)` bytes, grows when the new count exceeds the capacity, then copies the span at `Size`. **Verified** (`NativeList.cs`, `AddRange<T>(ReadOnlySpan<T>)`, `samples/Docs/DocsCollections.cs` printed `size=22 capacity=32`) |
| `AddRange<T>(T)` | A value implementing `ISpanLike`. | Copies `items.AsSpan<byte>()` with the same growth rule. **Verified** (`NativeList.cs`, `AddRange<T>(T)`) |
| `Insert(ByteSize, byte)` | Byte index and byte. | Throws `IndexOutOfRangeException` past `Size`. Shifts the tail up and writes the byte in place. Does not change `Size`. **Verified** (`NativeList.cs`, `Insert(ByteSize, byte)`, `samples/Docs/DocsCollections.cs` printed `Insert(0, 0xAA): size=0` then read `0xBB` at index 0 after an `Add<byte>`) |
| `Insert<T>(ByteSize, T)` | Byte index and unmanaged value. | Throws `IndexOutOfRangeException` when the index is past `Size`. Shifts the tail up by `sizeof(T)` in place when the capacity allows. Otherwise allocates `Size + stride`, copies around the new element, frees the old block and replaces `Ptr`. Adds the stride to `Size`. The reallocating path does not update `Capacity`. **Verified** (`NativeList.cs`, `Insert<T>`, `samples/Docs/DocsCollections.cs` printed `size=20 capacity=16`) |
| `RemoveAt(ByteSize)` | Byte index. | Calls `RemoveAt(index, ByteSize.One)`, so it removes one byte. **Verified** (`NativeList.cs`, `RemoveAt(ByteSize)`) |
| `RemoveAt(ByteSize, ByteSize)` | Byte index and byte count. | Throws `IndexOutOfRangeException` when the index is at or past `Size`. Copies the tail down when the index is below `Size - numBytes`, then subtracts `numBytes` from `Size`. Does not clear vacated bytes and does not check that `numBytes` fits the remaining bytes. **Verified** (`NativeList.cs`, `RemoveAt(ByteSize, ByteSize)`, `samples/Docs/DocsCollections.cs` printed `size=12 span<int>=[7, 11, 0]` and `size=3 capacity=4 span<byte>=[10, 30, 40]`) |
| `Clear()` | Returns `void`. | Sets `Size` to zero and keeps the capacity. **Verified** (`NativeList.cs`, `Clear`) |
| `TrimExcess()` | Returns `void`. | Reallocates to `Size` when the capacity differs. A zero size frees the block. **Verified** (`NativeList.cs`, `TrimExcess`, `_Reallocate`, `samples/Docs/DocsCollections.cs` printed `TrimExcess(): size=22 capacity=22`) |
| `EnsureCapacity(ByteSize)` | Byte capacity. | Grows only when the current capacity is smaller. **Verified** (`NativeList.cs`, `EnsureCapacity(ByteSize)`) |
| `IsNull()` | Returns `bool`. | `Ptr.IsNull()`. **Verified** (`NativeList.cs`, `IsNull`) |
| `Free()` | Returns `void`. | Frees the block, writes a null `Ptr` and zeroes `Size` and `Capacity`. Safe to call more than once. **Verified** (`NativeList.cs`, `Free`, `samples/Docs/DocsCollections.cs` printed `size=0 capacity=0 isNull=True` and survived a second `Dispose` and a `Free`) |
| `Dispose()` | Returns `void`. | Calls `Free`, then `GC.SuppressFinalize`. **Verified** (`NativeList.cs`, `Dispose`) |
| `AsSpan<T>()` | Unmanaged element type. Returns `Span<T>`. | Retypes `Size` bytes as `T` with `MemoryExtensions.Cast`. The length is `Size / sizeof(T)`, so a `Size` that is not a multiple of `sizeof(T)` truncates. Marked `[return: Fixed]`. **Verified** (`NativeList.cs`, `AsSpan<T>`, `samples/Docs/DocsCollections.cs` printed `AsSpan<int>(): length=4` for 16 bytes and `length=0` for 3 bytes) |
| `~NativeList()` | Finalizer. | Calls `Free`. **Verified** (`NativeList.cs`, `~NativeList()`) |

Explicit members:

| Member | Behavior |
| --- | --- |
| `ISpanLike.Stride` | Always `ByteSize.Zero`. **Verified** (`NativeList.cs`, `ISpanLike.Stride`) |
| `ISpanLike.Length` | `ElementCount.Of(Size)`, so the length is the byte count. **Verified** (`NativeList.cs`, `ISpanLike.Length`) |
| `INativeList.Count` | Reads `_byteSize` and assigns `Size`, so both are byte counts. **Verified** (`NativeList.cs`, `INativeList.Count`) |
| `INativeList.Capacity` | Reads `_byteSize`, not `_byteCapacity`, and assigns `Size`. The value does not report the byte capacity. **Verified** (`NativeList.cs`, `INativeList.Capacity`, `samples/Docs/DocsCollections.cs` printed `INativeList.Count=4 INativeList.Capacity=4 actual capacity=8`) |
| `INativeList.EnsureCapacity(ElementCount)` | Converts to `ByteSize` and forwards. **Verified** (`NativeList.cs`, `INativeList.EnsureCapacity`) |

- **Growth:** from zero the new capacity is 4 bytes. Otherwise it doubles. The result is clamped to `Array.MaxLength` and then raised to the requested size when still too small. **Verified** (`NativeList.cs`, `GrowInternal`, `DEFAULT_CAPACITY = 4`, `samples/Docs/DocsCollections.cs` printed the capacity sequence 4, 8, 16, 32).
- **Threading or ordering:** no synchronization. **Verified** (`NativeList.cs` contains no lock or interlocked call).
- **Exceptions:** `ArgumentOutOfRangeException` from the `Capacity` setter, `IndexOutOfRangeException` from the indexer getter, `Insert` and `RemoveAt`, and `NotImplementedException` from the indexer setter. **Verified** (`NativeList.cs`, members above).
- **Verified** (`Brutal.Collections/NativeList/NativeList.cs`, `NativeList` and the members above).

#### `NativeList<TValueType>`

```csharp
public class NativeList<TValueType> : INativeList<TValueType>
    where TValueType : unmanaged
{
    public NativeList(ElementCount capacity = default);
    public NativeList(ReadOnlySpan<TValueType> nativeList);

    public ByteSize Stride { get; }
    public bool IsEmpty { get; }
    public NativeStrideSpan AsNativeSpan();
    public Ptr<TValueType> Ptr { get; }
    public ElementCount Count { get; set; }
    public ElementCount Capacity { get; set; }

    public ref TValueType this[Index index] { get; }

    [Fixed]
    public Span<TValueType> this[Range range] { get; }

    public void Add(TValueType item);
    public void AddRange(Span<TValueType> items);
    public void AddRange(ReadOnlySpan<TValueType> items);
    public void AddRange<T>(T items) where T : ISpanLike<TValueType>;
    public void Insert(ElementCount index, TValueType item);
    public void RemoveAt(ElementCount index);
    public void Clear();
    public void TrimExcess();
    public void EnsureCapacity(ElementCount capacity);
    public void Free();
    public bool IsNull();
    public void Dispose();

    public IEnumerator<TValueType> GetEnumerator();
    public Span<TValueType> Slice(ElementCount start, ElementCount length);
    public Span<TValueType> Slice(ElementCount start);

    [return: Fixed]
    public Span<TValueType> AsSpan();

    public ref TValueType GetPinnableReference();

    protected virtual void Dispose(bool isDisposing);
    ~NativeList();
}
```

Explicit members: `ISpanLike.Ptr`, `ISpanLike.Length`, `ISpanLike.AsSpan<T>()` and `IEnumerable.GetEnumerator()`. **Verified** (`NativeListOfT.cs`, the explicit declarations).

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `NativeList(ElementCount)` | Element capacity, default zero. | Creates a `NativeStrideList` with `Stride` and the capacity. **Verified** (`NativeListOfT.cs`, constructor, `samples/Docs/DocsCollections.cs` printed `count=0 capacity=2 stride=4`) |
| `NativeList(ReadOnlySpan<TValueType>)` | Elements to copy. | Calls `NativeStrideList.FromSpan(Stride, nativeList)`, which sets the capacity to the span length. **Verified** (`NativeListOfT.cs`, second constructor) |
| `Stride` | Returns `ByteSize`. | `ByteSize.Of<TValueType>()`. **Verified** (`NativeListOfT.cs`, `Stride`) |
| `IsEmpty` | Returns `bool`. | `Count == 0`. **Verified** (`NativeListOfT.cs`, `IsEmpty`) |
| `this[Index]` | Index. Returns `ref TValueType`. | Resolves the index with `index.GetOffset(Count)`, then returns a reference from `_nativeList.AsSpan<TValueType>()`. No bounds check of its own. **Verified** (`NativeListOfT.cs`, indexer, `samples/Docs/DocsCollections.cs` read `typed[0]` and `typed[^1]`) |
| `this[Range]` | Range. Returns `Span<TValueType>`. | `AsSpan()[range]`. Marked `[Fixed]`. **Verified** (`NativeListOfT.cs`, Range indexer, `samples/Docs/DocsCollections.cs` printed `[1..3]=[2, 3]`) |
| `Ptr` | Returns `Ptr<TValueType>`. | `_nativeList.Ptr.Cast<TValueType>()`. **Verified** (`NativeListOfT.cs`, `Ptr`) |
| `Count` | `ElementCount` get and set. | Forwards to `NativeStrideList.Count`, which is size divided by stride. The setter grows and zero-fills through `NativeList.Size`. **Verified** (`NativeListOfT.cs`, `Count`, `samples/Docs/DocsCollections.cs` set `Count` to 2 and read a two-element span) |
| `Capacity` | `ElementCount` get and set. | Forwards to `NativeStrideList.Capacity`, which is byte capacity divided by stride. **Verified** (`NativeListOfT.cs`, `Capacity`) |
| `Add(TValueType)` | One element. | Forwards to `NativeStrideList.Add`. **Verified** (`NativeListOfT.cs`, `Add`) |
| `AddRange(Span<TValueType>)`, `AddRange(ReadOnlySpan<TValueType>)` | Elements to append. | Forward to `NativeStrideList.AddRange`. **Verified** (`NativeListOfT.cs`, both overloads, `samples/Docs/DocsCollections.cs` printed `count=5 capacity=8`) |
| `AddRange<T>(T)` | A value implementing `ISpanLike<TValueType>`. | Appends `items.AsSpan()`. **Verified** (`NativeListOfT.cs`, generic `AddRange`) |
| `Insert(ElementCount, TValueType)` | Element index and element. | Forwards to `NativeStrideList.Insert`, which inserts one stride. **Verified** (`NativeListOfT.cs`, `Insert`, `samples/Docs/DocsCollections.cs` printed `[1, 9, 2, 3]`) |
| `RemoveAt(ElementCount)` | Element index. | Forwards to `NativeStrideList.RemoveAt<TValueType>`, which removes one stride. **Verified** (`NativeListOfT.cs`, `RemoveAt`) |
| `Clear()` | Returns `void`. | Forwards to `NativeStrideList.Clear`, which keeps the capacity. **Verified** (`NativeListOfT.cs`, `Clear`) |
| `TrimExcess()` | Returns `void`. | Forwards to `NativeStrideList.TrimExcess`. **Verified** (`NativeListOfT.cs`, `TrimExcess`, `samples/Docs/DocsCollections.cs` printed `count=5 capacity=5`) |
| `EnsureCapacity(ElementCount)` | Element capacity. | Forwards as strides. **Verified** (`NativeListOfT.cs`, `EnsureCapacity`) |
| `Free()` | Returns `void`. | Forwards to `NativeStrideList.Free`. **Verified** (`NativeListOfT.cs`, `Free`) |
| `IsNull()` | Returns `bool`. | Forwards to `NativeStrideList.IsNull`. **Verified** (`NativeListOfT.cs`, `IsNull`, `samples/Docs/DocsCollections.cs` printed `isNull=True` for a default-constructed list) |
| `Dispose()` | Returns `void`. | Calls `_nativeList.Dispose()` then `GC.SuppressFinalize`. **Verified** (`NativeListOfT.cs`, `Dispose`) |
| `Dispose(bool)` | Flag. | Protected virtual. Does nothing when the flag is false, otherwise disposes the stride list. **Verified** (`NativeListOfT.cs`, `Dispose(bool)`) |
| `GetEnumerator()` | Returns `IEnumerator<TValueType>`. | A compiler-generated iterator object that yields `this[i]` for every index below `Count`. It is not `NativeListEnumerator<T>`, so `foreach` enumerates through the iterator. **Verified** (`NativeListOfT.cs`, `GetEnumerator` with `yield return`, `samples/Docs/DocsCollections.cs` printed `foreach sum=23` and `GetEnumerator(): runtimeTypeIsStruct=False`) |
| `Slice(ElementCount, ElementCount)` | Start and length. Returns `Span<TValueType>`. | `AsSpan().Slice(start, length)`. **Verified** (`NativeListOfT.cs`, `Slice`, `samples/Docs/DocsCollections.cs` printed `Slice(1, 2)=[2, 3]`) |
| `Slice(ElementCount)` | Start. Returns `Span<TValueType>`. | `AsSpan()[(int)start..]`. **Verified** (`NativeListOfT.cs`, second `Slice`, `samples/Docs/DocsCollections.cs` printed `Slice(3)=[4, 5]`) |
| `AsSpan()` | Returns `Span<TValueType>`. | `_nativeList.AsSpan<TValueType>()`, so it retypes the bytes without a stride check. Marked `[return: Fixed]`. **Verified** (`NativeListOfT.cs`, `AsSpan`) |
| `AsNativeSpan()` | Returns `NativeStrideSpan`. | `new NativeStrideSpan(Ptr, Count, Stride)`. **Verified** (`NativeListOfT.cs`, `AsNativeSpan`, `samples/Docs/DocsCollections.cs` printed `length=5 stride=4 bytes=20`) |
| `GetPinnableReference()` | Returns `ref TValueType`. | `ref this[0]`, so an empty list throws `IndexOutOfRangeException`. **Verified** (`NativeListOfT.cs`, `GetPinnableReference`, `samples/Docs/DocsCollections.cs` caught the exception on an empty list) |
| `~NativeList()` | Finalizer. | Calls `Dispose()`. **Verified** (`NativeListOfT.cs`, `~NativeList()`) |

- **Threading or ordering:** no synchronization. **Verified** (`NativeListOfT.cs` contains no lock or interlocked call).
- **Exceptions:** `GetPinnableReference` throws `IndexOutOfRangeException` on an empty list. The indexer and `Slice` forward to `Span<T>`, which throws for out-of-range arguments. `Insert` and `RemoveAt` throw `IndexOutOfRangeException` through the stride list. **Verified** (`NativeListOfT.cs`, members above, `NativeStrideList.cs`, `Insert<T>`, `RemoveAt<T>`, `samples/Docs/DocsCollections.cs` caught the `GetPinnableReference` exception).
- **Verified** (`Brutal.Collections/NativeList/NativeListOfT.cs`, `NativeList<TValueType>` and the members above).

#### `NativeListEnumerator<T>`

```csharp
public struct NativeListEnumerator<T> : IEnumerator<T>
    where T : unmanaged
{
    public NativeListEnumerator(NativeList<T> list);

    public bool MoveNext();
    public void Reset();
    public T Current { get; }
    object IEnumerator.Current { get; }
    public void Dispose();
}
```

- **Parameters:** the constructor takes the list to walk and stores a start index of `-1`. **Verified** (`NativeListEnumerator.cs`, constructor).
- **Returns:** `MoveNext` returns `false` once the index reaches `Count`. `Current` returns `_list[_index]`. **Verified** (`NativeListEnumerator.cs`, `MoveNext`, `Current`).
- **Behavior:** `Reset` sets the index back to `-1`. `Dispose` is empty. `Current` before a `MoveNext` call indexes the list at `-1`. The struct is only used when a caller constructs it. `NativeList<T>.GetEnumerator` and `foreach` use a compiler-generated iterator instead. **Verified** (`NativeListEnumerator.cs`, `Reset`, `Dispose`, `Current`, `NativeListOfT.cs`, `GetEnumerator`, `samples/Docs/DocsCollections.cs` printed `[9, 2, 3, 4, 5]`, `Reset rewinds the enumerator` and `GetEnumerator(): runtimeTypeIsStruct=False`).
- **Threading or ordering:** the enumerator reads the live list, so a list change during enumeration is visible. **Verified** (`NativeListEnumerator.cs`, `_list` field is used on every `MoveNext` and `Current`).
- **Verified** (`Brutal.Collections/NativeList/NativeListEnumerator.cs`, `NativeListEnumerator<T>` and the members above).

#### `NativeStrideList`

```csharp
public class NativeStrideList : INativeList
{
    public NativeStrideList(ByteSize stride, ElementCount capacity = default);

    public static NativeStrideList FromSpan<TSpanLike>(ByteSize stride, TSpanLike span)
        where TSpanLike : ISpanLike, allows ref struct;
    public static NativeStrideList FromSpan<TSpanLike>(TSpanLike span)
        where TSpanLike : ISpanLike, allows ref struct;
    public static NativeStrideList FromSpan<TValueType>(ByteSize stride, ReadOnlySpan<TValueType> span)
        where TValueType : unmanaged;
    public static NativeStrideList FromSpan<TValueType>(ReadOnlySpan<TValueType> span)
        where TValueType : unmanaged;

    public ByteSize Stride { get; }
    public bool IsEmpty { get; }
    public Ptr Ptr { get; }
    public ElementCount Count { get; set; }
    public ElementCount Capacity { get; set; }

    public void Dispose();
    public bool IsNull();
    public void Clear();
    public void TrimExcess();
    public void EnsureCapacity(ElementCount capacity);
    public void Free();
    public NativeStrideSpan AsNativeSpan();

    public void AddRange(Span<byte> items);
    public void AddRange(ReadOnlySpan<byte> items);
    public void AddRange<T>(T items) where T : ISpanLike, allows ref struct;
    public void Add<T>(T item) where T : unmanaged;
    public void AddRange<T>(Span<T> items) where T : unmanaged;
    public void AddRange<T>(ReadOnlySpan<T> items) where T : unmanaged;
    public void Insert<T>(ElementCount index, T item) where T : unmanaged;
    public void RemoveAt<T>(ElementCount index) where T : unmanaged;

    [return: Fixed]
    public Span<T> AsSpan<T>() where T : unmanaged;

    protected virtual void Dispose(bool isDisposing);
    ~NativeStrideList();
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `NativeStrideList(ByteSize, ElementCount)` | Stride and element capacity. | Stores the stride, throws `ArgumentOutOfRangeException` when the stride is below one byte, and reserves `stride * capacity` bytes. A private parameterless constructor throws `InvalidOperationException`. **Verified** (`NativeStrideList.cs`, both constructors, `samples/Docs/DocsCollections.cs` printed `stride=12 count=0 capacity=2`) |
| `FromSpan<TSpanLike>(ByteSize, TSpanLike)` | Stride and a span-like value. | Creates an empty list and adds `span.AsSpan<byte>()`. **Verified** (`NativeStrideList.cs`, `FromSpan`) |
| `FromSpan<TSpanLike>(TSpanLike)` | A span-like value. | Uses `span.Stride`. **Verified** (`NativeStrideList.cs`, second `FromSpan`) |
| `FromSpan<TValueType>(ByteSize, ReadOnlySpan<T>)` | Stride and elements. | Creates an empty list and adds the span. **Verified** (`NativeStrideList.cs`, third `FromSpan`) |
| `FromSpan<TValueType>(ReadOnlySpan<T>)` | Elements. | Uses `ByteSize.Of<TValueType>()` as the stride. **Verified** (`NativeStrideList.cs`, fourth `FromSpan`, `samples/Docs/DocsCollections.cs` printed `stride=12 count=2 capacity=2`) |
| `Stride` | Returns `ByteSize`. | The element size in bytes, fixed at construction. **Verified** (`NativeStrideList.cs`, `Stride`) |
| `Ptr` | Returns `Ptr`. | The block of the underlying `NativeList`. **Verified** (`NativeStrideList.cs`, `Ptr`) |
| `Count` | `ElementCount` get and set. | Byte size divided by `Stride`. The setter multiplies by `Stride` and assigns `NativeList.Size`, which grows and zero-fills. **Verified** (`NativeStrideList.cs`, `Count`, `samples/Docs/DocsCollections.cs` printed `Count=6: count=6 capacity=8 values=[9, 2, 3, 4, 0, 0]`) |
| `Capacity` | `ElementCount` get and set. | Byte capacity divided by `Stride`. **Verified** (`NativeStrideList.cs`, `Capacity`) |
| `Add<T>(T)` | One element. | Throws `ArgumentException` when `sizeof(T)` differs from `Stride`, then appends. **Verified** (`NativeStrideList.cs`, `Add<T>`, `CheckStride`, `samples/Docs/DocsCollections.cs` printed `NativeStrideList expected stride: 12 B, but got: 4 B`) |
| `AddRange(ReadOnlySpan<byte>)`, `AddRange(Span<byte>)` | Bytes. | Throw `ArgumentException` with the message `Items length must be a multiple of stride` when the length is not a multiple of `Stride`, then append. **Verified** (`NativeStrideList.cs`, both overloads, `samples/Docs/DocsCollections.cs` printed that message) |
| `AddRange<T>(T)` | A value implementing `ISpanLike`. | Applies the same multiple-of-stride check, then appends. **Verified** (`NativeStrideList.cs`, generic `AddRange`) |
| `AddRange<T>(Span<T>)`, `AddRange<T>(ReadOnlySpan<T>)` | Elements. | Check the stride, then append. **Verified** (`NativeStrideList.cs`, both overloads, `samples/Docs/DocsCollections.cs` printed `count=4 capacity=4`) |
| `Insert<T>(ElementCount, T)` | Element index and element. | Checks the stride, then inserts at `Stride * index`. **Verified** (`NativeStrideList.cs`, `Insert<T>`, `samples/Docs/DocsCollections.cs` printed `count=5 capacity=4 values=[1, 9, 2, 3, 4]`) |
| `RemoveAt<T>(ElementCount)` | Element index. | Checks the stride, then removes `Stride` bytes at `Stride * index`. **Verified** (`NativeStrideList.cs`, `RemoveAt<T>`, `samples/Docs/DocsCollections.cs` printed `values=[9, 2, 3, 4]`) |
| `AsSpan<T>()` | Unmanaged element type. Returns `Span<T>`. | Forwards to `NativeList.AsSpan<T>()`, which does not check the stride. Marked `[return: Fixed]`. **Verified** (`NativeStrideList.cs`, `AsSpan<T>`, `samples/Docs/DocsCollections.cs` printed `AsSpan<int>() on the 12-byte stride list: length=18`) |
| `AsNativeSpan()` | Returns `NativeStrideSpan`. | `new NativeStrideSpan(Ptr, Count, Stride)`. **Verified** (`NativeStrideList.cs`, `AsNativeSpan`) |
| `IsEmpty` | Returns `bool`. | `Count == 0`. **Verified** (`NativeStrideList.cs`, `IsEmpty`) |
| `Clear()`, `TrimExcess()`, `EnsureCapacity(ElementCount)`, `Free()`, `IsNull()`, `Dispose()` | Standard list operations. | Forward to the underlying `NativeList`. `EnsureCapacity` multiplies by `Stride`. `Dispose` is idempotent because the inner dispose is. **Verified** (`NativeStrideList.cs`, the members above and the comment on `Dispose`) |
| `Dispose(bool)` and `~NativeStrideList()` | Flag and finalizer. | `Dispose(bool)` returns immediately when the flag is false, so the finalizer frees nothing. The inner `NativeList` finalizer frees the block later. `Dispose()` calls `Dispose(true)`. **Verified** (`NativeStrideList.cs`, `~NativeStrideList()`, `Dispose(bool)`, `Dispose()`, `NativeList.cs`, `~NativeList()`) |

- **Threading or ordering:** no synchronization. **Verified** (`NativeStrideList.cs` contains no lock or interlocked call).
- **Exceptions:** `ArgumentOutOfRangeException` from the constructor, `ArgumentException` from the stride checks, and `InvalidOperationException` from the private parameterless constructor. **Verified** (`NativeStrideList.cs`, members above).
- **Verified** (`Brutal.Collections/NativeList/NativeStrideList.cs`, `NativeStrideList` and the members above).

#### `NativeStrideSpan`

```csharp
public readonly ref struct NativeStrideSpan(Ptr inData, ElementCount inLength, ByteSize inStride) : ISpanLike
{
    public Ptr Ptr { get; }
    public ElementCount Length { get; }
    public ByteSize Stride { get; }
    public bool IsEmpty { get; }
    public ByteSize ByteSize { get; }

    public NativeStrideSpan Slice(int start, int length);
    public NativeStrideSpan WithStride(ByteSize stride);
    public bool IsNull();

    public static unsafe NativeStrideSpan FromSpan<T>([Fixed] ReadOnlySpan<T> span)
        where T : unmanaged;
    public static unsafe NativeStrideSpan FromSpan<T>([Fixed] Span<T> span)
        where T : unmanaged;

    public NativeStrideSpan this[int start, int end] { get; }

    [return: Fixed]
    public unsafe Span<T> AsSpan<T>() where T : unmanaged;

    public NativeStrideSpan this[Range start] { get; }
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| Constructor | Pointer, element count and stride. | Stores the three values. **Verified** (`NativeStrideSpan.cs`, primary constructor) |
| `Ptr` | Returns `Ptr`. | The first element. **Verified** (`NativeStrideSpan.cs`, `Ptr`) |
| `Length` | Returns `ElementCount`. | The element count. **Verified** (`NativeStrideSpan.cs`, `Length`) |
| `Stride` | Returns `ByteSize`. | The element size in bytes. **Verified** (`NativeStrideSpan.cs`, `Stride`) |
| `IsEmpty` | Returns `bool`. | `Length == 0`. **Verified** (`NativeStrideSpan.cs`, `IsEmpty`) |
| `ByteSize` | Returns `ByteSize`. | `Length * Stride`. **Verified** (`NativeStrideSpan.cs`, `ByteSize`, `samples/Docs/DocsCollections.cs` printed `length=3 stride=12 bytes=36`) |
| `Slice(int, int)` | Start element and element count. Returns `NativeStrideSpan`. | Offsets the pointer by `start * Stride` and keeps the stride. **Verified** (`NativeStrideSpan.cs`, `Slice`, `samples/Docs/DocsCollections.cs` printed `Slice(1, 2): length=2 firstX=2`) |
| `WithStride(ByteSize)` | A stride. Returns `NativeStrideSpan`. | Throws `ArgumentOutOfRangeException` for a stride of zero or less, then reinterprets the same bytes with the new stride. **Verified** (`NativeStrideSpan.cs`, `WithStride`, `samples/Docs/DocsCollections.cs` printed a length of 9 for 36 bytes at stride 4) |
| `IsNull()` | Returns `bool`. | `Ptr.IsNull()`. **Verified** (`NativeStrideSpan.cs`, `IsNull`) |
| `FromSpan<T>(ReadOnlySpan<T>)`, `FromSpan<T>(Span<T>)` | A managed span. Returns `NativeStrideSpan`. | Uses `span.AsPointer()`, `span.Length` and `ByteSize.Of<T>()`. The span is not pinned. **Verified** (`NativeStrideSpan.cs`, both `FromSpan` overloads, `samples/Docs/DocsCollections.cs` printed `FromSpan(Span<Vec3>): length=2 stride=12 lastX=8`) |
| `this[int start, int end]` | Start and end element. Returns `NativeStrideSpan`. | `Slice(start, end - start)`. **Verified** (`NativeStrideSpan.cs`, indexer, `samples/Docs/DocsCollections.cs` printed the two-argument indexer slice) |
| `this[Range]` | A range. Returns `NativeStrideSpan`. | Uses `Index.Value` on both ends and calls `Slice`. **Verified** (`NativeStrideSpan.cs`, Range indexer) |
| `AsSpan<T>()` | Unmanaged element type. Returns `Span<T>`. | When `T` is `byte`, returns `Length * Stride` bytes. Otherwise `sizeof(T)` must equal `Stride`, or the member throws `InvalidOperationException`. Marked `[return: Fixed]`. **Verified** (`NativeStrideSpan.cs`, `AsSpan<T>`, `samples/Docs/DocsCollections.cs` printed `AsSpan<byte>()` length 36 and caught the exception from `AsSpan<double>()`) |

- **Threading or ordering:** the struct copies the pointer, so it does not extend the lifetime of the memory it views. **Verified** (`NativeStrideSpan.cs`, it stores `Ptr` only).
- **Exceptions:** `ArgumentOutOfRangeException` from `WithStride`, `InvalidOperationException` from `AsSpan<T>()`. **Verified** (`NativeStrideSpan.cs`, both members).
- **Verified** (`Brutal.Collections/Span/NativeStrideSpan.cs`, `NativeStrideSpan` and the members above).

### Namespace `Brutal.Collections.Experimental`

#### `ScratchSpan<T>`

```csharp
public readonly ref struct ScratchSpan<T>
{
    private readonly T[]? _rented;

    public Span<T> Span { get; }
    public static implicit operator Span<T>(ScratchSpan<T> scratch);

    public ScratchSpan(int requiredLength, Span<T> stackBuffer);
    public ScratchSpan(int requiredLength, Span<T> stackBuffer, out Span<T> span);

    public void Dispose();
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `ScratchSpan(int, Span<T>)` | Required length and a stack buffer. | Uses `stackBuffer` when `requiredLength <= stackBuffer.Length`. Otherwise rents `requiredLength` elements from `ArrayPool<T>.Shared`. Then slices to exactly `requiredLength`. **Verified** (`ScratchSpan.cs`, constructor, `samples/Docs/DocsCollections.cs` printed `length=4 onStack=True` and `length=1024 onStack=False`) |
| `ScratchSpan(int, Span<T>, out Span<T>)` | Same, plus an output span. | Chains the first constructor and copies `Span` to the output parameter. **Verified** (`ScratchSpan.cs`, second constructor, `samples/Docs/DocsCollections.cs` printed `outLength=6 convertedLength=6`) |
| `Span` | Returns `Span<T>`. | Exactly `requiredLength` elements, backed by the stack buffer or the rented array. **Verified** (`ScratchSpan.cs`, `Span` property) |
| `implicit operator Span<T>` | The scratch value. | Returns `Span`. **Verified** (`ScratchSpan.cs`, conversion operator, `samples/Docs/DocsCollections.cs` converted one to `Span<int>`) |
| `Dispose()` | Returns `void`. | Returns a rented array to `ArrayPool<T>.Shared` with `clearArray` set to `RuntimeHelpers.IsReferenceOrContainsReferences<T>()`. Does nothing when the stack buffer was used. **Verified** (`ScratchSpan.cs`, `Dispose`, `samples/Docs/DocsCollections.cs` printed `ArrayPool<int>.Shared.Rent(1024) after Dispose: sameArray=True`) |

- **Threading or ordering:** the stack path touches only the caller's buffer. The pool path uses the shared pool. **Verified** (`ScratchSpan.cs`, constructor).
- **Exceptions:** none thrown by this type. **Verified** (`ScratchSpan.cs`, members above contain no throw statement).
- **Verified** (`Brutal.Collections/Span/ScratchSpan.cs`, `ScratchSpan<T>` and the members above).

## Generated bindings

None. The library has ten hand-written source files and no generated file. **Verified** (`Brutal.Collections/` listing).

## Skipped public types

None. All twelve public types in `Brutal.Collections` are documented above. **Verified** (`Brutal.Collections/**` declarations, `samples/Docs/DocsCollections.cs` uses every type except `INativeList<T>`, which `NativeList<TValueType>` implements).

## Full type index

| Type | Namespace | Kind | Source |
| --- | --- | --- | --- |
| [`FreeListIndexPool`](#freelistindexpool) | `Brutal.Collections` | class | `Brutal.Collections/FreeList.cs` |
| [`IFreeListIndexPool`](#ifreelistindexpool) | `Brutal.Collections` | interface | `Brutal.Collections/FreeList.cs` |
| [`INativeList`](#inativelist) | `Brutal.Collections` | interface | `Brutal.Collections/NativeList/INativeList.cs` |
| [`INativeList<T>`](#inativelistt) | `Brutal.Collections` | interface | `Brutal.Collections/NativeList/INativeList.cs` |
| [`Name<T>`](#namet) | `Brutal.Collections` | readonly struct | `Brutal.Collections/Name/Name.cs` |
| [`Namespace<T>`](#namespacet) | `Brutal.Collections` | class | `Brutal.Collections/Name/Namespace.cs` |
| [`NativeList`](#nativelist) | `Brutal.Collections` | sealed class | `Brutal.Collections/NativeList/NativeList.cs` |
| [`NativeList<TValueType>`](#nativelisttvaluetype) | `Brutal.Collections` | class | `Brutal.Collections/NativeList/NativeListOfT.cs` |
| [`NativeListEnumerator<T>`](#nativelistenumeratort) | `Brutal.Collections` | struct | `Brutal.Collections/NativeList/NativeListEnumerator.cs` |
| [`NativeStrideList`](#nativestridelist) | `Brutal.Collections` | class | `Brutal.Collections/NativeList/NativeStrideList.cs` |
| [`NativeStrideSpan`](#nativestridespan) | `Brutal.Collections` | readonly ref struct | `Brutal.Collections/Span/NativeStrideSpan.cs` |
| [`ScratchSpan<T>`](#scratchspant) | `Brutal.Collections.Experimental` | readonly ref struct | `Brutal.Collections/Span/ScratchSpan.cs` |

This is the complete public surface of `Brutal.Collections`. The library is hand-written, so it has no generated type index and no enum appendix. **Verified** (the ten source files in `Brutal.Collections/`).

## Related pages

- [core](../concepts/core.md)
- [memory](memory.md)

## Inferences

None.

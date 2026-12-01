# Brutal.Sdl API

**Namespace:** `Brutal.SdlApi`
**Library:** `Brutal.Sdl`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Sdl@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Sdl@2026.10.3`: raw package 313 types; comparison reports 290 checkout types, 299 comparison package types, and nine package-only `[InteropHandle]`-generated `Handle` structs. The 14 compiler-generated fixed buffers are excluded from comparison and listed only in [`sdl.generated-types.md`](sdl.generated-types.md). No package type is absent from the checkout index.

The checkout has no project files, so this page documents the `Brutal.Sdl/` source. **Verified** (`Brutal.Sdl/` tree; no `.sln` or `.csproj` in the repository root). `samples/Docs/DocsSdl.cs` pins `Ahwoo.Brutal.Sdl@2026.10.3`. Results quoted from running it are verified against that package, not against this checkout.

## Hand-written types

### Namespace `Brutal.SdlApi`

All hand-written types live in the single namespace `Brutal.SdlApi`. **Verified** (`Brutal.Sdl/Sdl.cs`, `SdlException.cs`, `CustomStringMarshaller.cs`, `Manual/**` all declare `namespace Brutal.SdlApi`).

#### `Sdl`

```csharp
public static unsafe partial class Sdl
{
    internal const string Dll = "SDL3";
    internal static readonly LogCategory TraceLog;
    internal static readonly ExceptionAggregator ExceptionAggregator;
}
```

- **Behavior:** `Sdl` is the merge point for the hand-written state, the eight generated library classes (`Init`, `Video`, `Render`, `Events`, `Keyboard`, `Mouse`, `Joystick`, `Gamepad`), and the generated `Constants` and `PInvoke` classes. `Dll` is the name every `[LibraryImport]` imports, and the `PInvoke` static constructor registers a resolver for it. `TraceLog` is `LogCategory.Make("Sdl")` and is called by every generated wrapper. `ExceptionAggregator` is an internal instance of the internal `ExceptionAggregator` class defined in the same file.
- **Threading or ordering:** The `TraceLog` and `ExceptionAggregator` fields are initialized by the type initializer before any member runs.
- **Verified** (`Brutal.Sdl/Sdl.cs`, `Sdl.Dll`, `Sdl.TraceLog`, `Sdl.ExceptionAggregator`; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `Dll` usage)

The internal `ExceptionAggregator` keeps at most 16 pending callback exceptions, logs each one immediately at error level, and counts the rest. `Push` stores before logging so a faulting logger cannot lose the exception, and swallows a logger fault. `CheckExceptions` throws the single `SdlCallbackException` when one is pending and nothing was dropped, otherwise an `AggregateException`; it clears the pending set before throwing. `Clear` discards the pending set without throwing. **Verified** (`Brutal.Sdl/Sdl.cs`, `ExceptionAggregator.MaxRetained`, `Push`, `CheckExceptions`, `Clear`)

#### `SdlException`

```csharp
public class SdlException : Exception
{
    public SdlException(string message);
    public SdlException(string message, Exception innerException);
    public static SdlException FromError(string context);
}
```

- **Parameters:** `message` is the failure text. `innerException` preserves the underlying failure. `context` names the operation that failed.
- **Returns:** `FromError` returns a new exception.
- **Behavior:** `FromError` reads `Sdl.PInvoke.GetError()`, which returns `string?`. When the text is null or empty the message is `context` alone, otherwise it is `context: <error text>`.
- **Exceptions:** `FromError` itself does not throw. Its result is thrown by every hand-written and ergonomic wrapper that checks a failure code.
- **Threading or ordering:** The SDL error text is read at the moment `FromError` runs. SDL's error state is per-thread, so the call must happen on the thread that made the failing call. **Verified against the package** (`samples/Docs/DocsSdl.cs`: a joined worker failed `SDL_GetWindowSize` and read `Invalid window`; the main thread saw empty error text at that point; its own failing `SDL_GetDisplayName` read `Invalid display`; `FromError("probe")` matched each thread's own text; and the worker re-read `Invalid window` after the main-thread failure).
- **Verified** (`Brutal.Sdl/SdlException.cs`, `SdlException`, `FromError`; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `GetError`)

#### `SdlCallbackException`

```csharp
public sealed class SdlCallbackException : SdlException
{
    public SdlCallbackException(string message);
    public SdlCallbackException(string message, Exception innerException);
}
```

- **Parameters:** `message` describes the callback that failed. `innerException` is the original exception thrown inside the callback.
- **Behavior:** Derives from `SdlException` so callers can catch one family. Instances are created only by `ExceptionAggregator.Push`.
- **Exceptions:** Thrown from `CheckExceptions` at the next pump point.
- **Verified** (`Brutal.Sdl/Sdl.cs`, `SdlCallbackException`; `Brutal.Sdl/Sdl.cs`, `Push`)

#### `Sdl.Init`

Hand-written members of the `Init` partial class. The generated members are listed in the generated bindings table.

```csharp
public static unsafe partial class Init
{
    public static void Initialize(SdlInitFlags flags);
    public static void Quit();
}
```

- **Parameters:** `Initialize` takes the `SdlInitFlags` mask to start. `Quit` takes none.
- **Returns:** Both return `void`.
- **Behavior:** `Initialize` calls `PInvoke.Init(flags)`, which returns the native `byte` bool, and throws `SdlException.FromError("SDL_Init failed")` when it is zero. It keeps no managed initialized flag, so a second call goes straight to native `SDL_Init`. `Quit` calls `Events.ClearWatches()`, then `Sdl.ExceptionAggregator.Clear()`, then `PInvoke.Quit()`.
- **Threading or ordering:** No lock or guard. `Quit` must run after every handle is disposed, and it discards pending callback exceptions. SDL documents `SDL_Init` as main-thread only; that requirement is **Unverified** (generated doc comment on `InitSubSystem`).
- **Exceptions:** `Initialize` throws `SdlException` when the native init fails. The first P/Invoke in the process propagates `DllNotFoundException` from the resolver when no native library candidate loads.
- **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Init.cs`, `Initialize`, `Quit`; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `Init`, `Quit`)

#### `Sdl.Events`

Hand-written members of the `Events` partial class.

```csharp
public delegate bool SdlEventWatch(ref SdlEvent ev);

public static unsafe partial class Events
{
    public static bool PollEvent(out SdlEvent ev);
    public static void AddEventWatch(SdlEventWatch callback);
    public static void RemoveEventWatch(SdlEventWatch callback);
}
```

- **Parameters:** `PollEvent` writes the dequeued event through `ev`. `AddEventWatch` and `RemoveEventWatch` take the managed delegate that receives each event.
- **Returns:** `PollEvent` returns `true` when an event was dequeued, `false` when the queue was empty. The watch members return `void`.
- **Behavior:** `PollEvent` zeroes `ev`, pins it, calls `PInvoke.PollEvent` on the pinned pointer, converts the native byte to `bool`, then calls `ExceptionAggregator.CheckExceptions()` before returning. `AddEventWatch` ignores a delegate that is already registered, otherwise allocates a `GCHandle`, registers the single `EventWatchTrampoline` with the handle as userdata, and throws `SdlException.FromError("SDL_AddEventWatch failed")` after freeing the handle when the native call fails. `RemoveEventWatch` removes the native registration and frees the handle only when the delegate is present in the map.
- **Threading or ordering:** Both watch members take the private `WatchLock`, which also serializes the map used by `Sdl.Init.Quit`. Adding and removing a watch from a thread other than the pumping thread works. **Verified against the package** (`samples/Docs/DocsSdl.cs` adds the watch on a joined worker, observes the callback on the pumping main thread, then removes it on a second joined worker and observes no further callbacks). `PollEvent` must run on the thread that pumps the queue, which SDL documents as the main thread (**Unverified**).
- **Exceptions:** `AddEventWatch` and `RemoveEventWatch` throw `ArgumentNullException` for a null delegate. `AddEventWatch` throws `SdlException` when SDL rejects the registration. `PollEvent` rethrows any callback exception parked since the last check, as `SdlCallbackException` or `AggregateException`.
- **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `PollEvent`, `AddEventWatch`, `RemoveEventWatch`, `Watches`, `WatchLock`, `EventWatchTrampoline`)

The trampoline resolves the `GCHandle` from userdata, invokes the delegate, and returns `1` when the delegate is missing or throws, so a failed watch never drops an event. A missing or foreign handle target is pushed to the aggregator with a fixed message. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `EventWatchTrampoline`)

#### `Sdl.Keyboard`

```csharp
public static unsafe partial class Keyboard
{
    public static void SetScancodeName(SdlScancode scancode, string name);
}
```

- **Parameters:** `scancode` selects the key. `name` is the UTF-8 replacement name.
- **Returns:** `void`.
- **Behavior:** Encodes `name` into a NUL-terminated unmanaged buffer allocated with `NativeMemory.Alloc`, calls the private `[LibraryImport]` `SDL_SetScancodeName`, and on failure frees the buffer and throws `SdlException.FromError("SDL_SetScancodeName failed")`. On success it frees the previous buffer for that scancode, if any, and stores the new pointer.
- **Threading or ordering:** The map and the native call are guarded by a private `Lock`. Buffers live until replaced or the process exits.
- **Exceptions:** `ArgumentNullException` for a null name, `SdlException` when SDL rejects the name.
- **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Keyboard.cs`, `ScancodeNames`, `ScancodeNameLock`, `_SetScancodeName`, `SetScancodeName`)

#### `Sdl.Gamepad`

```csharp
public static unsafe partial class Gamepad
{
    public static bool GetGamepadTouchpadFinger(
        SdlGamepad gamepad,
        int touchpad,
        int finger,
        out bool down,
        out float x,
        out float y,
        out float pressure
    );
}
```

- **Parameters:** A gamepad handle, a touchpad index, and a finger index. The rest are out-parameters.
- **Returns:** `true` when the native call succeeded.
- **Behavior:** Pre-zeroes `x`, `y`, and `pressure` because SDL leaves the pointers untouched on failure, pins the three floats, converts the byte bool for `down`, and forwards to `PInvoke.GetGamepadTouchpadFinger`.
- **Threading or ordering:** No synchronization.
- **Exceptions:** None from this method. The native call reports failure through the return value.
- **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Gamepad.cs`, `GetGamepadTouchpadFinger`)

#### `Sdl.Log`

```csharp
public static class Log
{
    public static void Message(SdlLogCategory category, SdlLogPriority priority, string message);
    public static void Message(string message);
    public static void Trace(SdlLogCategory category, string message);
    public static void Verbose(SdlLogCategory category, string message);
    public static void Debug(SdlLogCategory category, string message);
    public static void Info(SdlLogCategory category, string message);
    public static void Warn(SdlLogCategory category, string message);
    public static void Error(SdlLogCategory category, string message);
    public static void Critical(SdlLogCategory category, string message);
}
```

- **Parameters:** A category and priority, plus the message. The single-argument `Message` uses `SdlLogCategory.Application` and `SdlLogPriority.Info`.
- **Returns:** All members return `void`.
- **Behavior:** Every overload funnels into `Message(category, priority, message)`, which null-checks the text, escapes `%` as `%%` so caller text is logged verbatim, casts the category to `int`, and calls `PInvoke.LogMessage`.
- **Threading or ordering:** No synchronization. `PInvoke.LogMessage` calls `Sdl.TraceLog.Trace()` before the native call.
- **Exceptions:** `ArgumentNullException` for a null message.
- **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Log.cs`, all members, `Escape`; `Brutal.Sdl/Manual/Sdl.PInvoke.cs`, `LogMessage`)

#### `Sdl.PInvoke` hand-written members

```csharp
public static unsafe partial class PInvoke
{
    public static void LogMessage(int category, SdlLogPriority priority, string preformatted);
    public static byte** Vulkan_GetInstanceExtensions(uint* count);
    public static byte Vulkan_CreateSurface(SdlWindow window, nint instance, nint allocator, nint* surface);
    public static void Vulkan_DestroySurface(nint instance, nint surface, nint allocator);
}
```

- **Parameters:** `LogMessage` takes the SDL category integer, priority, and preformatted text. The Vulkan members take Vulkan handles as `nint` and pass counts and outputs through pointers.
- **Returns:** The native return values are surfaced unchanged: a `byte` bool, a `byte**` array of extension names, or `void`.
- **Behavior:** Each public member calls `Sdl.TraceLog.Trace()` and forwards to a private `[LibraryImport]` declaration. `_LogMessage` is bound at fixed arity with `StringMarshalling.Custom` and `CustomStringMarshaller` because `SDL_LogMessage` is variadic and is never passed variadic arguments. The three Vulkan imports are hand-written because `SDL_vulkan.h` is outside the generator input.
- **Threading or ordering:** No synchronization beyond the trace log.
- **Exceptions:** `LogMessage` throws `ArgumentNullException` for null text. A missing native entry point raises `EntryPointNotFoundException` through the runtime.
- **Verified** (`Brutal.Sdl/Manual/Sdl.PInvoke.cs`, `_LogMessage`, `LogMessage`; `Brutal.Sdl/Manual/Libraries/Sdl.Vulkan.cs`, `_Vulkan_GetInstanceExtensions`, `Vulkan_GetInstanceExtensions`, `_Vulkan_CreateSurface`, `Vulkan_CreateSurface`, `_Vulkan_DestroySurface`, `Vulkan_DestroySurface`)

The `PInvoke` class also owns the native library resolution described in the next entry.

#### `Sdl.PInvoke` native load

```csharp
public static unsafe partial class PInvoke
{
    static PInvoke();      // installs NativeLibrary.SetDllImportResolver
    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath);
    private static string[] Candidates();
}
```

- **Parameters:** The resolver receives the import name from the runtime, the requesting assembly, and an optional search path.
- **Returns:** A cached `nint` library handle for `SDL3`, or `IntPtr.Zero` for any other name so the default resolver handles it.
- **Behavior:** The static constructor registers the resolver on `typeof(Sdl).Assembly`. `Resolve` returns the cached handle when one exists, otherwise loads each candidate from `Candidates()` with `NativeLibrary.Load(candidate, assembly, searchPath ?? DllImportSearchPath.AssemblyDirectory)`, collects each failure message, and throws `DllNotFoundException` listing every attempt. Windows candidates are `SDL3.dll` and `SDL3`, macOS candidates are `libSDL3.dylib` and `SDL3`, and other platforms use `libSDL3.so.0`, `libSDL3.so`, then `SDL3`.
- **Threading or ordering:** Resolution is serialized by a private `Lock`, so concurrent first calls load the library once. The static constructor runs before the first import resolves.
- **Exceptions:** `DllNotFoundException` when no candidate loads.
- **Verified** (`Brutal.Sdl/Manual/Sdl.PInvoke.cs`, static constructor, `Resolve`, `Candidates`, `_nativeHandle`, `ResolveLock`)

#### `Sdl.Vulkan`

```csharp
public static unsafe class Vulkan
{
    public static string[] GetInstanceExtensions();
    public static nint CreateSurface(SdlWindow window, nint instance);
    public static void DestroySurface(nint instance, nint surface);
}
```

- **Parameters:** `CreateSurface` takes the window and a `VkInstance` as `nint`. `DestroySurface` takes the instance and the `VkSurfaceKHR` as `nint`.
- **Returns:** `GetInstanceExtensions` returns a managed copy of the required extension names. `CreateSurface` returns the raw surface handle as `nint`.
- **Behavior:** `GetInstanceExtensions` reads the count, throws `SdlException.FromError("SDL_Vulkan_GetInstanceExtensions failed")` when the pointer is null, then decodes each entry with `Marshal.PtrToStringUTF8` into a new array. It never frees the SDL-owned buffer. `CreateSurface` passes a null allocator, throws `SdlException.FromError("SDL_Vulkan_CreateSurface failed")` on a zero return, and otherwise returns the surface. `DestroySurface` passes a null allocator and does not check a result.
- **Threading or ordering:** No synchronization. The surface must be destroyed before its window and before the Vulkan instance.
- **Exceptions:** `SdlException` from the two allocating calls.
- **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Vulkan.cs`, `GetInstanceExtensions`, `CreateSurface`, `DestroySurface`)

#### `CustomStringMarshaller`

```csharp
[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedIn, typeof(ManagedToUnmanagedIn))]
[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedOut, typeof(ManagedToUnmanagedOut))]
public static unsafe class CustomStringMarshaller
{
    public ref struct ManagedToUnmanagedIn
    {
        public static int BufferSize { get; }
        public void FromManaged(string? managed, Span<byte> buffer);
        public byte* ToUnmanaged();
        public void Free();
    }

    public static class ManagedToUnmanagedOut
    {
        public static string? ConvertToManaged(byte* unmanaged);
    }
}
```

- **Parameters:** The input marshaller receives the managed string and the runtime-supplied stack buffer.
- **Returns:** `ToUnmanaged` returns a NUL-terminated UTF-8 pointer, or null for a null input. `ConvertToManaged` returns null for a native null pointer, otherwise the decoded string.
- **Behavior:** `BufferSize` is `0x100`. `FromManaged` assumes at most three UTF-8 bytes per `char` and, when that estimate reaches the buffer length, asks `Encoding.UTF8.GetByteCount` for the exact size and allocates a `NativeMemory` block when it exceeds the buffer. It writes the bytes, appends the NUL, and records the pointer. `Free` releases only a block it allocated.
- **Threading or ordering:** Each call gets its own ref struct instance. `Free` runs after the native call returns.
- **Verified** (`Brutal.Sdl/CustomStringMarshaller.cs`, `ManagedToUnmanagedIn`, `ManagedToUnmanagedOut`)

#### `SdlGamepadBinding`

```csharp
[StructLayout(LayoutKind.Explicit, Size = 32)]
public struct SdlGamepadBinding
{
    [FieldOffset(0)] public SdlGamepadBindingType InputType;
    [FieldOffset(4)] public int InputButton;
    [FieldOffset(4)] public int InputAxis;
    [FieldOffset(8)] public int InputAxisMin;
    [FieldOffset(12)] public int InputAxisMax;
    [FieldOffset(4)] public int InputHat;
    [FieldOffset(8)] public int InputHatMask;
    [FieldOffset(16)] public SdlGamepadBindingType OutputType;
    [FieldOffset(20)] public SdlGamepadButton OutputButton;
    [FieldOffset(20)] public SdlGamepadAxis OutputAxis;
    [FieldOffset(24)] public int OutputAxisMin;
    [FieldOffset(28)] public int OutputAxisMax;
}
```

- **Parameters:** Not applicable.
- **Behavior:** An explicit-layout struct of 32 bytes that mirrors the native `SDL_GamepadBinding` union. Fields share offsets by input kind: `InputButton`, `InputAxis`, and `InputHat` overlap at offset 4, and `InputAxisMin` overlaps `InputHatMask`. Read only the fields selected by `InputType`, and only the output fields selected by `OutputType`.
- **Returns:** Returned in arrays by `Sdl.Gamepad.GetGamepadBindings(SdlGamepad)`.
- **Verified** (`Brutal.Sdl/Manual/SdlGamepadBinding.cs`, all fields; `Brutal.Sdl/Generated/Sdl.HandleMethods.gen.cs`, `SdlGamepad.GetBindings`)

#### Callback delegate types

`public delegate bool SdlEventWatch(ref SdlEvent ev);` is the only hand-written delegate. The generated unmanaged delegate types are listed in the generated bindings table. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `SdlEventWatch`; `Brutal.Sdl/Generated/Sdl.Delegates.gen.cs`)

## Generated bindings

Generator: `Brutal.Sdl.Generate`, recorded in every generated file header as `// Generated by Brutal.Sdl.Generate; do not edit by hand.` **Verified** (`Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, file header).

Native source: SDL 3.4.12. The generated `Sdl.Constants` declares `MajorVersion = 3`, `MinorVersion = 4`, and `MicroVersion = 12`. **Verified** (`Brutal.Sdl/Generated/Sdl.Constants.gen.cs`, those constants). The package carries the native binaries as the `Ahwoo.Brutal.Sdl.Native@2026.10.3` dependency, with `SDL3.dll` under `runtimes/win-x64/native/`. **Verified** (restored package layout and nuspec dependency entry).

Generated code covers the mechanical parts: the constants class, 108 enums, 118 interop structs, 35 unmanaged delegate types, 1,190 `PInvoke` imports, nine handle structs, the handle instance helpers, and the ergonomic wrappers in eight library classes. Hand-written code covers the native load, log helpers, event-watch bridge, scancode-name ownership, gamepad touchpad fix-up, Vulkan surface helpers, and exceptions. No per-member prose is written for generated declarations. The index and enum appendix carry the complete lists.

| Generated group | Contents | Source |
| --- | --- | --- |
| Constants | `Sdl.Constants`, 750 `const` fields with the `SDL_` prefix stripped and PascalCase applied, for example `AlphaOpaque`, `ButtonLeft`, `MajorVersion`, `GpuRenderer`, and `PropAppMetadataVersionString`. | **Verified** (`Brutal.Sdl/Generated/Sdl.Constants.gen.cs`) |
| Enums | 108 public enums, including `SdlInitFlags` (`[Flags]`, `: uint`), `SdlWindowFlags` (`[Flags]`, `: ulong`), `SdlEventType`, `SdlScancode`, `SdlKeycode`, `SdlPixelFormat`, `SdlLogPriority`, and the GPU enums. Members and values are in the enum appendix. | **Verified** (`Brutal.Sdl/Generated/Enums/`, 108 `*.gen.cs` files) |
| Structs | 118 public structs: 116 with `[StructLayout(LayoutKind.Sequential)]` and two explicit-layout unions, `SdlEvent` (every event struct over a `fixed` 128-byte padding buffer) and `SdlHapticEffect`. Includes `SdlRect`, `SdlFRect`, `SdlPoint`, `SdlFPoint`, `SdlColor`, `SdlSurface`, `SdlDisplayMode`, `SdlGuid`, the GPU create-info structs, the haptic effect structs, and every `Sdl*Event`. | **Verified** (`Brutal.Sdl/Generated/Sdl.Structs.gen.cs`) |
| Unmanaged delegates | 35 `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` delegates, including `SdlMallocFunc`, `SdlFreeFunc`, `SdlEventFilter`, `SdlLogOutputFunction`, `SdlAssertionHandler`, `SdlHintCallback`, `SdlTrayCallback`, and the four `SdlApp*Func` main-callbacks. | **Verified** (`Brutal.Sdl/Generated/Sdl.Delegates.gen.cs`) |
| Handles | Nine `[InteropHandle]` `readonly` structs: `SdlAudioStream`, `SdlCamera`, `SdlCursor`, `SdlGamepad`, `SdlGpuDevice`, `SdlJoystick`, `SdlRenderer`, `SdlTexture`, and `SdlWindow`. Each implements `IDisposable` and forwards `Dispose` to one native destructor after an `IsNull()` guard. The nested `Handle` type comes from the source generator and is package-only. | **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs`; [`sdl.generated-types.md`](sdl.generated-types.md)) |
| Handle instance helpers | Instance members on seven of the nine handles: `SdlCursor`, `SdlGamepad`, `SdlGpuDevice`, `SdlJoystick`, `SdlRenderer`, `SdlTexture`, and `SdlWindow`. Examples: `SdlWindow.SetTitle`, `SdlWindow.CreateRenderer`, `SdlRenderer.RenderClear`, `SdlTexture.Update`, `SdlGamepad.GetBindings`, `SdlJoystick.GetGuid`, `SdlCursor.Set`. Each forwards to the matching `Sdl.<Library>` static. | **Verified** (`Brutal.Sdl/Generated/Sdl.HandleMethods.gen.cs`) |
| Library classes | Eight partial classes under `Sdl`: `Init`, `Video`, `Render`, `Events`, `Keyboard`, `Mouse`, `Joystick`, and `Gamepad`, each with the stateless wrappers for its SDL header. | **Verified** (`Brutal.Sdl/Generated/Libraries/`, eight files) |
| `PInvoke` | One private `[LibraryImport(Dll, EntryPoint = "SDL_...")]` declaration and one public wrapper for each of 1,190 native functions. Every wrapper calls `Sdl.TraceLog.Trace()` before the native call. String parameters use `CustomStringMarshaller`. | **Verified** (`Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, 1,190 `LibraryImport` attributes) |

Array-returning wrappers split into three ownership patterns. `Sdl.Video.GetDisplays`, `Sdl.Video.GetWindows`, `Sdl.Video.GetFullscreenDisplayModes`, and `Sdl.Video.GetWindowICCProfile` copy an `SDL_malloc` buffer and free it with `SDL_free` in a `finally`. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, those members). `Sdl.Keyboard.GetKeyboardState` copies SDL's internal buffer and frees nothing. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Keyboard.gen.cs`, `GetKeyboardState`). `Sdl.Video.GetWindows` returns borrowed handles: the generated remark states that each element is owned by SDL and must not be disposed. Nineteen generated accessors carry the same borrowed-handle remark, including `Sdl.Render.GetRenderer`, `GetRenderWindow`, `GetRenderTarget`, `GetGpuRendererDevice`, `Sdl.Video.GetWindowFromID`, `GetWindowParent`, `Sdl.Mouse.GetCursor`, `Sdl.Gamepad.GetGamepadFromID`, and `Sdl.Events.GetWindowFromEvent`. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, `GetWindows` remark and body; `Brutal.Sdl/Generated/Libraries/Sdl.Render.gen.cs`, `GetGpuRendererDevice` remark).

Handle-returning factories throw `SdlException` instead of returning a null handle: `Sdl.Video.CreateWindow`, `Sdl.Video.CreatePopupWindow`, `Sdl.Video.CreateWindowWithProperties`, `Sdl.Render.CreateRenderer`, `Sdl.Render.CreateRendererWithProperties`, and `Sdl.Render.CreateGpuRenderer`. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, `CreateWindow`; `Brutal.Sdl/Generated/Libraries/Sdl.Render.gen.cs`, `CreateRenderer`, `CreateRendererWithProperties`, `CreateGpuRenderer`). Boolean-returning wrappers express the C bool as `!= 0`, for example `Sdl.Video.ShowWindow(SdlWindow window) => PInvoke.ShowWindow(window) != 0`. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, `ShowWindow`).

`Sdl.Init.WasInit` returns the requested subsystem mask, or the full initialized mask when given `(SdlInitFlags)0`. **Verified against the package** (`samples/Docs/DocsSdl.cs` compares `WasInit((SdlInitFlags)0)` with the union of the eight per-flag queries, observes `Video, Events`, and observes zero after `Quit`). `SdlWindow.Destroy` forwards to `SDL_DestroyWindow` and, like `Dispose`, cannot clear the caller's copy; the window is invalid immediately. **Verified against the package** (the sample resolves a destroyed second window's ID to a null handle and no longer finds it in `GetWindows`); the generated remark's platform-specific visible-removal lag is **Unverified**.

The naming exceptions for generated members are recorded separately: [`sdl.exceptions.md`](sdl.exceptions.md). Struct fields keep their C names (`w`, `h`, `refcount`, `instance_id`), and constants are PascalCase with the prefix stripped.

## Skipped public types

Rows give the reason the type has no entry of its own above. The complete machine-generated list of every public type is in [`sdl.index.md`](sdl.index.md).

| Type | Reason |
| --- | --- |
| `Sdl.Constants` | Generated constant container; documented as a group in the generated bindings table. |
| `Sdl.Joystick`, `Sdl.Mouse`, `Sdl.Render`, `Sdl.Video` | Generated stateless wrapper classes; documented as groups in the generated bindings table. |
| `Sdl.Events`, `Sdl.Gamepad`, `Sdl.Init`, `Sdl.Keyboard`, `Sdl.PInvoke` | Partial classes whose hand-written members have entries above; the generated members are covered by the generated bindings table. |
| `SdlAudioStream`, `SdlCamera`, `SdlCursor`, `SdlGamepad`, `SdlGpuDevice`, `SdlJoystick`, `SdlRenderer`, `SdlTexture`, `SdlWindow` | Generated `[InteropHandle]` handle structs; creation, disposal, and the null contract are covered by the [concept page](../concepts/sdl.md), and each type's instance helpers are summarized in the handle instance helpers row. |
| `SdlAppResult`, `SdlArrayOrder`, `SdlAssertState`, `SdlAsyncIOResult`, `SdlAsyncIOTaskType`, `SdlAudioFormat`, `SdlBitmapOrder`, `SdlBlendFactor`, `SdlBlendOperation`, `SdlCameraPermissionState`, `SdlCameraPosition`, `SdlCapitalization`, `SdlChromaLocation`, `SdlColorPrimaries`, `SdlColorRange`, `SdlColorType`, `SdlColorspace`, `SdlDateFormat`, `SdlDisplayOrientation`, `SdlEnumerationResult`, `SdlEventAction`, `SdlEventType`, `SdlFileDialogType`, `SdlFlashOperation`, `SdlFlipMode`, `SdlFolder`, `SdlGLAttr`, `SdlGamepadAxis`, `SdlGamepadBindingType`, `SdlGamepadButton`, `SdlGamepadButtonLabel`, `SdlGamepadType`, `SdlGlobFlags`, `SdlGpuBlendFactor`, `SdlGpuBlendOp`, `SdlGpuBufferUsageFlags`, `SdlGpuColorComponentFlags`, `SdlGpuCompareOp`, `SdlGpuCubeMapFace`, `SdlGpuCullMode`, `SdlGpuFillMode`, `SdlGpuFilter`, `SdlGpuFrontFace`, `SdlGpuIndexElementSize`, `SdlGpuLoadOp`, `SdlGpuPresentMode`, `SdlGpuPrimitiveType`, `SdlGpuSampleCount`, `SdlGpuSamplerAddressMode`, `SdlGpuSamplerMipmapMode`, `SdlGpuShaderStage`, `SdlGpuStencilOp`, `SdlGpuStoreOp`, `SdlGpuSwapchainComposition`, `SdlGpuTextureFormat`, `SdlGpuTextureType`, `SdlGpuTextureUsageFlags`, `SdlGpuTransferBufferUsage`, `SdlGpuVertexElementFormat`, `SdlGpuVertexInputRate`, `SdlHidBusType`, `SdlHintPriority`, `SdlHitTestResult`, `SdlIOStatus`, `SdlIOWhence`, `SdlInitFlags`, `SdlInitStatus`, `SdlJoystickConnectionState`, `SdlJoystickType`, `SdlKeycode`, `SdlLogCategory`, `SdlLogPriority`, `SdlMatrixCoefficients`, `SdlMessageBoxButtonFlags`, `SdlMessageBoxColorType`, `SdlMessageBoxFlags`, `SdlMouseButtonFlags`, `SdlMouseWheelDirection`, `SdlPackedLayout`, `SdlPackedOrder`, `SdlPathType`, `SdlPenAxis`, `SdlPenDeviceType`, `SdlPenInputFlags`, `SdlPixelFormat`, `SdlPixelType`, `SdlPowerState`, `SdlProcessIO`, `SdlProgressState`, `SdlPropertyType`, `SdlRendererLogicalPresentation`, `SdlSandbox`, `SdlScaleMode`, `SdlScancode`, `SdlSensorType`, `SdlSurfaceFlags`, `SdlSystemCursor`, `SdlSystemTheme`, `SdlTextInputType`, `SdlTextureAccess`, `SdlTextureAddressMode`, `SdlThreadPriority`, `SdlThreadState`, `SdlTimeFormat`, `SdlTouchDeviceType`, `SdlTransferCharacteristics`, `SdlTrayEntryFlags`, `SdlWindowFlags` | Generated enums; declaration and members are in the enum appendix. |
| `SdlAssertData`, `SdlAsyncIOOutcome`, `SdlAtomicInt`, `SdlAtomicU32`, `SdlInitState`, `SdlIOStreamInterface`, `SdlAudioSpec`, `SdlColor`, `SdlFColor`, `SdlPalette`, `SdlPixelFormatDetails`, `SdlPoint`, `SdlFPoint`, `SdlRect`, `SdlFRect`, `SdlSurface`, `SdlCameraSpec`, `SdlDisplayMode`, `SdlDialogFileFilter`, `SdlGuid`, `SdlVirtualJoystickTouchpadDesc`, `SdlVirtualJoystickSensorDesc`, `SdlVirtualJoystickDesc`, `SdlCursorFrameInfo`, `SdlFinger`, `SdlCommonEvent`, `SdlDisplayEvent`, `SdlWindowEvent`, `SdlKeyboardDeviceEvent`, `SdlKeyboardEvent`, `SdlTextEditingEvent`, `SdlTextEditingCandidatesEvent`, `SdlTextInputEvent`, `SdlMouseDeviceEvent`, `SdlMouseMotionEvent`, `SdlMouseButtonEvent`, `SdlMouseWheelEvent`, `SdlJoyAxisEvent`, `SdlJoyBallEvent`, `SdlJoyHatEvent`, `SdlJoyButtonEvent`, `SdlJoyDeviceEvent`, `SdlJoyBatteryEvent`, `SdlGamepadAxisEvent`, `SdlGamepadButtonEvent`, `SdlGamepadDeviceEvent`, `SdlGamepadTouchpadEvent`, `SdlGamepadSensorEvent`, `SdlAudioDeviceEvent`, `SdlCameraDeviceEvent`, `SdlRenderEvent`, `SdlTouchFingerEvent`, `SdlPinchFingerEvent`, `SdlPenProximityEvent`, `SdlPenMotionEvent`, `SdlPenTouchEvent`, `SdlPenButtonEvent`, `SdlPenAxisEvent`, `SdlDropEvent`, `SdlClipboardEvent`, `SdlSensorEvent`, `SdlQuitEvent`, `SdlUserEvent`, `SdlEvent`, `SdlPathInfo`, `SdlGpuViewport`, `SdlGpuTextureTransferInfo`, `SdlGpuTransferBufferLocation`, `SdlGpuTextureLocation`, `SdlGpuTextureRegion`, `SdlGpuBlitRegion`, `SdlGpuBufferLocation`, `SdlGpuBufferRegion`, `SdlGpuIndirectDrawCommand`, `SdlGpuIndexedIndirectDrawCommand`, `SdlGpuIndirectDispatchCommand`, `SdlGpuSamplerCreateInfo`, `SdlGpuVertexBufferDescription`, `SdlGpuVertexAttribute`, `SdlGpuVertexInputState`, `SdlGpuStencilOpState`, `SdlGpuColorTargetBlendState`, `SdlGpuShaderCreateInfo`, `SdlGpuTextureCreateInfo`, `SdlGpuBufferCreateInfo`, `SdlGpuTransferBufferCreateInfo`, `SdlGpuRasterizerState`, `SdlGpuMultisampleState`, `SdlGpuDepthStencilState`, `SdlGpuColorTargetDescription`, `SdlGpuGraphicsPipelineTargetInfo`, `SdlGpuGraphicsPipelineCreateInfo`, `SdlGpuComputePipelineCreateInfo`, `SdlGpuColorTargetInfo`, `SdlGpuDepthStencilTargetInfo`, `SdlGpuBlitInfo`, `SdlGpuBufferBinding`, `SdlGpuTextureSamplerBinding`, `SdlGpuStorageBufferReadWriteBinding`, `SdlGpuStorageTextureReadWriteBinding`, `SdlGpuVulkanOptions`, `SdlHapticDirection`, `SdlHapticConstant`, `SdlHapticPeriodic`, `SdlHapticCondition`, `SdlHapticRamp`, `SdlHapticLeftRight`, `SdlHapticCustom`, `SdlHapticEffect`, `SdlHidDeviceInfo`, `SdlLocale`, `SdlMessageBoxButtonData`, `SdlMessageBoxColor`, `SdlMessageBoxData`, `SdlVertex`, `SdlGpuRenderStateCreateInfo`, `SdlStorageInterface`, `SdlDateTime` | Generated interop structs; field layouts mirror the native headers and are not restated here. `SdlEvent` is documented on the concept page. |
| `SdlMallocFunc`, `SdlCallocFunc`, `SdlReallocFunc`, `SdlFreeFunc`, `SdlCompareCallback`, `SdlCompareCallbackR`, `SdlFunctionPointer`, `SdlAssertionHandler`, `SdlCleanupPropertyCallback`, `SdlEnumeratePropertiesCallback`, `SdlThreadFunction`, `SdlTLSDestructorCallback`, `SdlAudioStreamDataCompleteCallback`, `SdlAudioStreamCallback`, `SdlAudioPostmixCallback`, `SdlClipboardDataCallback`, `SdlClipboardCleanupCallback`, `SdlEGLAttribArrayCallback`, `SdlEGLIntArrayCallback`, `SdlHitTest`, `SdlDialogFileCallback`, `SdlMouseMotionTransformCallback`, `SdlEventFilter`, `SdlEnumerateDirectoryCallback`, `SdlHintCallback`, `SdlAppInitFunc`, `SdlAppIterateFunc`, `SdlAppEventFunc`, `SdlAppQuitFunc`, `SdlMainThreadCallback`, `SdlLogOutputFunction`, `SdlX11EventHook`, `SdlTimerCallback`, `SdlNSTimerCallback`, `SdlTrayCallback` | Generated unmanaged callback delegates; they are `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` and are passed to `PInvoke` members. |

## Full type index

[`sdl.index.md`](sdl.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Sdl --output docs/api/sdl.index.md --enums-output docs/api/sdl.enums.md --command "python docs/tools/gen_type_index.py Brutal.Sdl --output docs/api/sdl.index.md --enums-output docs/api/sdl.enums.md"`.

Full enum member list with values: [`sdl.enums.md`](sdl.enums.md).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| Window, renderer, and event-watch paths behave the same on macOS and Linux as on the observed Windows run. | `Candidates()` is the only OS-dependent managed code; all wrappers call the same SDL entry points. Only Windows was run. | medium |
| Callers must destroy a renderer before its window because the binding destroys nothing implicitly. | Each `Dispose` calls exactly one native destructor and `Quit` only calls `SDL_Quit`. SDL may tolerate the opposite order. | medium |

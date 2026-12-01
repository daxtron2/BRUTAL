# SDL windows, input, and rendering

**Subsystem:** `sdl`
**Libraries:** `Brutal.Sdl` (`Brutal.SdlApi`; add-ons `Brutal.Sdl.Image`, `Brutal.Sdl.Ttf`, `Brutal.Sdl.Mixer`)
**Sample:** [`samples/Docs/DocsSdl.cs`](../../samples/Docs/DocsSdl.cs) pinned to `Ahwoo.Brutal.Sdl@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.Sdl@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Sdl@2026.10.3`: raw package 313 types; comparison 299 package types and nine package-only `[InteropHandle]`-generated `Handle` structs. The 14 compiler-generated fixed buffers are excluded from comparison and listed only in [`sdl.generated-types.md`](../api/sdl.generated-types.md). No checkout type is absent from the package.

## Purpose

`Brutal.Sdl` binds SDL 3 for windowing, input, the event queue, a 2D renderer, joystick and gamepad access, and the SDL Vulkan surface helpers. `Brutal.Sdl` exposes one namespace, `Brutal.SdlApi`. **Verified** (every `.cs` file under `Brutal.Sdl/` declares `namespace Brutal.SdlApi`; `Brutal.Sdl/GlobalUsings.cs` holds only `using` directives).

The bound native version is SDL 3.4.12. The generated constants declare `MajorVersion = 3`, `MinorVersion = 4`, and `MicroVersion = 12`. **Verified** (`Brutal.Sdl/Generated/Sdl.Constants.gen.cs`, `MajorVersion`, `MinorVersion`, `MicroVersion`).

Two layers exist. Generated code under `Brutal.Sdl/Generated/` holds 750 constants, 108 enums, 118 interop structs, 35 unmanaged delegates, 1,190 `[LibraryImport]` entry points, nine handle structs, and the ergonomic wrappers in eight library classes. Hand-written code under `Brutal.Sdl/Manual/` holds the native load, the log helpers, the event-watch bridge, the scancode-name ownership, the Vulkan surface helpers, the gamepad touchpad fix-up, and the exception types. **Verified** (`Brutal.Sdl/Generated/` and `Brutal.Sdl/Manual/` file sets; the counts are file and declaration counts from those directories).

The sample builds and runs against `Ahwoo.Brutal.Sdl@2026.10.3`. It initialized video, reported three video drivers (`windows`, `offscreen`, `dummy`) and one connected display on this run, created a hidden 320x240 window and a `direct3d11` renderer, cleared the target, filled one rectangle, pushed and polled a user event, destroyed a second window, checked `WasInit(0)`, and quit. It also fails native calls on a joined worker to compare SDL error text across threads, and adds and removes the event watch on joined workers while the main thread pumps. **Verified against the package** (`dotnet run samples/Docs/DocsSdl.cs`, exit 0, `ALL CHECKS PASSED`, Windows 10.0.26200). That run verifies package behavior, not checkout behavior: the checkout has no project files. **Verified** (no `.sln` or `.csproj` in the repository root).

## Key types

Every type in this table is in `Brutal.SdlApi`.

| Type | Role | Evidence |
| --- | --- | --- |
| `Sdl` | Static root. Holds the native import name `Dll`, the `Sdl` log category, the callback exception aggregator, and the eight nested library classes. | **Verified** (`Brutal.Sdl/Sdl.cs`, `Sdl.Dll`, `Sdl.TraceLog`, `Sdl.ExceptionAggregator`; `Brutal.Sdl/Generated/Libraries/`) |
| `Sdl.Init` | Subsystem init and quit. Hand-written `Initialize` and `Quit`, plus generated `InitSubSystem`, `QuitSubSystem`, `WasInit`, `IsMainThread`, and app metadata. | **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Init.cs`, `Initialize`, `Quit`; `Brutal.Sdl/Generated/Libraries/Sdl.Init.gen.cs`) |
| `Sdl.Video` | Windows and displays: create and destroy, geometry, flags, fullscreen, OpenGL contexts, ICC profile. | **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, `CreateWindow`, `DestroyWindow`, `GetDisplays`) |
| `Sdl.Render` | 2D renderer and textures: create, draw primitives and textures, present, destroy. | **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Render.gen.cs`, `CreateRenderer`, `RenderClear`, `RenderPresent`, `DestroyRenderer`) |
| `Sdl.Events` | Event pump, poll, wait, push, filter state, and the hand-written event-watch registry. | **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Events.gen.cs`; `Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`) |
| `Sdl.Keyboard`, `Sdl.Mouse`, `Sdl.Joystick`, `Sdl.Gamepad` | Per-device input state and text input. | **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Keyboard.gen.cs`, `Sdl.Mouse.gen.cs`, `Sdl.Joystick.gen.cs`, `Sdl.Gamepad.gen.cs`) |
| `Sdl.Log` | Thin wrappers over `SDL_LogMessage` that escape `%` in caller text. | **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Log.cs`, `Message`, `Escape`) |
| `Sdl.Vulkan` | Instance extension names and surface create/destroy, hand-bound because `SDL_vulkan.h` is outside the generator input. | **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Vulkan.cs`, the class comment and `GetInstanceExtensions`, `CreateSurface`, `DestroySurface`) |
| `SdlWindow`, `SdlRenderer`, `SdlTexture`, `SdlCursor`, `SdlJoystick`, `SdlGamepad`, `SdlAudioStream`, `SdlCamera`, `SdlGpuDevice` | Nine `readonly` handle structs with `[InteropHandle]`, a generated `Handle` property type, `IsNull()`, `IDisposable.Dispose`, and per-type instance helpers. | **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, nine `[InteropHandle]` structs; `Brutal.Sdl/Generated/Sdl.HandleMethods.gen.cs`, the instance members) |
| `SdlEvent` | 128-byte explicit-layout union of every event struct, keyed by `SdlEventType`. | **Verified** (`Brutal.Sdl/Generated/Sdl.Structs.gen.cs`, `SdlEvent`; the sample reads `type` and `user.code`) |
| `SdlException`, `SdlCallbackException` | Failure exception carrying `SDL_GetError` text, and the callback wrapper exception. | **Verified** (`Brutal.Sdl/SdlException.cs`, `FromError`; `Brutal.Sdl/Sdl.cs`, `SdlCallbackException`) |
| `SdlInitFlags`, `SdlWindowFlags`, `SdlEventType`, `SdlScancode` | Generated flag and token enums used by init, window creation, event dispatch, and key lookup. | **Verified** (`Brutal.Sdl/Generated/Enums/SdlInitFlags.gen.cs`, `SdlWindowFlags.gen.cs`, `SdlEventType.gen.cs`, `SdlScancode.gen.cs`) |
| `CustomStringMarshaller` | UTF-8 marshaller for `string` parameters and returns that preserves a native null pointer. | **Verified** (`Brutal.Sdl/CustomStringMarshaller.cs`, `ManagedToUnmanagedIn`, `ManagedToUnmanagedOut`) |

## Lifecycle

1. Touch any `Sdl` member. The `PInvoke` static constructor installs a `NativeLibrary.SetDllImportResolver` delegate on the `Brutal.Sdl` assembly, so the resolver is registered before any `[LibraryImport]` in that assembly resolves. **Verified** (`Brutal.Sdl/Manual/Sdl.PInvoke.cs`, `PInvoke` static constructor).
2. The resolver maps the import name `SDL3` to the first loadable candidate, caching the handle. Windows tries `SDL3.dll` then `SDL3`, macOS tries `libSDL3.dylib` then `SDL3`, and other platforms try `libSDL3.so.0`, `libSDL3.so`, then `SDL3`. Every failed candidate contributes its OS error text to a final `DllNotFoundException`. **Verified** (`Brutal.Sdl/Manual/Sdl.PInvoke.cs`, `Resolve`, `Candidates`; `Brutal.Sdl/Sdl.cs`, `Dll`).
3. Call `Sdl.Init.Initialize(flags)`. It forwards to `SDL_Init` and throws `SdlException` with the `SDL_GetError` text when the native call returns zero. There is no idempotence guard and no managed flag of its own. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Init.cs`, `Initialize`; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `Init`).
4. Optionally call `Sdl.Init.InitSubSystem(flags)` for a later subsystem, and `Sdl.Init.WasInit(flags)` to read the initialized mask. `WasInit(flags)` returns the status of the requested subsystems, and returns all initialized subsystems when given zero. **Verified against the package** (`Brutal.Sdl/Generated/Libraries/Sdl.Init.gen.cs`, `InitSubSystem`, `WasInit`; the sample compares `WasInit((SdlInitFlags)0)` with the union of the eight per-flag queries, observes `Video, Events`, and observes zero after `Quit`).
5. Query hardware with `Sdl.Video.GetNumVideoDrivers`, `Sdl.Video.GetVideoDriver(index)`, `Sdl.Video.GetCurrentVideoDriver`, and `Sdl.Video.GetDisplays`. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, those members).
6. Create a window with `Sdl.Video.CreateWindow(title, w, h, flags)`. The wrapper throws `SdlException` instead of returning a null handle. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, `CreateWindow`; the sample creates `DocsSdl` at 320x240 with `SdlWindowFlags.Hidden`).
7. Create a renderer with `Sdl.Render.CreateRenderer(window, name)`, passing `null` to let SDL choose the driver. It throws `SdlException` on failure. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Render.gen.cs`, `CreateRenderer`; the sample observes `direct3d11`).
8. Draw with `SetRenderDrawColor`, `RenderClear`, `RenderFillRect`, and `RenderPresent`. Each returns `bool` for the native success flag. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Render.gen.cs`, those members; the sample asserts all four).
9. Pump each frame with `Sdl.Events.PumpEvents()` and drain with `Sdl.Events.PollEvent(out SdlEvent)` or the pointer overload. Both call `ExceptionAggregator.CheckExceptions()` after the native call, so a callback exception surfaces on the pumping thread. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Events.gen.cs`, `PumpEvents`, `PollEvent(SdlEvent*)`; `Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `PollEvent(out SdlEvent)`). A watch may be added and removed on another thread: the sample adds its watch on one joined worker, observes the callback on the pumping main thread, and removes it on a second joined worker. **Verified against the package** (`samples/Docs/DocsSdl.cs`, `the event watch added by another thread observed the user event`, `the removed event watch observed no further events`).
10. Destroy the renderer and window. Each handle's `Dispose` forwards to its native destructor once, and is a no-op when the handle is null. **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, `SdlRenderer.Dispose`, `SdlWindow.Dispose`; the sample calls both). `SdlWindow.Destroy` invalidates the window immediately: after destroying a second window, the sample resolves its ID to a null handle and no longer finds it in `GetWindows`. **Verified against the package** (`samples/Docs/DocsSdl.cs`, `Destroy invalidates the window handle immediately`, `the destroyed window is absent from GetWindows after PumpEvents`).
11. Call `Sdl.Init.Quit()`. It removes every managed event watch from SDL, frees each watch's `GCHandle`, discards pending callback exceptions, then calls `SDL_Quit`. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Init.cs`, `Quit`; `Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `ClearWatches`; `Brutal.Sdl/Sdl.cs`, `ExceptionAggregator.Clear`).

The sample follows steps 1, 3, 5, 6, 7, 8, 9, 10, and 11, and asserts `WasInit(Video)` and `WasInit(0)` are empty after `Quit`. **Verified against the package** (`samples/Docs/DocsSdl.cs`; `dotnet run` output).

The sample's `SKIPPED` branches for a missing native library, a failed video init, and a failed renderer creation are exercised by removing `SDL3.dll` from the run output, setting `SDL_VIDEODRIVER=__brutal_missing__`, and setting `SDL_RENDER_DRIVER=__brutal_missing__`; each exits 0 with a `SKIPPED` line. **Verified against the package** (three forced Windows runs). The `GetDisplays` failure and zero-display branches are not exercised: the `windows`, `offscreen`, and `dummy` drivers all report one display on this host, so those branches need a no-display platform.

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [interop](interop.md) | Every handle struct carries `[InteropHandle]`, which supplies the nested `Handle` value type and `IsNull()`. Handle structs implement `IDisposable` and forward `Dispose` to a native destructor. | **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, `SdlWindow`; [`generated-types`](generated-types.md), the `[InteropHandle]` mechanism) |
| Uses [logging](logging.md) | `Sdl.TraceLog` is a `LogCategory.Make("Sdl")`, and every generated `PInvoke` wrapper calls `Sdl.TraceLog.Trace()` before the native call. `ExceptionAggregator.Push` logs the wrapped exception at error level. | **Verified** (`Brutal.Sdl/Sdl.cs`, `TraceLog`; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `Init`; `Brutal.Sdl/Sdl.cs`, `Push`) |
| Counterpart of [glfw](glfw.md) | Both bind a windowing library, but SDL also owns the event queue, the renderer, gamepads, and the Vulkan surface helper. There is no managed window object, no C# event per window, and no per-window callback cache. | **Verified** (`Brutal.Sdl/Manual/` has no window class; events are read from `SdlEvent`) |
| Used by `Brutal.Sdl.Image`, `.Ttf`, `.Mixer` | The add-on packages import `Brutal.SdlApi` to reuse the handles and the shared native surface. Those pages are not written yet. | **Verified** (`Brutal.Sdl.Image/GlobalUsings.cs`, `Brutal.Sdl.Ttf/GlobalUsings.cs`, `Brutal.Sdl.Mixer/GlobalUsings.cs`; `docs/OUTLINE.md` row 18) |
| Feeds Vulkan | `Sdl.Vulkan.GetInstanceExtensions` returns the required instance extension names, and `Sdl.Vulkan.CreateSurface` returns a raw `VkSurfaceKHR` as `nint`. The [vulkan](vulkan.md) page documents the instance and surface path. | **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Vulkan.cs`) |

## Constraints and gotchas

- `SdlInitFlags` is `[Flags]` over `uint` and declares only eight members: `Audio`, `Camera`, `Events`, `Gamepad`, `Haptic`, `Joystick`, `Sensor`, and `Video`. There is no `Timer` member and no zero member, so a zero mask must be written `(SdlInitFlags)0`. **Verified** (`Brutal.Sdl/Generated/Enums/SdlInitFlags.gen.cs`).
- A handle struct is `readonly` and copyable. `Dispose` destroys the native object but cannot clear the caller's copy, so a second `Dispose` on the same value, or on a copy of it, frees the native object twice. The generated `Destroy` doc comment states the same rule. **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, `public readonly unsafe partial struct SdlWindow`, `Dispose` performs no reset; `Brutal.Sdl/Generated/Sdl.HandleMethods.gen.cs`, `SdlWindow.Destroy` remark).
- Dispose is a no-op only for a default handle. `SdlRenderer.Dispose` returns early on `IsNull()`, and the sample confirms a `default(SdlRenderer)` dispose does not throw. **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, `Dispose`; the sample's `Dispose on a default handle is a no-op` check).
- The binding keeps no registry of windows, renderers, or textures. Nothing is destroyed implicitly by another handle's `Dispose`, and `Sdl.Init.Quit` only calls `SDL_Quit`. Destroy in reverse creation order yourself. **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, each `Dispose` calls one destructor; `Brutal.Sdl/Manual/Libraries/Sdl.Init.cs`, `Quit`).
- `SdlWindow.Destroy` invalidates the handle immediately: the sample resolves the destroyed window's ID to a null handle and no longer finds it in `GetWindows`. The generated remark adds that on some platforms the visible window may stay on screen until the event loop is pumped again; that deferred case is not observed on Windows, where the sample's `PumpEvents` does not change the window list. **Verified against the package** for immediate invalidation (`samples/Docs/DocsSdl.cs`, `Destroy invalidates the window handle immediately`); the platform-specific visible lag remains **Unverified** (`Brutal.Sdl/Generated/Sdl.HandleMethods.gen.cs`, `SdlWindow.Destroy` remark).
- `Sdl.Render.CreateRenderer` declares `string name` as non-nullable even though SDL accepts NULL to pick a driver. The custom marshaller turns a null `string` into a null pointer, so pass `null!`. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Render.gen.cs`, `CreateRenderer`; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `_CreateRenderer` uses `CustomStringMarshaller`; `Brutal.Sdl/CustomStringMarshaller.cs`, `FromManaged`).
- Every generated library wrapper converts the C bool (a `byte`) to `bool` with `!= 0`, and handle-returning callers compare `IsNull()`. A failure is reported by `SdlException` only in the ergonomic factories such as `CreateWindow` and `CreateRenderer`. Boolean-returning wrappers such as `ShowWindow` return `false` and leave the error text in `SDL_GetError`. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, `ShowWindow`; `Brutal.Sdl/Generated/Libraries/Sdl.Render.gen.cs`, `CreateRenderer`).
- `SdlException.FromError(context)` copies `SDL_GetError` immediately, and the text is per-thread: a caller on another thread sees only its own error, never the failing thread's. The message is `context` alone when SDL reports no error, otherwise `context: <sdl error>`. **Verified** (`Brutal.Sdl/SdlException.cs`, `FromError`; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `GetError` returns `string?`). **Verified against the package** (`samples/Docs/DocsSdl.cs`: a joined worker failed `SDL_GetWindowSize` and read `Invalid window`; the main thread's error text was empty at that point; its own failing `SDL_GetDisplayName` produced `Invalid display`; `FromError("probe")` matched each thread's own text; and the worker's text was unchanged after the main-thread failure).
- An exception thrown by an event watch, event filter, or log callback never unwinds across native code. The bridge catches it, wraps it in `SdlCallbackException`, logs it immediately, and stores up to 16 entries. The next pump point throws the single exception, or an `AggregateException` when several or dropped entries exist. **Verified** (`Brutal.Sdl/Sdl.cs`, `ExceptionAggregator.MaxRetained`, `Push`, `CheckExceptions`; `Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `EventWatchTrampoline`).
- `Sdl.Init.Quit` calls `ExceptionAggregator.Clear`, so callback exceptions parked between the last pump and `Quit` are discarded rather than thrown. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Init.cs`, `Quit`; `Brutal.Sdl/Sdl.cs`, `Clear`).
- Event watches are keyed by the managed delegate instance. Adding the same delegate twice is a no-op, and removal requires the same instance because SDL matches on the function pointer and the `GCHandle` userdata. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `Watches`, `AddEventWatch`, `RemoveEventWatch`). Adding and removing a watch from a thread that does not pump works: the sample registers on one joined worker, observes the callback on the pumping main thread, then removes on another joined worker, after which no further callback fires. **Verified against the package** (`samples/Docs/DocsSdl.cs`, `the event watch added by another thread observed the user event`, `the removed event watch observed no further events`).
- The single event-watch trampoline returns `1` when the delegate is missing or throws, so a watch never blocks an event by accident. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `EventWatchTrampoline`).
- `Sdl.Log` escapes `%` as `%%` before handing text to the variadic `SDL_LogMessage`, which is bound at fixed arity with the custom UTF-8 marshaller and no variadic arguments. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Log.cs`, `Escape`; `Brutal.Sdl/Manual/Sdl.PInvoke.cs`, `_LogMessage`, `LogMessage`).
- `Sdl.Keyboard.SetScancodeName` copies the name into unmanaged memory that SDL keeps without copying. Replacing a scancode's name frees the previous buffer. Names set this way live until replaced or the process exits. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Keyboard.cs`, `ScancodeNames`, `SetScancodeName`).
- `Sdl.Gamepad.GetGamepadTouchpadFinger` pre-zeroes `x`, `y`, and `pressure` because SDL leaves the out-pointers untouched on failure. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Gamepad.cs`, `GetGamepadTouchpadFinger`).
- `Sdl.Video.GetDisplays` copies the native `SDL_malloc` buffer into a managed array and frees it with `SDL_free` in a `finally`. The returned array owns nothing native. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, `GetDisplays`).
- `Sdl.Vulkan.GetInstanceExtensions` returns names from a buffer owned by SDL and must not be freed. The managed wrapper copies them into `string[]` and never frees the native pointer. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Vulkan.cs`, `GetInstanceExtensions`; the ownership wording is a source comment and is **Unverified**).
- `Sdl.Vulkan.CreateSurface` and `DestroySurface` pass a null allocator, so the surface is allocated by SDL's default allocator and freed by `SDL_Vulkan_DestroySurface`. `CreateSurface` throws on a zero return. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Vulkan.cs`, `CreateSurface`, `DestroySurface`).
- Some generated accessors return borrowed handles whose native object another call owns: `Sdl.Video.GetWindows` elements, `GetWindowFromID`, `GetWindowParent`, `GetGrabbedWindow`, `GLGetCurrentWindow`, `Sdl.Render.GetRenderer`, `GetRenderWindow`, `GetRenderTarget`, `GetRendererFromTexture`, `GetGpuRendererDevice`, `Sdl.Mouse.GetCursor`, `GetDefaultCursor`, `GetMouseFocus`, `Sdl.Keyboard.GetKeyboardFocus`, `Sdl.Gamepad.GetGamepadFromID`, `GetGamepadFromPlayerIndex`, `GetGamepadJoystick`, `Sdl.Joystick.GetJoystickFromID`, `GetJoystickFromPlayerIndex`, and `Sdl.Events.GetWindowFromEvent`. Disposing one of these frees a resource the call does not own. **Verified** (`Brutal.Sdl/Generated/Libraries/Sdl.Video.gen.cs`, `GetWindows`; `Brutal.Sdl/Generated/Libraries/Sdl.Render.gen.cs`, `GetGpuRendererDevice`; the same generated remark appears on the 19 accessors in `Sdl.Events.gen.cs`, `Sdl.Gamepad.gen.cs`, `Sdl.Joystick.gen.cs`, `Sdl.Keyboard.gen.cs`, `Sdl.Mouse.gen.cs`, `Sdl.Render.gen.cs`, and `Sdl.Video.gen.cs`).
- Only eight SDL headers have ergonomic wrapper classes: Init, Video, Render, Events, Keyboard, Mouse, Joystick, and Gamepad. Everything else, including audio, timers, hints, and message boxes, is reachable only through the raw `Sdl.PInvoke` surface. **Verified** (`Brutal.Sdl/Generated/Libraries/` file list; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs` contains 1,190 imports including `SetHint`, `ShowSimpleMessageBox`, and `GetVersion`).
- `Sdl.PInvoke.RenderClear` and every other wrapper call `Sdl.TraceLog.Trace()` before the native call. A trace-enabled logger therefore logs one line per SDL call. **Verified** (`Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `RenderClear`, `CreateWindow`).
- Most SDL entry points are documented main-thread only. The binding adds no thread affinity check, and only `Sdl.Events` guards its managed watch map with a lock. **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Events.cs`, `WatchLock`; no other lock in `Brutal.Sdl/Manual/`). The main-thread requirement itself is a generated doc comment and is **Unverified** (`Brutal.Sdl/Generated/Libraries/Sdl.Init.gen.cs`, `InitSubSystem` threadsafety).
- A hidden window is enough to create a renderer. The sample uses `SdlWindowFlags.Hidden` and still obtains a `direct3d11` renderer with a 320x240 output size. **Verified against the package** (`dotnet run samples/Docs/DocsSdl.cs`).
- Window and event identifiers are `uint`. `SdlEvent.user.code` is an `int` that SDL does not interpret, so the caller defines its meaning. **Verified** (`Brutal.Sdl/Generated/Sdl.Structs.gen.cs`, `SdlUserEvent`, `SdlWindowEvent`).

## Naming coverage

| Bucket | Count | Basis |
| --- | ---: | --- |
| Validated against a native name | 0 | Generated SDL imports have no explicit native-name field. |
| Matched by a rule only | 5,196 | Generated symbols accepted by `check_names.py`. |
| Exempt, other | 0 | None. |
| **Denominator** | **5,196** | Generated source symbols. |

None of the 5,196 rule-matched symbols has independent native-name validation.
The SDL field rule is `^[A-Za-z_][A-Za-z0-9_]*$`. It accepts C and snake_case names such as `reserved`, `interface_protocol`, and `type`, with an ASCII letter or underscore first. It fails a leading digit, hyphen, space, dot, non-ASCII character, or empty name. **Verified** (`docs/tools/check_names.py`, Sdl rule; `docs/api/sdl.exceptions.md`, 0 exceptions).

## Minimal example

```csharp
Sdl.Init.Initialize(SdlInitFlags.Video);
try
{
    using var window = Sdl.Video.CreateWindow("DocsSdl", 320, 240, SdlWindowFlags.Hidden);
    var renderer = Sdl.Render.CreateRenderer(window, null!);
    try
    {
        renderer.SetRenderDrawColor(32, 64, 128, 255);
        renderer.RenderClear();
        renderer.RenderPresent();

        Sdl.Events.PumpEvents();
        while (Sdl.Events.PollEvent(out _))
        {
        }
    }
    finally
    {
        renderer.Dispose();
    }
}
finally
{
    Sdl.Init.Quit();
}
```

The full sample also reads the drivers and displays, checks the window title and size round trip, destroys a second window and checks its ID and `GetWindows` entry, fails native calls on a joined worker to compare thread-local error text, adds and removes the event watch on joined workers, fills a rectangle, pushes and watches a user event, and asserts `WasInit(Video)` and `WasInit(0)` after `Quit`: [`samples/Docs/DocsSdl.cs`](../../samples/Docs/DocsSdl.cs). **Verified against the package** (`dotnet build` and `dotnet run`, exit 0).

## Related pages

- [interop](interop.md)
- [logging](logging.md)
- [generated types](generated-types.md)
- [glfw](glfw.md)
- [sdl API](../api/sdl.md)
- [sdl type index](../api/sdl.index.md)
- [sdl enum members](../api/sdl.enums.md)

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The window, renderer, and event-watch paths behave the same on macOS and Linux as on the observed Windows run. The only platform-specific managed code is the candidate file-name list in the resolver. | `Candidates()` names one set per OS; all other wrappers call the same SDL entry points. Only Windows was run. | medium |
| Callers must destroy a renderer before its window because the binding destroys nothing implicitly. | Each `Dispose` calls exactly one native destructor and `Quit` only calls `SDL_Quit`. Real SDL may tolerate the opposite order; the binding gives no guarantee either way. | medium |

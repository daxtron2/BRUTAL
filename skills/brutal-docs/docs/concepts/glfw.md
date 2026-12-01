# GLFW windows and input

**Subsystem:** `glfw`
**Libraries:** `Brutal.Glfw` (`Brutal.GlfwApi` and platform sub-namespaces)
**Sample:** [`samples/Docs/DocsGlfw.cs`](../../samples/Docs/DocsGlfw.cs) pinned to `Ahwoo.Brutal.Glfw@2026.10.5`

**Verification scope:** both (source and `Ahwoo.Brutal.Glfw@2026.10.5`)
**Package differences:** Pinned `Ahwoo.Brutal.Glfw@2026.10.5`: none at the public type level. The package carries two extra compiler-generated fixed-buffer structs inside `GlfwGamepadState`, `.<Axes>e__FixedBuffer` and `.<Buttons>e__FixedBuffer`, which have no source declaration. No package type is absent from the checkout index.

## Purpose

`Brutal.Glfw` binds native GLFW 3.5.1 and wraps it in a managed object model. The library creates windows and OpenGL or OpenGL ES contexts, reports window and monitor state, routes keyboard, mouse, cursor, joystick, and file-drop events to C# events, and supplies the Vulkan instance extensions and surface helper that a window needs. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow`; `Brutal.Glfw/Generated/Libraries/Glfw.Vulkan.gen.cs`, `VulkanSupported`, `GetRequiredInstanceExtensions`; `Brutal.Glfw/Manual/Libraries/Glfw.Vulkan.cs`, `CreateWindowSurface`).

The package's own notice names GLFW 3.5.1 from the RocketWerkz fork, which adds trackpad gesture, scroll detail, and macOS desktop video mode patches. **Verified** (`Brutal.Glfw/LICENSES/BRUTAL-GLFW-THIRD-PARTY-NOTICES.txt`, "Version 3.5.1"). The native build is reachable through generated constants `GLFW_VERSION_MAJOR`, `GLFW_VERSION_MINOR`, `GLFW_VERSION_REVISION`, set to 3, 5, and 1. **Verified** (`Brutal.Glfw/Generated/Glfw.Constants.gen.cs`, `GLFW_VERSION_MAJOR`).

Two layers exist. Generated code covers constants, enums, interop structs, unmanaged delegates, and one wrapper per native function. Hand-written code covers the lifetime and event model on top. **Verified** (`Brutal.Glfw/Generated/`, `Brutal.Glfw/Manual/`, `Brutal.Glfw/Glfw.cs`).

The sample in `samples/Docs/DocsGlfw.cs` builds and runs against `Ahwoo.Brutal.Glfw@2026.10.5`, `Ahwoo.Brutal.Core@2026.10.4`, and `Ahwoo.Brutal.Numerics@2026.10.2`. It initialized GLFW 3.5.1, read the required Vulkan extensions, created a hidden window, polled events, and closed the window. **Verified** (`dotnet build samples/Docs/DocsGlfw.cs` and `dotnet run samples/Docs/DocsGlfw.cs`, exit 0, `ALL CHECKS PASSED`). The extended sample also resizes two live hidden windows and observes their size callbacks, disposes one window, and checks that the surviving window keeps receiving callbacks while the destroyed window's size and position handlers stay silent. After `Terminate` it calls `DefaultWindowHints` and checks that the resulting `NotInitialized` error reaches the still-registered `ErrorCallback`. **Verified** (`samples/Docs/DocsGlfw.cs`, the "Window callbacks and destroy" and "Teardown" sections). Behavior confirmed by a run is verified against those packages on Windows, not against this checkout. The checkout has no project files. **Verified** (no `.sln` or `.csproj` at the repository root).

## Key types

| Type | Role | Source |
| --- | --- | --- |
| `Glfw` | Static entry point: native load, lifecycle guards, error and allocator callbacks, window factory, event pump, static input and monitor helpers. | **Verified** (`Brutal.Glfw/Glfw.cs`, `Glfw`; `Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `CreateWindow`, `PollEvents`) |
| `GlfwWindow` | Class owning one native window. Caches state, wires twenty native callbacks to C# events, disposes the window. | **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow`) |
| `GlfwWindow.CreateInfo` | Required title and size, optional monitor and share window, for `CreateWindow`. | **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow.CreateInfo`) |
| `GlfwMonitor` | Readonly handle struct for one monitor: position, size, content scale, video modes, gamma ramp. | **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Monitor.cs`, `GlfwMonitor`; `Brutal.Glfw/Generated/Libraries/Glfw.Monitor.gen.cs`, `GlfwMonitor`) |
| `GlfwCursor` | Handle struct for a standard or custom cursor, destroyed through `Dispose`. | **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Cursor.cs`, `GlfwCursor`) |
| `GlfwGammaRampView` | Ref struct borrowing three monitor gamma channel spans. | **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Monitor.cs`, `GlfwGammaRampView`) |
| `ExceptionAggregator` | Collects exceptions thrown by native callbacks and rethrows them at `Glfw.PollEvents`. | **Verified** (`Brutal.Glfw/Glfw.cs`, `ExceptionAggregator`, `Glfw.PollEvents` in `Manual/Libraries/Glfw.Window.cs`) |
| `CustomStringMarshaller` | UTF-8 string marshaller that preserves a native null pointer instead of converting it to an empty string. | **Verified** (`Brutal.Glfw/CustomStringMarshaller.cs`, `CustomStringMarshaller`) |
| `GlfwWindowHint`, `GlfwWindowAttribute`, `GlfwKey`, `GlfwMouseButton`, `GlfwCursorMode`, `GlfwErrorCode` | Generated enums for hints, attributes, keys, buttons, cursor modes, and errors. | **Verified** (`Brutal.Glfw/Generated/Enums/`, the enum files) |
| `Glfw*Callback` | Managed callback delegates raised by the window and library bridges. | **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Input.cs`, `GlfwInput` delegates; `Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, window delegates) |

## Lifecycle

1. Touch any `Glfw` member. The static constructor loads `glfw3` on Windows or `glfw` elsewhere from the assembly directory, installs a `DllImportResolver` for the assembly, and registers the native error callback. **Verified** (`Brutal.Glfw/Glfw.cs`, `Glfw` static constructor).
2. Optionally install an allocator with `Glfw.InitAllocator`, which roots the three delegates for the process lifetime, and set pre-init hints with `Glfw.SetInitHint`. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `InitAllocator`; `Brutal.Glfw/Generated/Libraries/Glfw.Initialization.gen.cs`, `SetInitHint`).
3. Call `Glfw.Init()`. It returns `true` immediately when already initialized, and registers the monitor and joystick bridges only when the native call succeeds. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `Init`).
4. Set window hints. `DefaultWindowHints()` resets them, then `WindowHint(hint, int)` or `WindowHint(hint, string)` sets the ones the window needs. Hints persist until changed or the library terminates. **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Window.gen.cs`, `DefaultWindowHints`, `WindowHint`).
5. Build a `GlfwWindow.CreateInfo` and call `Glfw.CreateWindow(info)`. The constructor throws `InvalidOperationException` carrying the GLFW error code and description when the native window is null. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `CreateWindow`, `GlfwWindow(CreateInfo)`).
6. Attach handlers to the window events, and optionally to `Glfw.ErrorCallback`, `Glfw.MonitorCallback`, and `Glfw.JoystickCallback`. The native bridges stay pinned in the window's `GCHandle` array for its lifetime. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `_callbackHandles`, `GlfwWindow(CreateInfo)`).
7. Process events each frame with `Glfw.PollEvents()`, or block with `Glfw.WaitEvents()` or `Glfw.WaitEventsTimeout(seconds)`. `PollEvents` rethrows any exception a handler raised. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `PollEvents`; `Brutal.Glfw/Generated/Libraries/Glfw.Window.gen.cs`, `WaitEvents`, `WaitEventsTimeout`; `Brutal.Glfw/Glfw.cs`, `ExceptionAggregator.CheckExceptions`).
8. Read window state from the cached properties, or call `GlfwWindow.Refresh()` to re-query all of it after native-driven changes that produced no callback. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `Refresh`, the cached properties).
9. Dispose each window and cursor. `GlfwWindow.Dispose` destroys the native window and frees the callback handles. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `Dispose`; `Brutal.Glfw/Manual/Libraries/Glfw.Cursor.cs`, `Dispose`).
10. Call `Glfw.Terminate()`. A later use requires a fresh successful `Init`. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `Terminate`, `Init`).

The sample follows steps 1, 3, 4, 5, 7, 9, and 10. It creates a hidden 320x240 window with `GlfwWindowHint.Visible` false and `GlfwWindowHint.ClientApi` set to `Constants.GLFW_NO_API`, polls twice, resizes that window and a second hidden window to confirm their size callbacks fire, disposes the first window, and confirms that pumping events for the second window does not reach the disposed window's size or position handlers. It then disposes the second window, terminates, and calls `Glfw.DefaultWindowHints()` to confirm that a native call made after termination reports `NotInitialized` through the still-registered error callback. **Verified** (`samples/Docs/DocsGlfw.cs`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [core](core.md) | `GlfwWindow`, `GlfwCursor`, and `GlfwMonitor` implement `Brutal.INullable`, and `Glfw.Constants.GLFW_TRUE` is the comparison value for boolean natives. | **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow : IDisposable, INullable`; `Brutal.Glfw/Generated/Libraries/Glfw.Vulkan.gen.cs`, `VulkanSupported`) |
| Uses [numerics](numerics.md) | Window, monitor, and callback coordinates are `int2`, `double2`, and `float2`. | **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Input.cs`, `GlfwCursorPosCallback`; `Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `OnContentScale`; the sample builds `new int2(320, 240)`) |
| Uses [logging](logging.md) | `Glfw.Log` is a `LogCategory` named `Glfw`, and every `PInvoke` wrapper calls `Log.Trace()` before the native call. | **Verified** (`Brutal.Glfw/Glfw.cs`, `Glfw.Log`; `Brutal.Glfw/Generated/Glfw.PInvoke.gen.cs`, `PInvoke.Init`) |
| Used by ImGui backends | `Brutal.ImGui.Backends.GlfwBackend` imports `Brutal.GlfwApi` and drives GLFW windows. The [imgui](imgui.md) page documents the backend. | **Verified** (`Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.cs`, `using Brutal.GlfwApi`) |
| Counterpart of Vulkan | `Glfw.GetRequiredInstanceExtensions` supplies the instance extension names, and `Glfw.CreateWindowSurface` creates a `VkSurfaceKHR` for a window with no client API. The [vulkan](vulkan.md) page documents the instance and surface path. | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Vulkan.gen.cs`, `GetRequiredInstanceExtensions`; `Brutal.Glfw/Manual/Libraries/Glfw.Vulkan.cs`, `CreateWindowSurface`; the sample prints `VK_KHR_surface` and `VK_KHR_win32_surface`) |

## Constraints and gotchas

- Window properties read cached fields, not native state. `Position`, `Size`, `FramebufferSize`, `ContentScale`, `CursorPos`, `Opacity`, `ShouldClose`, `IsMaximised`, `IsIconified`, `IsFocused`, and `Visible` change only when a native callback fires or `Refresh()` runs. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow` fields, `Refresh`).
- The `Position`, `Size`, and `CursorPos` setters return early when the assigned value equals the cached value. A stale cache therefore suppresses the native call. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `Position`, `Size`, `CursorPos`).
- The `Title` setter re-reads the native title after setting, while the `Position` and `Size` setters do not re-read. Their caches update only from the native callbacks. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `Title`, `Position`, `Size`).
- `AspectRatio` derives both directions from `FramebufferSize`, not from a stored ratio. When the framebuffer height is zero the getter returns `0f` and the setter sends a zero numerator and denominator. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `AspectRatio`).
- `SetIcon(int count, GlfwImage image)` takes one image by value and passes its address with `count`. Passing a count above one reads beyond that single image. Pass one image and let GLFW scale it. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `SetIcon`).
- Exceptions thrown by event handlers never reach native code. Each bridge catches `Exception`, pushes it to `Glfw.ExceptionAggregator`, and `Glfw.PollEvents` throws the collected exception or an `AggregateException` on the polling thread. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow(CreateInfo)`, `PollEvents`; `Brutal.Glfw/Glfw.cs`, `ExceptionAggregator`).
- `Init` and `Terminate` are guarded by a plain `Initialized` flag with no synchronization, so concurrent calls race. GLFW documents both as main-thread calls. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `Initialized`, `Init`, `Terminate`).
- `InitAllocator` appends the three delegates to a static list that is never pruned, by design, so an installed allocator cannot become a dangling pointer during the init cycle. The retained set stays bounded only because installing an allocator is normally a once-per-process action. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `AllocatorCallbacks`, `InitAllocator` comment).
- The static constructor asserts that the resolved library name is `glfw`. The Windows load uses the file name `glfw3`, while the resolver expects the `[LibraryImport]` name `glfw`. **Verified** (`Brutal.Glfw/Glfw.cs`, static constructor `Debug.Assert`; `Brutal.Glfw/Glfw.cs`, `Dll`).
- A created window does not make its context current. Creation calls only `glfwCreateWindow`, so `GlfwWindow.MakeContextCurrent()` must run before GL calls on that thread. **Verified** (`Brutal.Glfw/Generated/Glfw.PInvoke.gen.cs`, `PInvoke.CreateWindow`; `Brutal.Glfw/Generated/Libraries/Glfw.Window.gen.cs`, `MakeContextCurrent`).
- `GlfwWindow.WaitForWindow` blocks indefinitely in `WaitEvents` until the framebuffer has a non-zero size on both axes. It is meant for waiting out an iconified window. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `WaitForWindow`).
- `Glfw.Clipboard` returns `null` rather than an empty string when the clipboard is empty, not UTF-8 convertible, or the call fails. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Input.cs`, `Clipboard`; `Brutal.Glfw/CustomStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`). The sample reads a 36-character clipboard.
- `GetMonitors` and `VideoModes` return spans over native memory owned by GLFW. They are valid only while that native storage lives, so copy them before the library terminates. **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Monitor.gen.cs`, `GetMonitors`, `VideoModes` construct spans over native pointers). The lifetime wording in the generated remarks is **Unverified** (`Brutal.Glfw/Generated/Libraries/Glfw.Monitor.gen.cs`, `GetMonitors` doc comment).
- `Glfw.Cursor` has no finalizer, so a cursor that is never disposed stays alive for the process. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Cursor.cs`, `GlfwCursor`).
- A second `GlfwWindow.Dispose` destroys nothing because the handle is already null, but it still walks and frees the callback handles. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `Dispose`).
- `Glfw.CreateWindowSurface` returns the raw `VkResult` and does not throw. A window used for Vulkan must be created with `GlfwWindowHint.ClientApi` set to `GLFW_NO_API`. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Vulkan.cs`, `CreateWindowSurface`).
- Window creation fails when only the Microsoft GDI software OpenGL implementation is available. **Unverified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `CreateWindow` remark).
- Key scancodes are platform- or machine-specific, and keys without a GLFW token report `GlfwKey.Unknown`. **Unverified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `OnKey` remark).
- The platform extension classes exist in every build. The generated comments state that calling one on a native build without that backend raises `EntryPointNotFoundException`. **Unverified** (`Brutal.Glfw/Generated/Libraries/Glfw.Native.Win32.gen.cs`, `GetWin32Adapter` remark).
- The error callback registered by the static constructor is never cleared, and the wrapper has no remove path. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, static constructor, `SetErrorCallback`). Native persistence of the callback across `Terminate` is **Verified** (`samples/Docs/DocsGlfw.cs`, calls `Glfw.DefaultWindowHints()` after `Glfw.Terminate()` and observes a `NotInitialized` error event through `Glfw.ErrorCallback`).
- All sample evidence is from Windows with the Win32, WGL, Null, EGL, and OSMesa backends: `VersionString` reported `3.5.1 Win32 WGL Null EGL OSMesa VisualC DLL` and the required extensions were `VK_KHR_surface` and `VK_KHR_win32_surface`. Linux, macOS, and Wayland behavior is not exercised. **Verified against the package** (`dotnet run samples/Docs/DocsGlfw.cs` output). Extrapolation to other platforms is **Inferred** and listed below.

## Minimal example

```csharp
static void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}");
    if (!condition)
        Environment.ExitCode = 1;
}

var errorEvents = new List<string>();
Glfw.ErrorCallback += (code, description) => errorEvents.Add($"{code}: {description}");

var initialized = Glfw.Init();
Check("Glfw.Init() returns true", initialized);

var version = Glfw.Version;
Console.WriteLine($"Version: {version.Major}.{version.Minor}.{version.Revision}");
Check("Version.Major is 3", version.Major == 3);

unsafe
{
    var extensions = Glfw.GetRequiredInstanceExtensions(out var count);
    Check("GetRequiredInstanceExtensions count > 0", count > 0);
    for (var i = 0; i < count; i++)
    {
        var name = Marshal.PtrToStringAnsi((nint)extensions[i]) ?? string.Empty;
        Console.WriteLine($"  extension[{i}]: {name}");
        Check($"extension[{i}] is not empty", name.Length > 0);
    }
}

Glfw.DefaultWindowHints();
Glfw.WindowHint(GlfwWindowHint.Visible, Glfw.Constants.GLFW_FALSE);
Glfw.WindowHint(GlfwWindowHint.ClientApi, Glfw.Constants.GLFW_NO_API);

var info = new GlfwWindow.CreateInfo { Title = "DocsGlfw", Size = new int2(320, 240) };
using var window = Glfw.CreateWindow(info);

Check("window is not null", window.IsNull() == false);
Check("NativeHandle is non-zero", window.NativeHandle != 0);

for (var i = 0; i < 2; i++)
    Glfw.PollEvents();

window.Dispose();
Check("window IsNull after Dispose", window.IsNull());

Glfw.Terminate();

// The error callback stays registered after termination, so a call that
// requires initialization reports NotInitialized through it.
Glfw.DefaultWindowHints();
Check("error callback still fires after Terminate", errorEvents.Count > 0);
```

The full sample also resizes live windows to observe their size callbacks, confirms that a destroyed window's handlers stay silent, reads the window attributes, monitor list, and clipboard, and prints every observed value: [`samples/Docs/DocsGlfw.cs`](../../samples/Docs/DocsGlfw.cs). It built and ran with `dotnet build samples/Docs/DocsGlfw.cs` and `dotnet run samples/Docs/DocsGlfw.cs`. **Verified** (exit code 0, `ALL CHECKS PASSED`, against `Ahwoo.Brutal.Glfw@2026.10.5`).

## Related pages

- [core](core.md)
- [numerics](numerics.md)
- [logging](logging.md)
- [glfw API](../api/glfw.md)
- [glfw type index](../api/glfw.index.md)
- [glfw enum members](../api/glfw.enums.md)

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The cached-property model, callback deferral, and hidden-window path behave the same on Linux and macOS as on the observed Windows run. | The wrappers call platform-neutral GLFW entry points, and the only platform-specific code is the native library file name. Only the Windows path was run. | medium |
| `Glfw.CreateWindowSurface` with a `GLFW_NO_API` window is the intended pairing for `Brutal.Vulkan`, because GLFW documents the surface as caller-destroyed and `Brutal.Vulkan` owns its own surface destruction. | `CreateWindowSurface` doc remark and the Vulkan wrappers listed in `Glfw.Vulkan.gen.cs`; no Vulkan sample was run. | medium |

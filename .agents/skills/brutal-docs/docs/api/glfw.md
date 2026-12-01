# Brutal.Glfw API

**Namespace:** `Brutal.GlfwApi`, `Brutal.GlfwApi.Cocoa`, `Brutal.GlfwApi.Egl`, `Brutal.GlfwApi.OSMesa`, `Brutal.GlfwApi.Wayland`, `Brutal.GlfwApi.Win32`, `Brutal.GlfwApi.X11`
**Library:** `Brutal.Glfw`
**Package version:** `2026.10.5` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Glfw@2026.10.5`)
**Package differences:** Pinned `Ahwoo.Brutal.Glfw@2026.10.5`: none at the public type level. `compare_types.py` reports 100 types in the checkout index and 102 in the package. The two extra package types are the compiler-generated nested fixed-buffer structs `GlfwGamepadState.<Axes>e__FixedBuffer` and `GlfwGamepadState.<Buttons>e__FixedBuffer`, which have no source declaration. No package type is absent from the checkout index.

The checkout has no project files, so this page documents `Brutal.Glfw/` source. **Verified** (`Brutal.Glfw/` tree, no `.csproj` in the repository root). `samples/Docs/DocsGlfw.cs` pins `Ahwoo.Brutal.Glfw@2026.10.5`, `Ahwoo.Brutal.Core@2026.10.4`, and `Ahwoo.Brutal.Numerics@2026.10.2`. Results quoted from running it are verified against those packages, not against this checkout.

## Hand-written types

### Namespace `Brutal.GlfwApi`

#### `ExceptionAggregator`

```csharp
public class ExceptionAggregator
{
    public void Push(string message, Exception? innerException = null);
    public void CheckExceptions();
}
```

- **Parameters:** `Push` takes a message and an optional inner exception. `CheckExceptions` takes none.
- **Returns:** `void` for both.
- **Behavior:** `Push` appends `new Exception(message, innerException)` to a private list under a `Lock`. `CheckExceptions` takes the lock, returns when the list is empty, and otherwise clears the list and throws the single stored exception, or an `AggregateException` when more than one is stored. The throw happens after the lock is released.
- **Threading or ordering:** Both members synchronize on one private `Lock`. `Push` may be called from any thread. `CheckExceptions` empties the list, so exceptions are reported once.
- **Exceptions:** `CheckExceptions` throws `Exception` for one stored exception and `AggregateException` for several.
- **Verified** (`Brutal.Glfw/Glfw.cs`, `ExceptionAggregator.Push`, `ExceptionAggregator.CheckExceptions`)

#### `Glfw`

`public static partial class Glfw` is the single entry point. The hand-written part holds the native library load, the managed-to-native callback bridges, the guarded lifecycle, the cursor and monitor types, the window wrapper, and the Vulkan surface helper. Every generated function wrapper merges into the same partial class.

##### Static state and native load

```csharp
public static readonly LogCategory Log;          // public
internal static bool Initialized { get; private set; }
internal static readonly ExceptionAggregator ExceptionAggregator;
```

- **Behavior:** The static constructor loads the native library with `NativeLibrary.Load(OperatingSystem.IsWindows() ? "glfw3" : "glfw", typeof(Glfw).Assembly, DllImportSearchPath.AssemblyDirectory)` and installs a `NativeLibrary.SetDllImportResolver` delegate on the `Brutal.Glfw` assembly. The resolver asserts that the requested name is `glfw` and returns the already loaded handle. It then builds three rooted native callbacks for monitor, joystick, and error events and registers the error callback with `PInvoke.SetErrorCallback`.
- **Threading or ordering:** The load, the resolver install, and the error callback registration run once, on first use of any `Glfw` member, on the calling thread.
- **Verified** (`Brutal.Glfw/Glfw.cs`, `Glfw.Log`, `Glfw` static constructor)

##### Callback events

```csharp
public static event GlfwErrorCallback? ErrorCallback;
public static event GlfwMonitorCallback? MonitorCallback;
public static event GlfwJoystickCallback? JoystickCallback;
```

- **Behavior:** These are plain C# events, not GLFW-set callbacks. The unmanaged bridges hold the function pointers for the life of the process. The error bridge decodes the native description with `Marshal.PtrToStringUTF8` and invokes `ErrorCallback` only when it is non-null. Monitor and joystick bridges convert the handle and event code and invoke their events.
- **Threading or ordering:** `ErrorCallback` runs on the thread where the GLFW error occurred. Monitor and joystick events are delivered while GLFW processes events, and GLFW documents that processing as main-thread work.
- **Exceptions:** Any exception thrown by a handler is caught and pushed to `ExceptionAggregator` with a fixed message naming the callback. `Glfw.PollEvents` then rethrows it.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `Glfw` static constructor, `GlfwMonitorUnmanagedCallback`, `GlfwJoystickUnmanagedCallback`, `GlfwErrorUnmanagedCallback`; `Brutal.Glfw/Manual/Libraries/Glfw.Monitor.cs`, `MonitorCallback`; `Brutal.Glfw/Manual/Libraries/Glfw.Input.cs`, `JoystickCallback`)

##### Lifecycle

```csharp
public static bool Init();
public static void Terminate();
public static void InitAllocator(
    GlfwAllocateUnmanagedCallback allocate,
    GlfwReallocateUnmanagedCallback reallocate,
    GlfwDeallocateUnmanagedCallback deallocate,
    void* user = null
);
```

- **Parameters:** `InitAllocator` takes the three allocation callbacks and an opaque user pointer passed back to each callback.
- **Returns:** `Init` returns `true` when the library is initialized, including on a repeat call made before `Terminate`. It returns `false` when the native call fails.
- **Behavior:** `Init` returns `true` immediately when `Initialized` is already set. Otherwise it calls the native init, compares the result to `GLFW_TRUE`, and registers the monitor and joystick callbacks only on success. `Terminate` calls the native terminate and clears `Initialized` only when it was set. `InitAllocator` null-checks the three callbacks, adds them to a static `List<Delegate>` that is never pruned, builds a `GlfwAllocator` from `Marshal.GetFunctionPointerForDelegate`, and calls `PInvoke.InitAllocator`.
- **Threading or ordering:** All three are documented main-thread calls. The allocator is picked up by the next `Init` and stays in use until `Terminate`. The static list keeps the delegates rooted for the process lifetime.
- **Exceptions:** `InitAllocator` throws `ArgumentNullException` when any callback is null.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `Init`, `Terminate`, `InitAllocator`, `AllocatorCallbacks`)

##### Version

```csharp
public struct VersionInfo
{
    public int Major;
    public int Minor;
    public int Revision;
}

public static VersionInfo Version { get; }
public static string VersionString { get; }
```

- **Returns:** `Version` packs the three `glfwGetVersion` out-parameters into `Glfw.VersionInfo`. `VersionString` returns the native configuration string with the null-forgiving operator applied.
- **Behavior:** Both may be called before `Init`. `VersionString` reads through `CustomStringMarshaller`, whose return is nullable, and the property asserts non-null because GLFW returns a static string.
- **Threading or ordering:** Either may be called from any thread.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `VersionInfo`, `Version`, `VersionString`; the sample prints `3.5.1` and `3.5.1 Win32 WGL Null EGL OSMesa VisualC DLL`)

##### Generated init members

`public static void SetInitHint(GlfwInitHint hint, int value)` and `public static GlfwErrorCode GetError(out string? description)` are generated into the same partial class. `SetInitHint` casts the enum to `int` and forwards to `glfwInitHint`. `GetError` returns the `GlfwErrorCode` cast of the native code and writes the nullable description. **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Initialization.gen.cs`, `SetInitHint`, `GetError`)

##### Window creation and event pump

```csharp
public static GlfwWindow CreateWindow(in GlfwWindow.CreateInfo info);
public static void PollEvents();
```

- **Parameters:** `CreateWindow` takes a `GlfwWindow.CreateInfo` by `in` reference.
- **Returns:** `CreateWindow` returns a new `GlfwWindow` wrapper. The window constructor throws when the native handle is null.
- **Behavior:** `CreateWindow` delegates to `new GlfwWindow(info)`. `PollEvents` calls the native poll and then `ExceptionAggregator.CheckExceptions()`, so callback exceptions surface on the polling thread.
- **Threading or ordering:** Both are documented main-thread calls. `PollEvents` must not be called from inside a callback. Events reach the window events only while the queue is processed.
- **Exceptions:** `PollEvents` rethrows aggregated callback exceptions. `CreateWindow` throws `InvalidOperationException` with the error code and description when creation fails.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `CreateWindow`, `PollEvents`, `GlfwWindow(CreateInfo)`; the sample creates a hidden 320x240 window, polls twice, and observes no callback exceptions)

##### Cursor factory

```csharp
public static GlfwCursor CreateCursor(in GlfwCursor.CreateInfo info);
public static GlfwCursor CreateCursor(GlfwStandardCursor shape);   // generated
```

- **Parameters:** The hand-written overload takes the image and hotspot. The generated overload takes a standard shape.
- **Returns:** A `GlfwCursor` value wrapping the native handle. The wrapper does not throw on a null handle.
- **Behavior:** The custom-image overload fixed-pins `info.Image` and calls `glfwCreateCursor` with the hotspot. The standard-shape overload casts the enum to `int` and calls `glfwCreateStandardCursor`.
- **Threading or ordering:** Documented main-thread calls.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Cursor.cs`, `CreateCursor(in GlfwCursor.CreateInfo)`; `Brutal.Glfw/Generated/Libraries/Glfw.Cursor.gen.cs`, `CreateCursor(GlfwStandardCursor)`)

##### Input static members

```csharp
public static ReadOnlySpan<GlfwJoystickHat> GetJoystickHats(int joystickId);
public static void SetClipboard(string @string);
public static string? Clipboard { get; set; }
public static double Time { get; set; }
```

- **Parameters:** `GetJoystickHats` takes a joystick id. `SetClipboard` and the `Clipboard` setter take a string.
- **Returns:** `GetJoystickHats` returns a non-owning `ReadOnlySpan<GlfwJoystickHat>` over the native array, reinterpreted with `MemoryMarshal.Cast`. `Clipboard` returns `null` when the clipboard is empty, not convertible to UTF-8, or the call fails.
- **Behavior:** `GetJoystickHats` passes the id, reads the count out-parameter, and wraps `count` bytes. `SetClipboard` and the `Clipboard` setter pass a null window pointer to the clipboard entry points. `Time` reads and writes the GLFW clock in seconds.
- **Threading or ordering:** `Time` may be read from any thread. The base time is not atomic, so external synchronization is required against the setter. Clipboard reads are documented main-thread calls.
- **Exceptions:** The `Clipboard` setter throws `ArgumentNullException` when assigned null.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Input.cs`, `GetJoystickHats`, `SetClipboard`, `Clipboard`, `Time`; the sample reads a 36-character clipboard)

##### Monitor statics and members

```csharp
public static GlfwMonitor PrimaryMonitor { get; }              // generated
public static ReadOnlySpan<GlfwMonitor> GetMonitors();         // generated
```

- **Returns:** `GetMonitors` returns a span over the native monitor array, primary monitor first, or an empty span when the native call returns null with a zero count.
- **Behavior:** Both query native state on every access. There is no cache.
- **Threading or ordering:** Documented main-thread calls.
- **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Monitor.gen.cs`, `PrimaryMonitor`, `GetMonitors`; the sample prints two monitors)

##### Vulkan surface

```csharp
public static int CreateWindowSurface(nint instance, GlfwWindow window, out ulong surface);
```

- **Parameters:** A `VkInstance` as `nint`, the window, and an out `VkSurfaceKHR` as `ulong`.
- **Returns:** The raw `VkResult` integer. It is not converted to an exception.
- **Behavior:** Fixed-pins the out-parameter, passes a null allocator, and calls `glfwCreateWindowSurface`. The window must have been created with `GlfwWindowHint.ClientApi` set to `Constants.GLFW_NO_API`, and the surface must be destroyed before the instance.
- **Threading or ordering:** May be called from any thread. The surface outlives neither the window nor the instance.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Vulkan.cs`, `CreateWindowSurface`)

##### Platform native extensions

`Brutal.GlfwApi.Cocoa`, `.Egl`, `.OSMesa`, `.Wayland`, `.Win32`, and `.X11` hold static extension classes generated into separate files. They expose window and monitor accessors such as `GetWin32Window`, `GetWGLContext`, `GetX11Display`, `GetCocoaView`, `GetEGLDisplay`, `GetWaylandDisplay`, and `GetOSMesaColorBuffer`. **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Native.Win32.gen.cs`, `Win32Extensions`; `Glfw.Native.X11.gen.cs`, `X11Extensions`; `Glfw.Native.Cocoa.gen.cs`, `CocoaExtensions`; `Glfw.Native.Egl.gen.cs`, `EglExtensions`; `Glfw.Native.Wayland.gen.cs`, `WaylandExtensions`; `Glfw.Native.OSMesa.gen.cs`, `OSMesaExtensions`)

The generated comments state that a call on a native build that lacks the backend raises `EntryPointNotFoundException`. **Unverified** (`Brutal.Glfw/Generated/Libraries/Glfw.Native.Win32.gen.cs`, `GetWin32Adapter` doc comment).

#### `GlfwWindow`

```csharp
[NativeMarshalling(typeof(GlfwWindowMarshaller))]
public sealed unsafe partial class GlfwWindow : IDisposable, INullable
```

A reference type that owns one native window. It caches the window state in fields, wires twenty native callbacks at construction, and exposes the state as properties and C# events.

##### Fields cached from native state

| Member | Type | Updated by |
| --- | --- | --- |
| `Title` | `string` | Setter after `glfwSetWindowTitle`, and `Refresh` |
| `Position`, `X`, `Y` | `int2`, `int` | Native position callback, and `Refresh` |
| `Size`, `Width`, `Height` | `int2`, `int` | Native size callback, and `Refresh` |
| `FramebufferSize` | `int2` | Native framebuffer-size callback, and `Refresh` |
| `ContentScale` | `float2` | Native content-scale callback, and `Refresh` |
| `CursorPos`, `CursorX`, `CursorY` | `double2`, `double` | Native cursor-position callback, `Refresh`, and setters |
| `Opacity` | `float` | Setter after `glfwSetWindowOpacity`, and `Refresh` |
| `ShouldClose` | `bool` | Native close callback, setter, and `Refresh` |
| `IsMaximised`, `IsIconified`, `IsFocused`, `IsVisible` | `bool` | Native callbacks, attribute getters, and `Refresh` |
| `UserPointer` | `void*` | Setter after `glfwSetWindowUserPointer`, and `Refresh` |

**Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow` fields, `Refresh`)

##### Properties

```csharp
public nint NativeHandle { get; }
public string Title { get; set; }
public int2 Position { get; set; }
public int X { get; set; }
public int Y { get; set; }
public int2 Size { get; set; }
public int Width { get; set; }
public int Height { get; set; }
public int2 FramebufferSize { get; }
public float AspectRatio { get; set; }
public float2 ContentScale { get; }
public double2 CursorPos { get; set; }
public double CursorX { get; set; }
public double CursorY { get; set; }
public float Opacity { get; set; }
public GlfwMonitor Monitor { get; set; }
public bool IsMaximised { get; }
public bool IsIconified { get; }
public bool IsFocused { get; }
public bool IsFullscreen { get; }
public bool IsWindowed { get; }
public bool ShouldClose { get; set; }
public void* UserPointer { get; set; }
public bool Visible { get; set; }
```

- **Parameters:** `Monitor` takes a monitor value. A null monitor switches the window to windowed mode. A non-null monitor switches it to full screen at the current size with a `GLFW_DONT_CARE` refresh rate.
- **Returns:** Getter results come from the cached fields listed above, except `Monitor`, which returns the cached monitor value, and `IsFullscreen` and `IsWindowed`, which test that value.
- **Behavior:** `NativeHandle` casts the private handle to `nint`. `Position`, `Size`, and `CursorPos` return early from their setters when the new value equals the cached value, then call the native setter. `Title` always sets and then re-reads the native title. `AspectRatio` derives both a getter ratio and a setter numerator from `FramebufferSize`, using `FramebufferSize.Y` as the denominator, and calls `glfwSetWindowAspectRatio`. `Opacity` skips the native call when the new value is within `0.00001f` of the cached value. The `X`, `Y`, `Width`, `Height`, `CursorX`, and `CursorY` setters rebuild the vector and delegate to the vector setter. `ShouldClose` sets the native flag and then re-reads it into the cache. `Visible` compares against the cached value, then calls `glfwShowWindow` or `glfwHideWindow` and re-reads the attribute.
- **Threading or ordering:** Documented main-thread access except `ShouldClose` and `UserPointer`, which GLFW documents as callable from any thread without synchronization.
- **Exceptions:** None are thrown by the code. Native failures are reported through the error callback.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, the listed properties)

##### Methods

```csharp
public void Dispose();
public bool IsNull();
public void SetIcon(int count, GlfwImage image);
public void SetSizeLimits(int2 minSize, int2 maxSize);
public void SetFullscreen(GlfwMonitor monitor, int2 size, int refreshRate);
public void SetWindowed(int2 pos, int2 size);
public int GetAttribute(GlfwWindowAttribute attribute);
public int GetAttribute(GlfwContextAttribute attribute);
public void WaitForWindow();
public void CenterToMonitor(GlfwMonitor monitor);
public void Refresh();
```

- **Parameters:** `SetIcon` takes an image count and one image. `SetSizeLimits` takes the minimum and maximum content size. `SetFullscreen` takes a monitor, size, and refresh rate. `SetWindowed` takes a position and size. `GetAttribute` takes a window or context attribute. `CenterToMonitor` takes the target monitor.
- **Returns:** `IsNull` is `true` when the handle is null. `GetAttribute` returns the raw native integer, and zero is a valid attribute value.
- **Behavior:** `Dispose` destroys the native window, nulls the handle, then frees every stored `GCHandle`, including on a second call. `SetIcon` passes the address of the single `GlfwImage` parameter with `count`. `SetFullscreen` throws when the monitor is null, calls `glfwSetWindowMonitor` with position `0, 0`, and refreshes the cached monitor. `SetWindowed` calls `glfwSetWindowMonitor` with a null monitor and refresh rate `0`, then refreshes the cached monitor. `WaitForWindow` loops on `WaitEvents` until `FramebufferSize` has both axes greater than zero. `CenterToMonitor` places the window at the monitor position plus half the difference between monitor and window size. `Refresh` re-queries position, title, size and framebuffer size, content scale, cursor position, close flag, the four boolean attributes, opacity, and the user pointer.
- **Threading or ordering:** Documented main-thread calls. The `Dispose` doc comment states that no further callbacks are called for a destroyed window. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `Dispose` remark; `samples/Docs/DocsGlfw.cs` disposes a window after its `OnSize` handler has fired, then resizes a second window and pumps events, asserting that the second window's `OnSize` handler keeps firing while the destroyed window's `OnSize` and `OnPosition` handlers never run again).
- **Exceptions:** `SetFullscreen` throws `ArgumentNullException` when the monitor is null.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, the listed methods; the sample calls `Dispose` and observes a null handle and `NativeHandle == 0`)

##### Generated instance members

```csharp
public void Iconify();
public void Restore();
public void Maximize();
public void Focus();
public void RequestAttention();
public int GetInputMode(GlfwInputMode mode);
public void SetInputMode(GlfwInputMode mode, int value);
public GlfwKeyAction GetKey(GlfwKey key);
public GlfwButtonAction GetMouseButton(GlfwMouseButton button);
public void SetCursor(GlfwCursor cursor);
public void MakeContextCurrent();
public void SwapBuffers();
```

- **Returns:** `GetInputMode` returns the raw input-mode integer. `GetKey` and `GetMouseButton` cast the native integer to `GlfwKeyAction` and `GlfwButtonAction`. The rest return `void`.
- **Behavior:** Each forwards to the matching `Glfw.PInvoke` wrapper with no caching, so these calls read or write native state directly. `SetCursor` passes the cursor handle through the `GlfwCursorMarshaller`.
- **Threading or ordering:** Documented main-thread calls, except `MakeContextCurrent` and `SwapBuffers`, which GLFW documents as callable from any thread.
- **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Window.gen.cs`, `GlfwWindow` partial, `Iconify`, `GetKey`, `GetMouseButton`, `SetCursor`, `MakeContextCurrent`, `SwapBuffers`)

##### Events

| Event | Delegate | Payload |
| --- | --- | --- |
| `OnPosition` | `GlfwWindowPosCallback` | `int2` position |
| `OnSize` | `GlfwWindowSizeCallback` | `int2` size |
| `OnFramebufferSize` | `GlfwFramebufferSizeCallback` | `int2` pixel size |
| `OnContentScale` | `GlfwWindowContentScaleCallback` | `float2` scale |
| `OnClose` | `GlfwWindowCloseCallback` | none |
| `OnRefresh` | `GlfwWindowRefreshCallback` | none |
| `OnFocus` | `GlfwWindowFocusCallback` | `GlfwFocusEvent` |
| `OnIconify` | `GlfwWindowIconifyCallback` | `GlfwIconifyEvent` |
| `OnMaximize` | `GlfwWindowMaximizeCallback` | `GlfwMaximizeEvent` |
| `OnCursorPos` | `GlfwCursorPosCallback` | `double2` position |
| `OnCursorEnter` | `GlfwCursorEnterCallback` | `bool` entered |
| `OnScroll` | `GlfwScrollCallback` | `double2` offset |
| `OnScrollDetail` | `GlfwScrollDetailCallback` | `double2` offset, `GlfwScrollFlags` |
| `OnTrackpadZoom` | `GlfwTrackpadZoomCallback` | `double` scale |
| `OnTrackpadRotate` | `GlfwTrackpadRotateCallback` | `double` degrees |
| `OnMouseButton` | `GlfwMouseButtonCallback` | button, action, modifiers |
| `OnKey` | `GlfwKeyCallback` | key, scancode, action, modifiers |
| `OnChar` | `GlfwCharCallback` | code point as `uint` |
| `OnCharMods` | `GlfwCharModsCallback` | code point, modifiers |
| `OnDrop` | `GlfwDropCallback` | `count` and a `string[]` |

- **Behavior:** The constructor allocates one unmanaged delegate per native callback and pins it in `GCHandle` array `_callbackHandles`, so the native function pointers stay valid for the window's lifetime. Each bridge updates the matching cache field first and then invokes the event. `OnRefresh` also calls `Refresh()`. `OnChar` and `OnCharMods` narrow the code point with `(char)point`. `OnDrop` decodes each UTF-8 path with `Marshal.PtrToStringUTF8` and skips decoding entirely when no handler is attached.
- **Threading or ordering:** Events arrive on whichever thread processes the event queue. Exceptions from handlers are caught and pushed to `Glfw.ExceptionAggregator` with a fixed message, and rethrown by the next `Glfw.PollEvents`.
- **Exceptions:** Handlers must not throw to escape: the bridge catches `Exception` and records it.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow(CreateInfo)`, `_callbackHandles`, each `On*` event)

#### `GlfwWindow.CreateInfo`

```csharp
public struct CreateInfo
{
    public required string Title;
    public required int2 Size;
    public GlfwMonitor Monitor;
    public GlfwWindow? Share;
}
```

- **Parameters:** Title and size are required. `Monitor` selects full screen when set. `Share` shares GL resources with another window.
- **Behavior:** `CreateWindow` reads `Size.X` and `Size.Y` as the initial dimensions, passes `Share.Pointer` or null, and stores title, size, and monitor in the new wrapper.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow.CreateInfo`, `GlfwWindow(CreateInfo)`)

#### `GlfwMonitor`

```csharp
[NativeMarshalling(typeof(GlfwMonitorMarshaller))]
public readonly unsafe partial struct GlfwMonitor : INullable
{
    public static readonly GlfwMonitor Null;
    public nint NativeHandle { get; }
    public bool IsNull();
    public void GetMonitorWorkArea(out int2 pos, out int2 size);
    public int2 Size { get; }
    public GlfwVidMode VideoMode { get; }
    public GlfwGammaRampView GammaRamp { get; set; }
    public string? Name { get; }        // generated
    public void* UserPointer { get; set; } // generated
    public int2 Position { get; }       // generated
    public int2 PhysicalSize { get; }   // generated
    public float2 ContentScale { get; } // generated
    public ReadOnlySpan<GlfwVidMode> VideoModes { get; } // generated
    public void SetGamma(float gamma);  // generated
}
```

- **Parameters:** `GetMonitorWorkArea` takes two out-parameters. The `GammaRamp` setter takes a view.
- **Returns:** `Size` reports the current video mode width and height. `VideoMode` returns the native mode or `default` when the native pointer is null. `GetMonitorWorkArea` writes the work-area origin and size, or zeros on error. `Name` returns `null` on error. `VideoModes` returns a non-owning span.
- **Behavior:** The struct is readonly and holds only the native pointer. `Null` is the default handle. `GammaRamp` reads the native ramp, checks its null pointer, and builds a view over the three channel spans sized by `ramp->Size`. Setting pins the three channel spans, builds a `GlfwGammaRamp`, and calls the native setter. The setter copies the ramp before returning.
- **Threading or ordering:** The getter view stays valid until the monitor disconnects, the ramp is read again for that monitor, or the library terminates. Documented main-thread calls.
- **Exceptions:** The `GammaRamp` setter throws `ArgumentException` for an empty view.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Monitor.cs`, `GlfwMonitor`, `GammaRamp`; `Brutal.Glfw/Generated/Libraries/Glfw.Monitor.gen.cs`, `Name`, `UserPointer`, `Position`, `PhysicalSize`, `ContentScale`, `VideoModes`, `SetGamma`; the sample prints `Generic PnP Monitor size=3840x2160` and `2560x1440`)

#### `GlfwGammaRampView`

```csharp
public readonly ref struct GlfwGammaRampView
{
    public GlfwGammaRampView(ReadOnlySpan<ushort> red, ReadOnlySpan<ushort> green, ReadOnlySpan<ushort> blue);
    public ReadOnlySpan<ushort> Red { get; }
    public ReadOnlySpan<ushort> Green { get; }
    public ReadOnlySpan<ushort> Blue { get; }
    public int Size { get; }
    public bool IsEmpty { get; }
}
```

- **Parameters:** Three equal-length channel spans.
- **Returns:** `Size` is the red channel length. `IsEmpty` is `Red.IsEmpty`.
- **Behavior:** A ref struct that borrows the three spans. The constructor rejects channel lengths that differ.
- **Exceptions:** The constructor throws `ArgumentException` when the channels differ in length.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Monitor.cs`, `GlfwGammaRampView`)

#### `GlfwCursor`

```csharp
[NativeMarshalling(typeof(GlfwCursorMarshaller))]
public unsafe struct GlfwCursor : IDisposable, INullable
{
    public nint NativeHandle { get; }
    public void Dispose();
    public bool IsNull();
}
```

- **Returns:** `NativeHandle` casts the handle to `nint`. `IsNull` reports a null handle.
- **Behavior:** `Dispose` calls `glfwDestroyCursor` only when the handle is non-null, then nulls it. The struct declares no finalizer. **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Cursor.cs`, `GlfwCursor.Dispose`, `GlfwCursor`). The doc comment states that `Glfw.Terminate` destroys remaining cursors. **Unverified** (`Brutal.Glfw/Manual/Libraries/Glfw.Cursor.cs`, `Dispose` remark). The private constructor is used by the marshaller and by `Glfw.CreateCursor`.
- **Threading or ordering:** Documented main-thread calls. `Dispose` must not be called from a callback.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Cursor.cs`, `GlfwCursor`, `Dispose`, `IsNull`)

#### `GlfwCursor.CreateInfo`

```csharp
public struct CreateInfo
{
    public GlfwImage Image;
    public int2 Hot;
}
```

- **Behavior:** `Image` carries packed RGBA rows. `Hot` is the hotspot in pixels measured from the image's upper-left corner. `Glfw.CreateCursor` forwards both to `glfwCreateCursor`.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Cursor.cs`, `GlfwCursor.CreateInfo`, `Glfw.CreateCursor(in GlfwCursor.CreateInfo)`)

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
- **Returns:** `ToUnmanaged` returns a null-terminated UTF-8 pointer, or null for a null input. `ConvertToManaged` returns null when the native pointer is null, otherwise the decoded UTF-8 string.
- **Behavior:** `BufferSize` is `0x100`. `FromManaged` assumes at most three UTF-8 bytes per `char`. When `3 * managed.Length` reaches the buffer length it asks `Encoding.UTF8.GetByteCount` for the exact size and allocates a `NativeMemory` block if that exceeds the buffer. It writes the bytes, appends the null terminator, and records the pointer. `Free` releases the native block when one was allocated. `ConvertToManaged` preserves a native null pointer as `null` instead of collapsing it to an empty string.
- **Threading or ordering:** `CustomStringMarshaller.ManagedToUnmanagedIn` holds no shared state, and each call gets its own instance. `Free` runs after the native call returns.
- **Verified** (`Brutal.Glfw/CustomStringMarshaller.cs`, `ManagedToUnmanagedIn`, `ManagedToUnmanagedOut`)

#### Callback delegate types

Managed delegates declared by hand. Each is raised by a bridge in `GlfwWindow`, `Glfw`, or `GlfwMonitor`.

```csharp
public delegate void GlfwErrorCallback(GlfwErrorCode inError, string inDescription);
public delegate void GlfwMonitorCallback(GlfwMonitor monitor, GlfwMonitorEvent eventType);
public delegate void GlfwJoystickCallback(int inJoystickId, GlfwJoystickEvent inEvent);
public delegate void GlfwWindowPosCallback(GlfwWindow window, int2 pos);
public delegate void GlfwWindowSizeCallback(GlfwWindow window, int2 size);
public delegate void GlfwWindowCloseCallback(GlfwWindow window);
public delegate void GlfwWindowRefreshCallback(GlfwWindow window);
public delegate void GlfwWindowFocusCallback(GlfwWindow window, GlfwFocusEvent focusEvent);
public delegate void GlfwWindowIconifyCallback(GlfwWindow window, GlfwIconifyEvent iconifyEvent);
public delegate void GlfwWindowMaximizeCallback(GlfwWindow window, GlfwMaximizeEvent maximizeEvent);
public delegate void GlfwFramebufferSizeCallback(GlfwWindow window, int2 size);
public delegate void GlfwWindowContentScaleCallback(GlfwWindow window, float2 scale);
public delegate void GlfwMouseButtonCallback(GlfwWindow window, GlfwMouseButton button, GlfwButtonAction action, GlfwModifier mods);
public delegate void GlfwCursorPosCallback(GlfwWindow window, double2 pos);
public delegate void GlfwCursorEnterCallback(GlfwWindow window, bool entered);
public delegate void GlfwScrollCallback(GlfwWindow window, double2 offset);
public delegate void GlfwScrollDetailCallback(GlfwWindow window, double2 offset, GlfwScrollFlags flags);
public delegate void GlfwTrackpadZoomCallback(GlfwWindow window, double scale);
public delegate void GlfwTrackpadRotateCallback(GlfwWindow window, double angle);
public delegate void GlfwKeyCallback(GlfwWindow window, GlfwKey key, int scancode, GlfwKeyAction action, GlfwModifier mods);
public delegate void GlfwCharCallback(GlfwWindow window, uint codepoint);
public delegate void GlfwCharModsCallback(GlfwWindow window, uint codepoint, GlfwModifier mods);
public delegate void GlfwDropCallback(GlfwWindow window, int count, string[] paths);
```

- **Returns:** All managed delegates return `void`.
- **Behavior:** `GlfwJoystickCallback` and `GlfwMonitorCallback` are process-wide. The rest are per-window. The variants differ from the native signatures in three ways: the window is a `GlfwWindow` wrapper rather than a pointer, the integer event codes are converted to their enums, and coordinates are grouped into `int2`, `double2`, or `float2`. `GlfwCharCallback` and `GlfwCharModsCallback` take a `uint` code point, while the bridge narrows it to `char` before invocation.
- **Threading or ordering:** Raised on the thread that processes the event queue, which GLFW documents as the main thread for event processing.
- **Verified** (`Brutal.Glfw/Manual/Libraries/Glfw.Input.cs`, the `Glfw*Callback` delegates; `Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, the window delegates; `Brutal.Glfw/Manual/Libraries/Glfw.Initialization.cs`, `GlfwErrorCallback`; `Brutal.Glfw/Manual/Libraries/Glfw.Monitor.cs`, `GlfwMonitorCallback`; `Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `GlfwWindow(CreateInfo)` for the narrowing)

#### `Glfw.PInvoke` hand-written entry points

```csharp
public static partial class PInvoke
{
    public static GlfwWindowHandle* GetCurrentContext();
    public static nint GetProcAddress(byte* procName);
    public static void InitVulkanLoader(nint loader);
    public static GlfwWindowHandle* CreateWindow(int width, int height, string title, GlfwMonitor monitor, GlfwWindowHandle* share);
    public static void SetClipboardString(GlfwWindowHandle* window, string @string);
    public static string? GetClipboardString(GlfwWindowHandle* window);
}
```

- **Behavior:** `PInvoke` is a public nested class that exposes one wrapper per native entry point. Each wrapper logs `Glfw.Log.Trace()` and calls a private `[LibraryImport(Dll)]` declaration, with `Dll` bound to `"glfw"`. The six listed members are hand-written because the generated form was wrong or awkward. The source comment says the generator emits `nint*` for typedef'd function pointers, which is wrong for the by-value loader argument of `glfwInitVulkanLoader`. `glfwCreateWindow` needs the custom string marshaller, and the clipboard entry points need the null-preserving string marshaller.
- **Returns:** `GetClipboardString` and the generated string-returning wrappers are nullable because `CustomStringMarshaller.ManagedToUnmanagedOut` preserves native null.
- **Threading or ordering:** The wrappers add no synchronization.
- **Verified** (`Brutal.Glfw/Manual/Glfw.PInvoke.cs`, `GetCurrentContext`, `GetProcAddress`, `InitVulkanLoader`, `CreateWindow`, `SetClipboardString`, `GetClipboardString`; `Brutal.Glfw/Glfw.cs`, `Dll`)

The remaining 148 `[LibraryImport]` declarations in `Generated/Glfw.PInvoke.gen.cs` have the same shape: a private partial native import plus a public wrapper that calls `Log.Trace()` first. **Verified** (`Brutal.Glfw/Generated/Glfw.PInvoke.gen.cs`, `PInvoke`)

## Generated bindings

Generator: `Brutal.Glfw.Generate`, recorded in every file header as `// Generated by Brutal.Glfw.Generate; do not edit by hand.` **Verified** (`Brutal.Glfw/Generated/Glfw.PInvoke.gen.cs`, file header).

Native source: GLFW 3.5.1. The generated constants declare `GLFW_VERSION_MAJOR = 3`, `GLFW_VERSION_MINOR = 5`, `GLFW_VERSION_REVISION = 1`. The package notice names GLFW 3.5.1 built from the RocketWerkz fork, which adds trackpad gesture, scroll detail, and macOS desktop video mode patches. **Verified** (`Brutal.Glfw/Generated/Glfw.Constants.gen.cs`, `GLFW_VERSION_MAJOR`; `Brutal.Glfw/LICENSES/BRUTAL-GLFW-THIRD-PARTY-NOTICES.txt`, "Version 3.5.1"). The sample prints native version `3.5.1`. **Verified against the package** (`dotnet run samples/Docs/DocsGlfw.cs`).

Generated code covers the mechanical parts: the `Constants` nested class, the 23 enums, the eight interop structs, the 26 unmanaged callback delegates, the `PInvoke` wrappers, the stateless function wrappers that merge into `Glfw`, and the six platform extension classes. Hand-written code covers the object model on top: `GlfwWindow`, `GlfwCursor`, `GlfwMonitor`, `GlfwGammaRampView`, the managed delegates, the lifecycle guards, the callback bridges, and the custom string marshaller. No per-member prose is written for generated declarations; the index and enum appendix carry the complete lists.

| Generated group | Contents | Source |
| --- | --- | --- |
| Constants | `Glfw.Constants` with `GLFW_*` names, including `GLFW_TRUE`, `GLFW_FALSE`, `GLFW_NO_API`, `GLFW_DONT_CARE`, `GLFW_ANY_POSITION`, version numbers, key tokens, and hat bits. | **Verified** (`Brutal.Glfw/Generated/Glfw.Constants.gen.cs`, `Constants`) |
| Enums | `GlfwButtonAction`, `GlfwContextAttribute`, `GlfwCursorMode`, `GlfwErrorCode`, `GlfwFocusEvent`, `GlfwGamepadAxis`, `GlfwGamepadButton`, `GlfwIconifyEvent`, `GlfwInitHint`, `GlfwInputMode`, `GlfwJoystickEvent`, `GlfwJoystickHat` (`: byte`), `GlfwKey`, `GlfwKeyAction`, `GlfwMaximizeEvent`, `GlfwModifier` (`[Flags]`), `GlfwMonitorEvent`, `GlfwMouseButton`, `GlfwPlatform`, `GlfwScrollFlags` (`[Flags]`), `GlfwStandardCursor`, `GlfwWindowAttribute`, `GlfwWindowHint`. Members and values are in the enum appendix. | **Verified** (`Brutal.Glfw/Generated/Enums/`, the 23 `*.gen.cs` files) |
| Structs | `GlfwMonitorHandle`, `GlfwWindowHandle`, `GlfwCursorHandle` (empty sequential handles), `GlfwVidMode`, `GlfwGammaRamp`, `GlfwImage`, `GlfwGamepadState` (fixed `Buttons[15]` and `Axes[6]`), `GlfwAllocator`. | **Verified** (`Brutal.Glfw/Generated/Glfw.Structs.gen.cs`, the eight structs) |
| Unmanaged delegates | `GlfwAllocateUnmanagedCallback`, `GlfwReallocateUnmanagedCallback`, `GlfwDeallocateUnmanagedCallback`, `GlfwErrorUnmanagedCallback`, the nine window state delegates, the eleven input delegates, `GlfwMonitorUnmanagedCallback`, and `GlfwJoystickUnmanagedCallback`. All carry `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]`. | **Verified** (`Brutal.Glfw/Generated/Glfw.Delegates.gen.cs`, the 26 delegates) |
| Initialization wrappers | `SetInitHint`, `GetError` | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Initialization.gen.cs`) |
| Window wrappers | Static: `DefaultWindowHints`, `WindowHint(GlfwWindowHint, int)`, `WindowHint(GlfwWindowHint, string)`, `WaitEvents`, `WaitEventsTimeout`, `PostEmptyEvent`. Instance: `Iconify`, `Restore`, `Maximize`, `Focus`, `RequestAttention`, `GetInputMode`, `SetInputMode`, `GetKey`, `GetMouseButton`, `SetCursor`, `MakeContextCurrent`, `SwapBuffers`. | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Window.gen.cs`) |
| Context wrappers | `SwapInterval`, `ExtensionSupported` | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Context.gen.cs`) |
| Cursor wrapper | `CreateCursor(GlfwStandardCursor)` | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Cursor.gen.cs`) |
| Monitor wrappers | `PrimaryMonitor`, `GetMonitors`, and the `GlfwMonitor` members `Name`, `UserPointer`, `Position`, `PhysicalSize`, `ContentScale`, `VideoModes`, `SetGamma` | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Monitor.gen.cs`) |
| Input wrappers | `RawMotionSupported`, `GetKeyName`, `GetKeyScanCode`, `JoystickPresent`, `GetJoystickAxes`, `GetJoystickButtons`, `GetJoystickName`, `GetJoystickGuid`, `SetJoystickUserPointer`, `GetJoystickUserPointer`, `JoystickIsGamepad`, `UpdateGamepadMappings`, `GetGamepadName`, `GetGamepadState`, `SetTime`, `GetTimerValue`, `GetTimerFrequency` | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Input.gen.cs`) |
| Platform wrappers | `GetPlatform`, `IsPlatformSupported` | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Platform.gen.cs`) |
| Vulkan wrappers | `VulkanSupported`, `GetRequiredInstanceExtensions(out uint count)`, `GetInstanceProcAddress`, `GetPhysicalDevicePresentationSupport` | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Vulkan.gen.cs`) |
| Platform extensions | `CocoaExtensions`, `EglExtensions`, `OSMesaExtensions`, `WaylandExtensions`, `Win32Extensions`, `X11Extensions` | **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Native.*.gen.cs`) |

Boolean natives are surfaced as `bool` by comparing against `GLFW_TRUE`, for example `VulkanSupported() => PInvoke.VulkanSupported() == GLFW_TRUE`. **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Vulkan.gen.cs`, `VulkanSupported`). Span-returning wrappers build a `ReadOnlySpan` over the native pointer and count, for example `GetMonitors` and `GetJoystickAxes`. **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Monitor.gen.cs`, `GetMonitors`; `Brutal.Glfw/Generated/Libraries/Glfw.Input.gen.cs`, `GetJoystickAxes`). The platform extension classes use C# 14 `extension(GlfwWindow window)` and `extension(GlfwMonitor monitor)` blocks to add members to those two types. **Verified** (`Brutal.Glfw/Generated/Libraries/Glfw.Native.Win32.gen.cs`, `Win32Extensions`).

## Skipped public types

Rows give the reason the type has no entry of its own above. Generated types are covered by the generated bindings table and by the two generated reference pages.

| Type | Reason |
| --- | --- |
| `Glfw.Constants` | Generated constant container; documented as a group in the generated bindings table. |
| `GlfwGamepadState` | Generated interop struct for `GLFWgamepadstate`; members are the two fixed buffers and nothing else. |
| `GlfwAllocator` | Generated interop struct passed to `InitAllocator`; built by the hand-written method. |
| `GlfwGammaRamp` | Generated interop struct; produced and consumed by `GlfwMonitor.GammaRamp`. |
| `GlfwImage` | Generated interop struct used by cursor and icon calls. |
| `GlfwVidMode` | Generated interop struct returned by `GlfwMonitor.VideoMode` and `VideoModes`. |
| `GlfwMonitorHandle`, `GlfwWindowHandle`, `GlfwCursorHandle` | Generated empty sequential structs used only as pointer targets. |
| `GlfwAllocateUnmanagedCallback`, `GlfwReallocateUnmanagedCallback`, `GlfwDeallocateUnmanagedCallback` | Generated unmanaged allocator delegates; the public use is `Glfw.InitAllocator`. |
| `GlfwErrorUnmanagedCallback`, `GlfwMonitorUnmanagedCallback`, `GlfwJoystickUnmanagedCallback` | Generated bridges rooted by the `Glfw` static constructor. |
| `GlfwWindowPosUnmanagedCallback`, `GlfwWindowSizeUnmanagedCallback`, `GlfwWindowCloseUnmanagedCallback`, `GlfwWindowRefreshUnmanagedCallback`, `GlfwWindowFocusUnmanagedCallback`, `GlfwWindowIconifyUnmanagedCallback`, `GlfwWindowMaximizeUnmanagedCallback`, `GlfwFramebufferSizeUnmanagedCallback`, `GlfwWindowContentScaleUnmanagedCallback` | Generated window-state bridges used inside the `GlfwWindow` constructor. |
| `GlfwFocusEvent`, `GlfwIconifyEvent`, `GlfwMaximizeEvent`, `GlfwWindowAttribute`, `GlfwWindowHint`, `GlfwContextAttribute` | Generated enums; declaration and members are in the enum appendix. |
| `GlfwKey`, `GlfwKeyAction`, `GlfwMouseButton`, `GlfwButtonAction`, `GlfwModifier`, `GlfwInputMode`, `GlfwCursorMode`, `GlfwStandardCursor` | Generated enums; declaration and members are in the enum appendix. |
| `GlfwJoystickEvent`, `GlfwJoystickHat`, `GlfwGamepadAxis`, `GlfwGamepadButton`, `GlfwMonitorEvent`, `GlfwPlatform`, `GlfwErrorCode`, `GlfwInitHint`, `GlfwScrollFlags` | Generated enums; declaration and members are in the enum appendix. |
| `GlfwMouseButtonUnmanagedCallback`, `GlfwCursorPosUnmanagedCallback`, `GlfwCursorEnterUnmanagedCallback`, `GlfwScrollUnmanagedCallback`, `GlfwScrollDetailUnmanagedCallback`, `GlfwTrackpadZoomUnmanagedCallback`, `GlfwTrackpadRotateUnmanagedCallback`, `GlfwKeyUnmanagedCallback`, `GlfwCharUnmanagedCallback`, `GlfwCharModsUnmanagedCallback`, `GlfwDropUnmanagedCallback` | Generated input bridges used inside the `GlfwWindow` constructor. |
| `CocoaExtensions`, `EglExtensions`, `OSMesaExtensions`, `WaylandExtensions`, `Win32Extensions`, `X11Extensions` | Generated platform accessors, summarized in the platform extensions entry. |

## Full type index

[`glfw.index.md`](glfw.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Glfw --output docs/api/glfw.index.md --enums-output docs/api/glfw.enums.md --command "python docs/tools/gen_type_index.py Brutal.Glfw --output docs/api/glfw.index.md --enums-output docs/api/glfw.enums.md"`.

Full enum member list with values: [`glfw.enums.md`](glfw.enums.md).

## Inferences

None.

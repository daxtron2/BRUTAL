# ImGui add-on API

**Namespaces:** `Brutal.ImGuiApi.Abstractions`, `Brutal.ImGuiApi.Backends`, `Brutal.ImGuiApi.Extensions`, `Brutal.ImGuiApi.FreeType`, `Brutal.ImPlotApi`
**Libraries:** `Brutal.ImGui.Abstractions`, `Brutal.ImGui.Backends`, `Brutal.ImGui.Extensions`, `Brutal.ImGui.FreeType`, `Brutal.ImPlot`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and pinned packages)
**Package differences:** See [`imgui.md`](imgui.md) for the family comparison. Per package: Abstractions 20/20, Backends 7/7, Extensions 2/2, FreeType 3/3, ImPlot 115/115; 0 checkout-only and 0 kind mismatches.

## Hand-written types

### Namespace `Brutal.ImGuiApi.Abstractions`

#### `ConsoleColor`

```csharp
public static class ConsoleColor
{
    public static uint ColorConvertFloat4ToU32(float4 inVector);

    public static class Float4
    {
        public static readonly float4 Grey, DarkGrey, Orange, Red, RedTransparent, DarkRed, Black,
            Yellow, YellowTransparent, Blue, BlueTransparent, Green, GreenTransparent, GreenGrey,
            HalfTransparent, Transparent, Cyan, Magenta, White, WhiteTransparent, DarkGreyTransparent,
            LightBlue, GreyTransparent;
    }

    public static class Integer
    {
        public static readonly uint White, WhiteTransparent, Black, Grey, DarkGrey, Yellow,
            YellowTransparent, GreenTransparent, Orange, Red, RedTransparent, Green, GreenGrey,
            Blue, LightBlue, BlueTransparent, HalfTransparent, Transparent, DarkGreyTransparent,
            GreyTransparent;
    }
}
```

- **Returns:** `ColorConvertFloat4ToU32` packs the channels into `0xAABBGGRR` with truncating `255 * channel` casts.
- **Behavior:** `Float4` holds the named colors as floating point; `Integer` holds the same names already packed. Not every name exists in both nested classes.
- **Verified** (`Brutal.ImGui.Abstractions/ConsoleWindow/ConsoleColor.cs`, all members)

#### `ConsoleLineColors` and `ConsoleLogEntry`

```csharp
public static class ConsoleLineColors
{
    public static readonly ImColor8 Default;   // new(178, 178, 178, 255)
}

public struct ConsoleLogEntry()
{
    public ImColor8 Color;
    public ConsoleWindow.RingBuffer.SpanHandle TextSpanHandle;
    public ConsoleWindow.RingBuffer.SpanHandle TimeSpanHandle;
    public float ActiveTime;
    public bool IsEmpty { get; }
}
```

- **Behavior:** `IsEmpty` is true when `TextSpanHandle.Length == 0`. The handles point into the console ring buffer and carry a generation used to detect stale entries.
- **Verified** (`Brutal.ImGui.Abstractions/ConsoleWindow/ConsoleLogEntry.cs`, all members)

#### `ConsoleWindow`

```csharp
public class ConsoleWindow : ILoggerProvider
{
    public const int DEFAULT_LOG_TIME = 5;
    public const int INITIAL_BUFFER_CAPACITY = 128;

    public TerminalInterface Terminal;
    public readonly RingBuffer Storage;
    public bool IsOpen { get; }

    public static ImColor8 InfoColor, DebugColor, WarningColor, ErrorColor, CriticalColor, TraceColor;
    public float FontScale;
    public ImFontPtr FontPtr;

    public ConsoleWindow();
    public ConsoleWindow(ByteSize bufferSize);

    public ImFontPtr GetDefaultFont();
    public ILogger CreateLogger(string categoryName);
    public void OnLog(string categoryName, LogLevel logLevel, string message);
    public void Show();
    public void Hide();
    public void EnableMessageFading();
    public void DisableMessageFading();

    public void Draw(float2 viewportPosition, float2 viewportSize, float unscaledDeltaTime, bool noFade = false);
    public void Draw(ref ConsoleLogEntry line, ref float2 inputSize, bool isShown, float unscaledDeltaTime, bool noFade = false);
    public void DrawStats();

    public void Submit(string input);
    public void ClearConsole();
    public void PrintMessage(string message);
    public void Print(string text, int timeToShow = DEFAULT_LOG_TIME);
    public void Print(ImString text, int timeToShow = DEFAULT_LOG_TIME);
    public void Print(ReadOnlySpan<char> text, int timeToShow = DEFAULT_LOG_TIME);
    public void Print(ReadOnlySpan<byte> text, int timeToShow = DEFAULT_LOG_TIME);
    public void Print(ImString text, ImColor8 color, int timeToShow = DEFAULT_LOG_TIME);
    public void Print(ReadOnlySpan<byte> text, ImColor8 color, int timeToShow = DEFAULT_LOG_TIME);
    public void Print(ReadOnlySpan<char> text, ImColor8 color, int timeToShow = DEFAULT_LOG_TIME);
    public void SwapBuffers();

    public enum Actions { Up, Down, Submit, Toggle }
    public bool HandleInputAction(Actions action);

    public void Dispose();

    public class RingBuffer(ByteSize capacity)
    {
        public readonly record struct SpanHandle(int Offset, int Length, uint Generation);
        public int CurrentPosition { get; }
        public uint Generation { get; }
        public Span<byte> Destination { get; }
        public SpanHandle Advance(int bytesWritten, bool nullTerminate, int start);
        public void EnsureCapacity(int requiredBytes);
        public SpanHandle Append(ReadOnlySpan<byte> value);
        public ReadOnlySpan<byte> AppendToSpan(ReadOnlySpan<byte> value);
        public SpanHandle Append(ReadOnlySpan<char> value);
        public ReadOnlySpan<byte> AppendToSpan(ReadOnlySpan<char> value);
        public void Reset();
        public bool TokenIsStale(SpanHandle spanHandle);
        public ReadOnlySpan<byte> GetSpan(SpanHandle spanHandle);
    }
}
```

- **Parameters:** `bufferSize` is the ring-buffer capacity; the default constructor uses 2 MiB. `Print` takes text and either a fade time or a color, or both. `Draw` takes viewport geometry and the unscaled frame time.
- **Returns:** `CreateLogger` returns a `ConsoleWindowLogger`; `GetDefaultFont` returns the first atlas font or adds the default; `HandleInputAction` returns `true` when it consumed the action.
- **Behavior:** `Print` copies text into one of two locked pending buffers with a timestamp. `SwapBuffers` flips the pending buffer, applies its messages to `Storage`, and pushes `ConsoleLogEntry` values into a growable ring. `Draw` calls `SwapBuffers` first, pushes the font and style, draws a fixed full-viewport window, pops the font, and fades entries by `ActiveTime`. `Show`, `Hide`, `Submit`, and `HandleInputAction` manage the input line and a small command history.
- **Threading or ordering:** `Print`, `SwapBuffers`, and `ClearConsole` take a private lock, so logging from other threads is supported. `Draw` and any ImGui call must run on the render thread. `FontPtr` is filled on the first `Draw`.
- **Exceptions:** `Print` with text beyond the 1 MiB pending buffer trips a `Debug.Assert` and skips the write. Nothing else throws.
- **Verified** (`Brutal.ImGui.Abstractions/ConsoleWindow/ConsoleWindow.cs`, all members; the sample prints, swaps, clears, and re-swaps without a frame)

#### `ConsoleWindowLogger`

```csharp
public class ConsoleWindowLogger : ILogger, IDisposable
{
    public static Func<LogLevel, string, string, string>? LogFormatter { get; set; }
    public ConsoleWindowLogger(ConsoleWindow consoleWindow, string categoryName);

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter);
    public bool IsEnabled(LogLevel logLevel);   // always true
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull;  // returns null
    public void Dispose();
}
```

- **Behavior:** Formats the state through `formatter`, optionally rewrites the message through `LogFormatter(level, category, message)`, and calls `ConsoleWindow.OnLog`. `OnLog` maps `LogLevel` to the static colors and treats `None` like `Information`.
- **Exceptions:** `OnLog` throws `ArgumentOutOfRangeException` for an undefined log level.
- **Verified** (`ConsoleWindow.cs`, `ConsoleWindowLogger`, `OnLog`; `ConsoleWindow.Print`, the sample uses `CreateLogger`)

#### `TableString` and `TableString.Row`

```csharp
public class TableString
{
    public readonly struct Row
    {
        public readonly string[] Values;
        public Row(string[] values);
        public static Row Create(params string[] values);
        public void ToConsole(ConsoleWindow console);
    }

    public void AddRow(params string[] values);
    public void AddRow(Row toRow);
    public void Sort();
    public void ToConsole(ConsoleWindow console);
}
```

- **Behavior:** `ToConsole` measures each column, then prints rows as `| value | value |` with padding, one console line per row. `Sort` orders rows by the first column with ordinal comparison.
- **Verified** (`Brutal.ImGui.Abstractions/ConsoleWindow/TableString.cs`, all members)

#### `TerminalInterface`, `TerminalInterfaceOutputType`, `TerminalInterfaceException`

```csharp
public enum TerminalInterfaceOutputType { Message, Error }

public class TerminalInterface
{
    public static LogCategory Log;
    public event Action<string, TerminalInterfaceOutputType>? OnOutput;

    public TerminalInterface(ConsoleWindow consoleWindow);

    public void Execute(params ReadOnlySpan<string> inInput);
    public bool Execute(string inInput);
    public void RegisterObject(object inObject);
    public void UnregisterObject(object inObject);
    public void RegisterCommand(Delegate inCallback, object? inObject = null);
}

public class TerminalInterfaceException : Exception
{
    public TerminalInterfaceException(string message);
}
```

- **Parameters:** `inInput` is one or more command lines. `inObject` groups instance commands by owner.
- **Returns:** The `string` overload returns `false` only when a command fails with `TerminalInterfaceException`; the span overload discards the results.
- **Behavior:** The constructor registers the built-in `clear` and `help` commands. `Execute` splits on `;` outside quotes, then dispatches by lowercased command name. `RegisterObject` registers every method with `TerminalActionAttribute`. `RegisterCommand` requires the attribute and stores the command under the attribute name.
- **Threading or ordering:** Not synchronized. `OnOutput` runs on the thread that calls `Execute`.
- **Exceptions:** `RegisterObject` and `RegisterCommand` throw `TerminalInterfaceException` for a missing attribute or an unsupported signature. `UnregisterObject` never throws.
- **Verified** (`Brutal.ImGui.Abstractions/ConsoleWindow/Terminal/TerminalInterface.cs`, all members; `TerminalInterfaceException.cs`; the sample registers, executes, fails a parse, and unregisters commands)

#### `TerminalActionAttribute` and `ArgParseMode`

```csharp
public enum ArgParseMode { Default, Unparsed }

[AttributeUsage(AttributeTargets.Method)]
public class TerminalActionAttribute : Attribute
{
    public TerminalActionAttribute(string commandName, string description = "",
        ArgParseMode parsingMode = ArgParseMode.Default);

    public string CommandName { get; }   // lowercased in the constructor
    public string Description { get; }
    public ArgParseMode ParsingMode { get; }
}
```

- **Behavior:** `ArgParseMode.Default` splits arguments with `System.CommandLine` and converts each to the parameter type. `ArgParseMode.Unparsed` requires exactly one `string` parameter and passes the raw argument text.
- **Exceptions:** `Command`'s constructor throws `TerminalInterfaceException` when `Unparsed` is combined with any other signature.
- **Verified** (`ConsoleWindow/Terminal/TerminalCallbackAttribute.cs`, all members; `Terminal/TerminalCommand.cs`, `CreateArgDefinitions`; the sample uses both modes)

#### `Command` and `ArgDefinition`

```csharp
public struct ArgDefinition
{
    public string Name;
    public Type Type;
    public bool HasDefault;
    public override string ToString();
}

public readonly struct Command
{
    public Command(Delegate callback, string description, ArgParseMode parsingMode);

    public string Description { get; }
    public ArgParseMode ParsingMode { get; }
    public IReadOnlyList<ArgDefinition> GetDefinitions { get; }
    public void Issue(string[]? args);
}
```

- **Parameters:** `callback` supplies the parameter list that becomes the argument definitions.
- **Behavior:** `Issue` parses the strings with `Convert.ChangeType` into the parameter types, substitutes `Type.Missing` for omitted optional parameters, and invokes the delegate by reflection. Too many arguments, a missing required argument, or a failed conversion throws `TerminalInterfaceException`.
- **Exceptions:** `TerminalInterfaceException` for arity and conversion failures; `CreateArgDefinitions` also throws it for an unsupported parameter type.
- **Verified** (`ConsoleWindow/Terminal/TerminalCommand.cs`, all members; the sample drives typed `int` arguments and a conversion failure)

#### `ImGuiUtils`

```csharp
public static class ImGuiUtils
{
    public static void SetLastFocusOnAppearing(bool force = false);
    public static void TextShadow(ImString text, ImColor8 color);
}
```

- **Behavior:** `SetLastFocusOnAppearing` calls `ImGui.SetKeyboardFocusHere(-1)` when `force` is true, the last item is hovered, or an item is focused but not active and the left mouse button is not down. `TextShadow` draws the text twice, once offset by `(1, 1)` with a transparent text color and once at the original position with `color`, then restores the cursor and style. It returns early for empty text.
- **Threading or ordering:** Both call ImGui and must run inside a frame and a window.
- **Verified** (`Brutal.ImGui.Abstractions/ImGuiUtils.cs`, both members)

### Namespace `Brutal.ImGuiApi.Backends`

#### `IPlatformBackend` and `IRendererBackend`

```csharp
public interface IPlatformBackend : IDisposable
{
    public void NewFrame();
}

public interface IRendererBackend : IDisposable
{
    public void NewFrame();
}
```

- **Behavior:** `NewFrame` prepares the backend for the ImGui frame that follows. The interfaces carry no render method, so a renderer backend's draw call is reached through its concrete class.
- **Verified** (`Brutal.ImGui.Backends/Interfaces/IPlatformBackend.cs`; `IRendererBackend.cs`; `OpenGlBackend.RenderDrawData` and `VulkanBackend.RenderDrawData` are declared on the classes, not the interface)

#### `GlfwBackend`

```csharp
public partial class GlfwBackend : IPlatformBackend
{
    public enum ClientApi { Unknown, OpenGL, Vulkan }

    public GlfwBackend(GlfwWindow window, ClientApi clientApi);
    public void NewFrame();
    public void Dispose();
}
```

- **Parameters:** `window` is an existing GLFW window. `clientApi` selects the graphics API used by multi-viewport secondary windows; `OpenGL` makes the main window the share context.
- **Behavior:** The constructor requires a current ImGui context and an empty `io.BackendPlatformUserData`. It writes `io.BackendPlatformName`, sets the platform backend flags, installs the clipboard hooks, creates cursors, subscribes to the window's input events, registers monitors, stores a `GCHandle` to the window in the main viewport, and on Windows replaces the window procedure. `NewFrame` copies window size, framebuffer scale, time step, mouse state, cursor, and gamepads into ImGui. `Dispose` removes the subscriptions, frees the cursors and handles, calls `ImGui.DestroyPlatformWindows`, restores the window procedure, and clears the flags.
- **Threading or ordering:** Construct after `ImGui.CreateContext` and after the window exists. `NewFrame` runs once per frame before `ImGui.NewFrame`.
- **Exceptions:** `InvalidOperationException` when another platform backend is installed or the previous window procedure cannot be read.
- **Verified** (`Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.cs`, the constructor, `NewFrame`, `Dispose`, `ClientApi`)

#### `OpenGlBackend`

```csharp
public partial class OpenGlBackend : IRendererBackend
{
    public OpenGlBackend();
    public void NewFrame();
    public unsafe void RenderDrawData(ImDrawDataPtr drawData);
    public unsafe void Dispose();
}
```

- **Parameters:** None. `RenderDrawData` takes the draw data returned by `ImGui.GetDrawData()`.
- **Behavior:** The constructor requires a current OpenGL context. It sets the renderer name and flags, reads the GL version, enables clip-origin handling at 4.50 or later or when `GL_ARB_clip_control` is exposed, initializes multi-viewport support, and creates the shader and buffers. `RenderDrawData` returns early for a zero-sized target, uploads pending textures, backs up GL state, draws each command list with its scissor rectangle, and restores state. `Dispose` frees the `GCHandle`, clears the flags, shuts down platform windows, and destroys the device objects.
- **Threading or ordering:** Construct and render on the thread that owns the GL context. Dispose after the last `RenderDrawData`.
- **Exceptions:** Native OpenGL errors are not converted to exceptions.
- **Verified** (`Brutal.ImGui.Backends/RendererBackends/OpenGlBackend.cs`, all members)

#### `VulkanBackend` and `VulkanBackend.CreateInfo`

```csharp
public partial class VulkanBackend : IRendererBackend
{
    public struct CreateInfo
    {
        public required DeviceEx Device;
        public required Queue GraphicsQueue;
        public required VkRenderPass RenderPass;
        public int SubPass;
        public required int MinImageCount;
        public required int ImageCount;
        public required VkSampleCountFlags SampleCount;
        public required int DescriptorPoolSize;
        public ByteSize MinAllocationSize;
    }

    public unsafe VulkanBackend(in CreateInfo info);
    public void NewFrame();
    public void RenderDrawData(ImDrawDataPtr drawData, CommandBuffer commandBuffer);
    public ImTextureRef AddTexture(VkSampler sampler, VkImageView imageView, VkImageLayout imageLayout);
    public void RemoveTexture(ImTextureRef texture);
    public unsafe void Dispose();
}
```

- **Parameters:** `RenderPass`, `SubPass`, image counts, and sample count describe the target used by the draw lists. `AddTexture` registers an external sampled image.
- **Returns:** `AddTexture` returns the `ImTextureRef` that widgets can draw.
- **Behavior:** The constructor requires a current ImGui context and an empty `io.BackendRendererUserData`, asserts the required fields, creates a sampler, descriptor pool, pipeline layout, shaders, pipeline, and texture command buffer, and allocates viewport data. `RenderDrawData` records into the caller's command buffer without beginning or ending the render pass. `Dispose` destroys device objects, frees the main viewport data, shuts down platform windows, and clears the flags.
- **Threading or ordering:** Construct on the device-owning thread. `RenderDrawData` must run between the caller's `vkCmdBeginRenderPass` and `vkCmdEndRenderPass`.
- **Exceptions:** The private `Assert` throws a plain `Exception` for a non-null `BackendRendererUserData`, a null device or queue, a non-positive descriptor pool, `MinImageCount < 2`, or `ImageCount < MinImageCount`.
- **Verified** (`Brutal.ImGui.Backends/RendererBackends/VulkanBackend.cs`, `CreateInfo`, the constructor, `RenderDrawData`, `AddTexture`, `RemoveTexture`, `Dispose`)

### Namespace `Brutal.ImGuiApi.Extensions`

#### `ImGuiEx`

```csharp
public static partial class ImGuiEx
{
    public static bool CheckboxFlags<T>(ImString label, ref T flags, T flagsValue) where T : Enum;
    public static bool Combo<T>(ImString label, ref T currentItem, ReadOnlySpan<Ptr<byte>> items, int popupMaxHeightInItems = -1) where T : Enum;
    public static bool Combo<T>(ImString label, ref T currentItem, scoped RefString8Array items, int popupMaxHeightInItems = -1) where T : Enum;
    public static bool Combo<T>(ImString label, ref T currentItem, ImString itemsSeparatedByZeros, int popupMaxHeightInItems = -1) where T : Enum;
    public static bool Combo<T>(ImString label, ref T currentItem, ComboGetter getter, nint userData, int itemsCount, int popupMaxHeightInItems = -1) where T : Enum;
    public static bool RadioButton<T>(ImString label, ref T v, T vButton) where T : Enum;

    public static bool ColorPicker3(ImString label, ref float4 col, ImGuiColorEditFlags flags = default);
    public static bool ColorEdit3(ImString label, ref float4 col, ImGuiColorEditFlags flags = default);

    public static bool DragScalar<T>(ImString label, ImGuiDataType dataType, ref T pData, float vSpeed = 1f, T? pMin = null, T? pMax = null, ImString format = default, ImGuiSliderFlags flags = default) where T : unmanaged;
    public static bool SliderScalar<T>(ImString label, ImGuiDataType dataType, ref T pData, T pMin, T pMax, ImString format = default, ImGuiSliderFlags flags = default) where T : unmanaged;
    public static bool InputScalar<T>(ImString label, ImGuiDataType dataType, ref T pData, T? pStep = null, T? pStepFast = null, ImString format = default, ImGuiInputTextFlags flags = default) where T : unmanaged;

    public static bool DragScalarN<T>(ImString label, ImGuiDataType dataType, Span<T> pData, float vSpeed = 1f, T? pMin = null, T? pMax = null, ImString format = default, ImGuiSliderFlags flags = default) where T : unmanaged;
    public static bool SliderScalar<T>(ImString label, ImGuiDataType dataType, Span<T> pData, T pMin, T pMax, ImString format = default, ImGuiSliderFlags flags = default) where T : unmanaged;
    public static bool InputScalar<T>(ImString label, ImGuiDataType dataType, Span<T> pData, T? pStep = null, T? pStepFast = null, ImString format = default, ImGuiInputTextFlags flags = default) where T : unmanaged;

    public static float4 ColorConvertHSVtoRGB(float4 hsv);
}
```

- **Parameters:** The enum overloads reuse the `int`-backed ImGui signatures. The scalar overloads take a type tag and either one value or a span of values.
- **Returns:** Widget members return the native `bool`. `ColorConvertHSVtoRGB` returns an RGBA `float4`.
- **Behavior:** The enum helpers reinterpret the enum as `int` with `Unsafe.As`. The span overloads call the `*N` native entry points with `pData.Length`. `ColorPicker3` and `ColorEdit3` pass a `float3*` into the `float4` reference, so the alpha component is ignored. `ColorConvertHSVtoRGB` keeps the input `W` as the output alpha.
- **Threading or ordering:** Widget members must run inside a frame. `ColorConvertHSVtoRGB` is a pure conversion.
- **Exceptions:** The enum helpers throw `ArgumentException` when the enum is not four bytes wide.
- **Verified** (`Brutal.ImGui.Extensions/ImGui.extensions.cs`, all members; `CheckEnumIsIntSized`; the sample checks `ColorConvertHSVtoRGB` and `CheckboxFlags` inside a frame)

#### `ImGuiCompatibilityEx`

```csharp
public abstract partial class ImGuiCompatibilityEx : ImGui
{
    // Compatibility/ImGui.Compatibility.cs
    public static bool InputText(ImString label, ref string input, uint maxLength,
        ImGuiInputTextFlags flags = ImGuiInputTextFlags.None, ImGuiInputTextCallback? callback = null,
        IntPtr userData = 0);
    public static bool MenuItem(ImString label, bool selected_obsolete);
    public static bool MenuItem(ImString label, bool selected_obsolete, bool enabled_obsolete);
    public static bool BeginChild(ImString strId, ImGuiChildFlags childFlags_obsolete);
    public static bool BeginChild(ImString strId, float2? size, ImGuiWindowFlags windowFlags_obsolete);

    // Compatibility/ImGui.Compatibility.Internals.cs
    public static ImGuiWindowPtr GetCurrentWindow();

    // Compatibility/ImGui.Compatibility.Obsolete.cs
    public static void TextUnformatted(ImString text);
    public static void Image(ImTextureID user_texture_id, float2 image_size, float4? tint_col = default);
    public static void Image(ImTextureID user_texture_id, float2 image_size, float2 uv0, float2 uv1);
    public static void PushFont(ImFontPtr font);
    public static void SetWindowFontScale(float scale);
}
```

- **Behavior:** Every member is `[Obsolete(..., error: false)]` and forwards to the current API, except `SetWindowFontScale`, which throws `NotImplementedException`. `InputText(ref string)` allocates an `ImInputString` of `maxLength` and copies the text back on change. `PushFont(font)` forwards to `PushFont(font, font.LegacySize)`. `GetCurrentWindow` forwards to `Brutal.ImGuiApi.Internal.ImGui.GetCurrentWindow`.
- **Exceptions:** `SetWindowFontScale` throws `NotImplementedException`; the `InputText` shim throws the same exceptions as `new ImInputString` when `maxLength` is too small for the text.
- **Verified** (`Brutal.ImGui.Extensions/Compatibility/ImGui.Compatibility.cs`, `ImGui.Compatibility.Internals.cs`, `ImGui.Compatibility.Obsolete.cs`, all members; the sample calls `TextUnformatted` under a warning suppression)

### Namespace `Brutal.ImGuiApi.FreeType`

All three types in this package are generated.

```csharp
public partial class ImGuiFreeType
{
    public static unsafe ImFontLoaderPtr GetFontLoader();
    public static unsafe void SetAllocatorFunctions(ImGuiMemAllocFunc allocFunc, ImGuiMemFreeFunc freeFunc, Ptr userData = default);
    public static unsafe void SetAllocatorFunctions(delegate* unmanaged[Cdecl]<nuint, void*, void*> allocFunc, delegate* unmanaged[Cdecl]<void*, void*, void> freeFunc, Ptr userData = default);
    public static unsafe bool DebugEditFontLoaderFlags(ref ImGuiFreeTypeLoaderFlags pFontLoaderFlags);

    public unsafe partial class PInvoke
    {
        [LibraryImport("imgui_freetype")] public static unsafe partial ImFontLoader* GetFontLoader();
        [LibraryImport("imgui_freetype")] public static unsafe partial void SetAllocatorFunctions(nint alloc_func, nint free_func, void* user_data);
        [LibraryImport("imgui_freetype")] public static unsafe partial Bool8 DebugEditFontLoaderFlags(ImGuiFreeTypeLoaderFlags* p_font_loader_flags);
    }
}

[Flags]
public enum ImGuiFreeTypeLoaderFlags : int { /* 11 members, see the enum appendix */ }
```

- **Behavior:** `GetFontLoader` returns the native loader to assign to a font atlas. The allocator overloads register FreeType's allocation hooks. `DebugEditFontLoaderFlags` draws a debug editor for the flags. The enum declares `None`, `NoHinting`, `NoAutoHint`, `ForceAutoHint`, `LightHinting`, `MonoHinting`, `Bold`, `Oblique`, `Monochrome`, `LoadColor`, and `Bitmap`.
- **Threading or ordering:** The allocator hooks are process-wide and must be set before fonts are loaded.
- **Exceptions:** `DllNotFoundException` when `imgui_freetype` cannot load. The pinned native package ships only `imgui_freetype.dll`, whose import table names `freetype.dll`; that file and its own `zlib.dll` and `png18.dll` dependencies come from the separate `Ahwoo.BRUTAL.FreeType` and `Ahwoo.BRUTAL.ZLib` packages, not from any ImGui package. Loading the loader therefore requires those native assets beside it. **Verified against the package** (`Ahwoo.BRUTAL.ImGui.FreeType.Native@2026.10.3`, `runtimes/win-x64/native/` holds one DLL; a PE import-table read lists `freetype.dll`; copying `freetype.dll`, `zlib.dll`, and `png18.dll` beside it made `GetFontLoader` return a non-null loader).
- **Verified** (`Brutal.ImGui.FreeType/Generated/Functions/ImGuiFreeType.gen.cs`; `Generated/PInvoke/GetFontLoader.gen.cs`, `SetAllocatorFunctions.gen.cs`, `DebugEditFontLoaderFlags.gen.cs`; `Generated/Enums/ImGuiFreeTypeLoaderFlags.gen.cs`)

### Namespace `Brutal.ImPlotApi`

#### `Constants`

```csharp
public static partial class Constants
{
    public static readonly float4 IMPLOT_AUTO_COL;   // new(0, 0, 0, -1)
    public const int IMPLOT_AUTO = -1;               // generated
    public const string IMPLOT_VERSION = "0.17";     // generated
}
```

- **Behavior:** `IMPLOT_AUTO` and `IMPLOT_VERSION` are generated; `IMPLOT_AUTO_COL` is hand-written because it is a `float4` sentinel.
- **Verified** (`Brutal.ImPlot/Manual/Macros.manual.cs`, `IMPLOT_AUTO_COL`; `Generated/Macros.gen.cs`, `IMPLOT_AUTO`, `IMPLOT_VERSION`; the sample checks both constants)

#### `ImPlot`

Hand-written members of the ImPlot root class.

```csharp
public partial class ImPlot
{
    public static void PlotLine(ImString labelId, ReadOnlySpan<float2> values,
        ImPlotLineFlags flags = default, int offset = 0);
    public static void PlotLine(ImString labelId, ReadOnlySpan<double2> values,
        ImPlotLineFlags flags = default, int offset = 0);
    public static void PlotShaded(ImString labelId, ReadOnlySpan<float2> values, double yref = 0d,
        ImPlotShadedFlags flags = default, int offset = 0);
}
```

- **Parameters:** `values` is a tightly packed interleaved x/y array. `offset` skips leading points.
- **Behavior:** Each overload takes the address of the first component as x, the next as y, and passes the element stride (`sizeof(float2)` or `sizeof(double2)`). `PlotShaded` fills between the line and `yref`.
- **Threading or ordering:** Must run inside an ImGui frame and between `ImPlot.BeginPlot` and `ImPlot.EndPlot`.
- **Exceptions:** None managed.
- **Verified** (`Brutal.ImPlot/Manual/PlotLine.manual.cs`, both overloads; `PlotShaded.manual.cs`; the sample plots three points and observes more vertices than the baseline frame)

#### `ImPlot.Internal` and `ImPlot.Internal.PInvoke`

```csharp
public abstract partial class ImPlot
{
    public abstract partial class Internal : Brutal.ImPlotApi.ImPlot
    {
        public new abstract class PInvoke : Brutal.ImPlotApi.Internal.PInvoke;
    }
}

namespace Brutal.ImPlotApi.Internal
{
    public abstract partial class PInvoke : Brutal.ImPlotApi.ImPlot.PInvoke;
}
```

- **Behavior:** Same bridge pattern as `ImGui.Internal`: internal-header functions are reachable as `ImPlot.Internal.*`, and `ImPlot.Internal.PInvoke` exposes the internal imports.
- **Verified** (`Brutal.ImPlot/Manual/ImPlot.Internal.cs`, both declarations)


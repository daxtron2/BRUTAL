/*
 * DocsImGui
 *
 * Runs Dear ImGui without a window: creates a context, sets the display size
 * and delta time, builds an auto-sized frame and two sized frames, and inspects
 * the resulting draw data.
 * Also exercises the hand-written layer that does not need a backend:
 * ImString and ImString interpolation, ImInputString, ImVector<T>, ImColor8,
 * ImGuiTextFilter, the typed handles (ImGuiID, ImGuiKeyChord, ImTextureID,
 * ImFontAtlasRectId), ImGuiOnceUponAFrame, the explicit-layout dock types,
 * the va_list packer, and ImException.
 *
 * The add-on packages are exercised in place: the gui extensions (ImGuiEx,
 * compatibility shims), the console window and terminal interface from
 * Abstractions, and ImPlot's hand-written PlotLine overload.
 *
 * The checks also cover the behaviors that need no window or GPU: the arena
 * throw when a chunk cannot fit, allocating an ImVector before any context
 * exists, the font atlas count across context creation and the first frame, an
 * auto-sized window's empty first frame, the copy ImGui makes of an
 * AddCallback user-data payload, and the dock node setting offsets read back
 * from native parsing.
 *
 * Prints SKIPPED and exits 0 when the native imgui library is not loadable or
 * a context cannot be created. Prints SKIPPED for the ImPlot block when the
 * native implot library is not loadable. A skip is never a pass.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.BRUTAL.ImGui@2026.10.3
#:package Ahwoo.BRUTAL.ImGui.Abstractions@2026.10.3
#:package Ahwoo.BRUTAL.ImPlot@2026.10.3

using Brutal;
using Brutal.ImGuiApi;
using Brutal.ImGuiApi.Abstractions;
using Brutal.ImGuiApi.Extensions;
using Brutal.ImPlotApi;
using Brutal.Numerics;
using Brutal.Pointers;
using Brutal.Strings;

static void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}");
    if (!condition)
        Environment.ExitCode = 1;
}

static void CheckEqual<T>(string name, T actual, T expected)
    where T : IEquatable<T>
{
    Check($"{name} == {expected} (got {actual})", actual.Equals(expected));
}

// A draw callback is only invoked by a renderer backend. This sample has none, so the
// callback only needs to be a valid function pointer for AddCallback to store.
static unsafe void NoOpDrawCallback(ImDrawList* parentList, ImDrawCmd* cmd) { }

// --- Allocation without a context ----------------------------------------

// ImGui documents its allocator functions as independent of the current context, so an
// ImVector must be usable before any context exists.
try
{
    Check("GetCurrentContext is null before CreateContext", ImGui.GetCurrentContext().IsNull());
    var preContextVector = new ImVector<int>();
    preContextVector.Add(11);
    Check(
        "ImVector allocates and writes without a current ImGui context",
        preContextVector.Count == 1 && preContextVector[0] == 11
    );
    preContextVector.Clear();
    Check(
        "ImVector frees without a current ImGui context",
        preContextVector.Count == 0 && preContextVector.Capacity == 0 && preContextVector.Data.IsNull()
    );
}
catch (DllNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the imgui native library is not loadable: {ex.Message}");
    return;
}
catch (EntryPointNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the imgui native library is missing an entry point: {ex.Message}");
    return;
}

// --- Native load and context ---------------------------------------------

ImGuiContextPtr context;
try
{
    context = ImGui.CreateContext();
}
catch (DllNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the imgui native library is not loadable: {ex.Message}");
    return;
}
catch (EntryPointNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the imgui native library is missing an entry point: {ex.Message}");
    return;
}

if (context.IsNull())
{
    Console.WriteLine("SKIPPED: ImGui.CreateContext returned a null context");
    return;
}

try
{
    Check("CreateContext returned a non-null context", !context.IsNull());
    unsafe
    {
        Check("GetCurrentContext returns the created context", ImGui.GetCurrentContext().Ptr == context.Ptr);
    }

    var io = ImGui.GetIO();
    Check("GetIO returned a non-null pointer", !io.IsNull());

    io.DisplaySize = new float2(320f, 240f);
    io.DeltaTime = 1f / 60f;
    Check("io.DisplaySize round-trips", io.DisplaySize.X == 320f && io.DisplaySize.Y == 240f);
    Check("io.DeltaTime round-trips", Math.Abs(io.DeltaTime - (1f / 60f)) < 1e-9f);

    io.IniFilename = null; // Do not write imgui.ini.
    // Claim a texture-capable renderer so ImGui builds the font atlas during the frame.
    io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

    // The atlas is created empty; the default font is added by the first frame that
    // builds it (ImGui::NewFrame -> font update), not by CreateContext.
    CheckEqual("the font atlas starts with no fonts after context creation", io.Fonts.Fonts.Count, 0);
    Check("io.FontDefault is null after context creation", io.FontDefault.IsNull());
    // --- ImString -------------------------------------------------------

    ImString hello = "hello"u8;
    CheckEqual("ImString.Length of \"hello\"", hello.Length, 5);
    CheckEqual("ImString round-trips through ToString", hello.ToString(), "hello");
    CheckEqual("ImString interpolation", $"a{42}{hello}".ToString(), "a42hello");
    Check("ImString.Empty is empty and not null", ImString.Empty.IsEmpty && !ImString.Empty.IsNull());
    Check("ImString.Null is null", ImString.Null.IsNull());
    Check("ImString.Null is set but not unset", ImString.Null.IsSet && !ImString.Null.IsUnset);
    Check("a default ImString is unset", default(ImString).IsUnset && !default(ImString).IsSet);
    ReadOnlySpan<byte> utf8 = "bytes"u8;
    ImString fromUtf8 = utf8;
    CheckEqual("ImString from a UTF-8 literal", fromUtf8.ToString(), "bytes");
    Ptr<byte> nullPointer = (Ptr<byte>)(nint)0;
    ImString nullTerminated = nullPointer;
    Check("ImString from a null pointer is null", nullTerminated.IsNull());

    var utf16 = new char[16];
    var formatted = hello.TryFormat(utf16, out var charsWritten, default, null);
    Check(
        "ImString TryFormat(Span<char>) reports false on success",
        !formatted && charsWritten == 5 && utf16[..charsWritten].SequenceEqual("hello")
    );

    // --- ImInputString --------------------------------------------------

    var input = new ImInputString(16, "abc"u8);
    CheckEqual("ImInputString.Length", input.Length, 3);
    CheckEqual("ImInputString round-trips", input.ToString(), "abc");
    Check("ImInputString null-terminates the buffer", input.Buffer[input.Length] == 0);
    CheckEqual("ImInputString.Capacity is the buffer length", input.Capacity, 16);
    input.Value16 = "xy";
    CheckEqual("ImInputString.Value16 replaces the content", input.ToString(), "xy");
    input.SetValue("hello there"u8);
    CheckEqual("ImInputString.SetValue(UTF-8) replaces the content", input.ToString(), "hello there");
    input.Clear();
    Check("ImInputString.Clear empties the value", input.IsEmpty && input.Buffer[0] == 0);
    Check("ImInputStringExtensions.IsNullOrEmpty is true for null", ImInputStringExtensions.IsNullOrEmpty(null));

    var rejectedCapacity = false;
    try
    {
        _ = new ImInputString(0);
    }
    catch (ArgumentOutOfRangeException)
    {
        rejectedCapacity = true;
    }
    Check("ImInputString rejects a capacity below 1", rejectedCapacity);

    var rejectedLength = false;
    try
    {
        _ = new ImInputString(4, "abcd"u8);
    }
    catch (Exception ex)
    {
        rejectedLength = ex.GetType() == typeof(Exception);
    }
    Check("ImInputString rejects content that leaves no room for the null terminator", rejectedLength);

    // --- ArenaStringBuilder ---------------------------------------------

    var arena = new ArenaStringBuilder(8);
    var chunk = arena.Begin();
    Check("a fresh ArenaStringBuilder chunk is empty", chunk.Length == 0);
    arena.Append(ref chunk, 12345);
    CheckEqual("ArenaStringBuilder.Append writes into the chunk", chunk.Length, 5);
    Exception? arenaFull = null;
    try
    {
        // 5 written + 9 digits exceeds the 8-byte arena.
        arena.Append(ref chunk, 123456789);
    }
    catch (Exception ex)
    {
        arenaFull = ex;
    }
    Check(
        "ArenaStringBuilder throws ArgumentOutOfRangeException when a chunk cannot fit",
        arenaFull is ArgumentOutOfRangeException
    );

    // --- ImVector<T> ----------------------------------------------------

    var vector = new ImVector<int>();
    CheckEqual("a new ImVector has zero count", vector.Count, 0);
    vector.Add(3);
    vector.Add(1);
    vector.Add(2);
    CheckEqual("ImVector.Count after three adds", vector.Count, 3);
    CheckEqual("ImVector indexer", vector[1], 1);
    var sum = 0;
    foreach (var item in vector)
        sum += item;
    CheckEqual("ImVector enumerates without boxing", sum, 6);
    Check("ImVector grew its capacity", vector.Capacity >= 3);
    vector.Insert(0, 10);
    CheckEqual("ImVector.Insert shifts the tail", vector[1], 3);
    vector.RemoveAt(0);
    CheckEqual("ImVector.RemoveAt shifts back", vector[0], 3);
    Check("ImVector.Remove finds an existing value", vector.Remove(3));
    CheckEqual("ImVector.Count after Remove", vector.Count, 2);
    vector.Reset();
    Check("ImVector.Reset keeps capacity and clears count", vector.Count == 0 && vector.Capacity >= 3);
    vector.Clear();
    Check("ImVector.Clear frees the buffer", vector.Capacity == 0 && vector.Data.IsNull());

    // --- ImColor8 -------------------------------------------------------

    CheckEqual("ImColor8.White packs to 0xFFFFFFFF", ImColor8.White.AsUint(), 0xFFFFFFFFu);
    ImColor8 packed = 0xFF336699u;
    CheckEqual("ImColor8 converts from uint unchanged", packed.AsUint(), 0xFF336699u);
    CheckEqual("ImColor8.AsByte4 keeps channel order", packed.AsByte4().X, (byte)0x99);
    var white = ImColor8.White.AsFloat4();
    Check("ImColor8.AsFloat4 normalizes to 1", white.X == 1f && white.W == 1f);
    ImColor8 styleColor = ImGuiCol.Text;
    CheckEqual("ImColor8 from ImGuiCol matches GetColorU32", styleColor.AsUint(), ImGui.GetColorU32(ImGuiCol.Text).AsUint());

    // --- Typed handles --------------------------------------------------

    ImGuiID id = 7u;
    CheckEqual("ImGuiID converts from uint", id.Value, 7u);
    uint idBack = id;
    CheckEqual("ImGuiID converts back to uint", idBack, 7u);
    ImGuiKeyChord chord = ImGuiKey.A;
    Check("ImGuiKeyChord stores the key in Flags", chord.Flags == ImGuiKey.A);
    ImTextureID texture = (ImTextureID)(nint)123;
    CheckEqual("ImTextureID explicit cast from nint", (nint)texture, (nint)123);
    Check("ImFontAtlasRectId.Invalid is -1", ImFontAtlasRectId.Invalid.Value == -1);

    // --- Dock types -----------------------------------------------------

    unsafe
    {
        CheckEqual("sizeof(ImGuiDockRequest)", sizeof(ImGuiDockRequest), 64);
        CheckEqual("sizeof(ImGuiDockPreviewData)", sizeof(ImGuiDockPreviewData), 312);
        CheckEqual("sizeof(ImGuiDockNodeSettings)", sizeof(ImGuiDockNodeSettings), 36);
    }
    Check("ImGuiDockRequestType.Split is the fourth member", (int)ImGuiDockRequestType.Split == 3);
    Check("ImGuiDockRequest.DockSplitRatio defaults to 0.5", new ImGuiDockRequest().DockSplitRatio == 0.5f);

    // --- va_list packing ------------------------------------------------

    var size = VaList.GetSize([42]);
    Console.WriteLine($"VaList size for one int: {size}");
    Check("VaList.GetSize covers one 64-bit slot", size >= 8);

    // --- ImGui.Assert ---------------------------------------------------

    var asserted = false;
    try
    {
        ImGui.Assert(false, "expected failure");
    }
    catch (ImException ex)
    {
        asserted = ex.Message == "expected failure";
    }
    Check("ImGui.Assert throws ImException with the message", asserted);

    // --- ImGuiTextFilter ------------------------------------------------

    var filter = new ImGuiTextFilter("foo"u8);
    Check("a filter built from a default value is active", filter.IsActive());
    Check("the filter passes matching text", filter.PassFilter("foo bar"u8));
    Check("the filter rejects non-matching text", !filter.PassFilter("baz"u8));
    filter.Clear();
    Check("a cleared filter is inactive", !filter.IsActive());
    Check("a cleared filter passes everything", filter.PassFilter("anything"u8));

    // --- Frame without a backend ---------------------------------------

    var once = new ImGuiOnceUponAFrame();
    var firstOnce = (bool)once;
    var secondOnce = (bool)once;
    Check("ImGuiOnceUponAFrame runs once per frame", firstOnce && !secondOnce);

    ImGui.NewFrame();
    // Recycled once per frame: interpolated ImString values live in this arena.
    ImString.SharedStorage.Reset();
    Check("NewFrame starts a frame", ImGui.GetFrameCount() > 0);
    CheckEqual("the first NewFrame adds the default font to the atlas", io.Fonts.Fonts.Count, 1);
    Check("the first atlas font is non-null", !io.Fonts.Fonts[0].IsNull());
    Check("io.FontDefault stays null and ImGui falls back to Fonts[0]", io.FontDefault.IsNull());

    // An auto-sized window has zero size while it is submitted for the first time, so it
    // contributes no draw list. The size is computed at the end of that frame.
    var autoSizedOpen = ImGui.Begin("DocsImAutoSized"u8);
    Check("Begin returned true for the auto-sized window", autoSizedOpen);
    ImGui.Text("auto-sized frame"u8);
    ImGui.End();
    ImGui.Render();

    var autoSized = ImGui.GetDrawData();
    Check("the auto-sized first frame produced valid draw data", !autoSized.IsNull() && autoSized.Valid);
    CheckEqual("an auto-sized window contributes no draw list on its first frame", autoSized.CmdListsCount, 0);

    // Give the baseline window an explicit size.
    ImGui.NewFrame();
    ImString.SharedStorage.Reset();
    ImGui.SetNextWindowSize(new float2(300f, 120f), ImGuiCond.Always);
    var windowOpen = ImGui.Begin("DocsImGui"u8);
    Check("Begin returned true for a non-collapsed window", windowOpen);
    ImGui.Text("headless frame"u8);
    ImGui.Internal.TextFormatted("value=%d"u8, 42);

    // AddCallback copies the user data into ImGui's own command buffer, so mutating the
    // source after the call must not affect the submitted command.
    var callbackPayload = new ImDrawCallbackPayload { Marker = 0x5EED, Weight = 1.5f };
    // Keep the delegate alive until Render: only the reverse P/Invoke pointer is stored natively.
    ImDrawCallback drawCallback;
    unsafe
    {
        drawCallback = (ImDrawCallback)NoOpDrawCallback;
    }
    var drawList = ImGui.GetWindowDrawList();
    drawList.AddCallback(drawCallback, in callbackPayload);
    nint callbackSource;
    unsafe
    {
        callbackSource = (nint)(&callbackPayload);
    }
    callbackPayload.Marker = 0xBAD;

    var hsv = new float4(0f, 1f, 1f, 1f);
    var rgb = ImGuiEx.ColorConvertHSVtoRGB(hsv);
    Check("ImGuiEx.ColorConvertHSVtoRGB maps hue 0 to red", rgb.X == 1f && rgb.Y == 0f && rgb.Z == 0f);
    CheckEqual("ImGuiEx.ColorConvertHSVtoRGB keeps alpha", rgb.W, 1f);

    var flags = SampleFlags.Alpha;
    var flagsChanged = ImGuiEx.CheckboxFlags("flags"u8, ref flags, SampleFlags.Beta);
    Check("ImGuiEx.CheckboxFlags reports no change without input", !flagsChanged && flags == SampleFlags.Alpha);

#pragma warning disable CS0618 // exercising the obsolete shim is the point of this check
    ImGuiCompatibilityEx.TextUnformatted("compatibility text"u8);
#pragma warning restore CS0618

    ImGui.End();
    ImGui.Render();

    var baseline = ImGui.GetDrawData();
    Check("GetDrawData returned a pointer after Render", !baseline.IsNull());
    Check("the draw data is valid", baseline.Valid);
    Check("the draw data keeps the display size", baseline.DisplaySize.X == 320f && baseline.DisplaySize.Y == 240f);
    Check("the draw data has at least one draw list", baseline.CmdListsCount >= 1);
    Check("the draw data contains vertices", baseline.TotalVtxCount > 0);
    var baselineVertices = baseline.TotalVtxCount;
    Console.WriteLine(
        $"baseline draw data: lists={baseline.CmdListsCount} verts={baseline.TotalVtxCount} idx={baseline.TotalIdxCount}"
    );

    var callbackCopied = false;
    var callbackSeparateBuffer = false;
    for (var listIndex = 0; listIndex < baseline.CmdLists.Count; listIndex++)
    {
        var submittedList = baseline.CmdLists[listIndex];
        var cmdBuffer = submittedList.CmdBuffer;
        for (var commandIndex = 0; commandIndex < cmdBuffer.Count; commandIndex++)
        {
            var command = cmdBuffer[commandIndex];
            if (command.UserCallback == 0)
                continue;

            unsafe
            {
                callbackSeparateBuffer = command.UserCallbackData != callbackSource;
                if (command.UserCallbackDataSize == sizeof(ImDrawCallbackPayload) && command.UserCallbackData != 0)
                {
                    var copied = (ImDrawCallbackPayload*)command.UserCallbackData;
                    callbackCopied = copied->Marker == 0x5EED && copied->Weight == 1.5f;
                }
            }
        }
    }
    Check("AddCallback stored the user data outside the source buffer", callbackSeparateBuffer);
    Check(
        "AddCallback copied the original user data bytes into the draw command (source was mutated)",
        callbackCopied
    );
    GC.KeepAlive(drawCallback); // The native command only stores the marshalled pointer.

    // --- Dock node settings offsets --------------------------------------

    // Native parsing of a known [Docking][Data] block fills ImGuiDockNodeSettings with
    // values that were written as text, so reading them back through the managed struct
    // checks every field offset against the native layout. The other dock structs have no
    // public entry point that hands back a native-populated instance.
    ImGui.LoadIniSettingsFromMemory(
        "[Docking][Data]\nDockNode    ID=0x00000001 Pos=10,20 Size=300,200 Split=Y NoResize=1\nDockNode    ID=0x00000002 Parent=0x00000001 Window=0x0000000A SizeRef=100,50 Selected=0x00000003\n"u8
    );
    var dockSettings = ImGui.GetCurrentContext().DockContext.NodesSettings;
    CheckEqual("the docking ini produced two settings nodes", dockSettings.Count, 2);
    if (dockSettings.Count == 2)
    {
        var dockRoot = dockSettings[0];
        CheckEqual("ImGuiDockNodeSettings.ID reads the native field", dockRoot.ID.Value, 1u);
        CheckEqual("ImGuiDockNodeSettings.ParentNodeId of a root", dockRoot.ParentNodeId.Value, 0u);
        CheckEqual("ImGuiDockNodeSettings.ParentWindowId of a root", dockRoot.ParentWindowId.Value, 0u);
        Check("ImGuiDockNodeSettings.Pos reads the native field", dockRoot.Pos.X == 10 && dockRoot.Pos.Y == 20);
        Check("ImGuiDockNodeSettings.Size reads the native field", dockRoot.Size.X == 300 && dockRoot.Size.Y == 200);
        CheckEqual("ImGuiDockNodeSettings.SplitAxis reads the native field", dockRoot.SplitAxis, (sbyte)1);
        CheckEqual("ImGuiDockNodeSettings.Depth of a root", dockRoot.Depth, (byte)0);
        Check(
            "ImGuiDockNodeSettings.Flags reads the native field",
            (dockRoot.Flags & ImGuiDockNodeFlags.NoResize) == ImGuiDockNodeFlags.NoResize
        );

        var dockChild = dockSettings[1];
        CheckEqual("ImGuiDockNodeSettings.ParentNodeId reads the native field", dockChild.ParentNodeId.Value, 1u);
        CheckEqual("ImGuiDockNodeSettings.ParentWindowId reads the native field", dockChild.ParentWindowId.Value, 10u);
        CheckEqual("ImGuiDockNodeSettings.SelectedTabId reads the native field", dockChild.SelectedTabId.Value, 3u);
        Check(
            "ImGuiDockNodeSettings.SizeRef reads the native field",
            dockChild.SizeRef.X == 100 && dockChild.SizeRef.Y == 50
        );
        CheckEqual("ImGuiDockNodeSettings.Depth is the parent depth plus one", dockChild.Depth, (byte)1);
    }

    // --- ImPlot ---------------------------------------------------------

    ImPlotContextPtr plotContext = default;
    try
    {
        plotContext = ImPlot.CreateContext();
        Check("ImPlot.CreateContext returned a non-null context", !plotContext.IsNull());
        ImPlot.SetImGuiContext(context);

        ImGui.NewFrame();
        ImString.SharedStorage.Reset();
        ImGui.SetNextWindowSize(new float2(300f, 200f), ImGuiCond.Always);
        var plotWindowOpen = ImGui.Begin("DocsImPlotWindow"u8);
        Check("Begin returned true for the plot window", plotWindowOpen);
        var plotOpen = ImPlot.BeginPlot("DocsImPlot"u8, new float2(200f, 150f));
        Check("ImPlot.BeginPlot returned true", plotOpen);
        ImPlot.SetupAxes("x"u8, "y"u8);
        ImPlot.SetupAxesLimits(0, 2, 0, 4);
        ReadOnlySpan<float2> points = [new float2(0f, 0f), new float2(1f, 1f), new float2(2f, 4f)];
        ImPlot.PlotLine("line"u8, points);
        ImPlot.PlotShaded("shaded"u8, points);
        ImPlot.EndPlot();
        ImGui.End();
        ImGui.Render();

        var withPlot = ImGui.GetDrawData();
        Check("the plot frame is valid", !withPlot.IsNull() && withPlot.Valid);
        Check("the plot frame has at least one draw list", withPlot.CmdListsCount >= 1);
        Console.WriteLine(
            $"plot draw data: lists={withPlot.CmdListsCount} verts={withPlot.TotalVtxCount} idx={withPlot.TotalIdxCount}"
        );
        Check("PlotLine adds vertices beyond the baseline frame", withPlot.TotalVtxCount > baselineVertices);
        CheckEqual("ImPlot Constants.IMPLOT_AUTO is -1", Brutal.ImPlotApi.Constants.IMPLOT_AUTO, -1);
        Check(
            "ImPlot Constants.IMPLOT_AUTO_COL alpha is negative",
            Brutal.ImPlotApi.Constants.IMPLOT_AUTO_COL.W < 0f
        );
    }
    catch (DllNotFoundException ex)
    {
        Console.WriteLine($"SKIPPED: the implot native library is not loadable: {ex.Message}");
    }
    finally
    {
        if (!plotContext.IsNull())
        {
            ImPlot.DestroyContext(plotContext);
            Check("ImPlot.DestroyContext cleared the current context", ImPlot.GetCurrentContext().IsNull());
        }
    }

    // --- ConsoleWindow and TerminalInterface ----------------------------

    using var console = new ConsoleWindow();
    console.Print("console line one"u8);
    console.Print("console line two"u8, Brutal.ImGuiApi.Abstractions.ConsoleColor.Integer.Red);
    console.SwapBuffers();
    Check("ConsoleWindow.SwapBuffers moved text into storage", console.Storage.CurrentPosition > 0);
    console.ClearConsole();
    console.SwapBuffers();
    Check("ConsoleWindow.ClearConsole resets storage", console.Storage.CurrentPosition == 0);
    Check("ConsoleWindow.StatsLogger printer is enabled", console.CreateLogger("DocsImGui") is not null);

    var terminal = console.Terminal;
    var outputs = new List<string>();
    terminal.OnOutput += (message, type) =>
    {
        outputs.Add($"{type}:{message}");
        Console.WriteLine($"  terminal output: {type}:{message}");
    };
    var commands = new SampleCommands();
    terminal.RegisterObject(commands);
    Check("TerminalInterface.Execute runs a command", terminal.Execute("echo hello world"));
    Check("the unparsed command receives the raw argument", commands.LastMessage == "hello world");
    Check(
        "the command line splitter keeps a quoted argument as one token",
        terminal.Execute("say \"a b\" c") && commands.Who == "a b" && commands.What == "c"
    );
    Check("converted arguments reach the callback", terminal.Execute("add 1 2") && commands.Sum == 3);
    Check("semicolons separate commands in one call", terminal.Execute("add 3 4; add 5 6") && commands.Sum == 11);
    outputs.Clear();
    Check("a failing command returns false", !terminal.Execute("add 1 nope"));
    Check("a failing command reports an error through OnOutput", outputs.Exists(o => o.StartsWith("Error:")));
    Check("an unknown command is logged and returns true", terminal.Execute("nosuchcommand"));
    var lastBeforeUnregister = commands.LastMessage;
    terminal.UnregisterObject(commands);
    Check(
        "UnregisterObject removes the command",
        terminal.Execute("echo gone") && commands.LastMessage == lastBeforeUnregister
    );

    // --- Destroy --------------------------------------------------------

    ImGui.DestroyContext(context);
    Check("DestroyContext clears the current context", ImGui.GetCurrentContext().IsNull());
}
catch (Exception ex)
{
    Console.WriteLine($"FAIL: unexpected {ex.GetType().Name}: {ex.Message}");
    Environment.ExitCode = 1;
    try
    {
        ImGui.DestroyContext(context);
    }
    catch
    {
        // ignore secondary failure while shutting down after a failure
    }
}

Console.WriteLine(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "CHECKS FAILED");

[Flags]
internal enum SampleFlags
{
    None = 0,
    Alpha = 1,
    Beta = 2,
}

internal struct ImDrawCallbackPayload
{
    public int Marker;
    public float Weight;
}

internal sealed class SampleCommands
{
    public string? LastMessage;
    public string? Who;
    public string? What;
    public int Sum;

    [TerminalAction("echo", "Prints the given text", ArgParseMode.Unparsed)]
    private void Echo(string message)
    {
        LastMessage = message;
    }

    [TerminalAction("say", "Prints two words")]
    private void Say(string who, string what)
    {
        Who = who;
        What = what;
    }

    [TerminalAction("add", "Adds two integers")]
    private void Add(int a, int b)
    {
        Sum = a + b;
    }
}

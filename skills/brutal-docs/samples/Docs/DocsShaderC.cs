/*
 * DocsShaderC
 *
 * Compiles a fragment shader to SPIR-V, asserts the SPIR-V magic number and a
 * non-empty result, compiles a shader through a disk-backed #include resolver,
 * triggers one compilation failure that surfaces as a typed exception, pins the
 * 200-level include-depth limit, disposes an options handle before reading the
 * result it configured, and re-reads SPIR-V bytes while the result stays alive.
 * It first proves the missing-native deployment failure: the managed assemblies
 * copied without shaderc_shared.dll throw TypeInitializationException wrapping
 * DllNotFoundException when the type initializer runs in a child process.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.ShaderC@2026.10.3
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Interop@2026.10.2
#:package Ahwoo.Brutal.Memory@2026.10.2
#:package Ahwoo.Brutal.Strings@2026.10.2

using System.Buffers.Binary;
using System.Diagnostics;
using Brutal.Interop;
using Brutal.ShaderCApi;
using Brutal.Strings;

const uint SpirvMagic = 0x07230203;

// The native library is loaded in ShaderC's type initializer, so a deployment that
// lacks shaderc_shared.dll fails on first access rather than at compile or start-up.
// The loader also searches the host's native probe paths, so a fresh ALC inside this
// process would still find the sample's own native DLL. Run the isolated copy in a
// child process whose application directory holds only the two managed assemblies.
var missingNativeDir = Path.Combine(Path.GetTempPath(), "DocsShaderC-missing-native");
if (Directory.Exists(missingNativeDir))
    Directory.Delete(missingNativeDir, true);
Directory.CreateDirectory(missingNativeDir);

string[] managedAssemblies =
[
    typeof(ShaderC).Assembly.Location,
    typeof(InteropHandleAttribute).Assembly.Location,
];
foreach (var source in managedAssemblies)
    File.Copy(source, Path.Combine(missingNativeDir, Path.GetFileName(source)));

var plantedNative = Directory
    .GetFiles(missingNativeDir)
    .Select(Path.GetFileName)
    .FirstOrDefault(name => name!.Contains("shaderc_shared", StringComparison.OrdinalIgnoreCase));
if (plantedNative is not null)
    throw new InvalidOperationException($"The isolation directory contains {plantedNative}.");

const string MissingNativeProbe = """
    using System.Runtime.CompilerServices;
    using System.Runtime.Loader;

    var directory = Path.GetFullPath(args[0]);
    var native = Directory
        .GetFiles(directory)
        .FirstOrDefault(path => Path.GetFileName(path).Contains("shaderc_shared", StringComparison.OrdinalIgnoreCase));
    if (native is not null)
    {
        Console.WriteLine($"PROBE FAIL: isolation directory contains {Path.GetFileName(native)}");
        return 1;
    }

    var context = new AssemblyLoadContext("missing-native", isCollectible: true);
    context.Resolving += (loadContext, name) =>
    {
        var candidate = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(candidate) ? loadContext.LoadFromAssemblyPath(candidate) : null;
    };

    var assembly = context.LoadFromAssemblyPath(Path.Combine(directory, "Brutal.ShaderC.dll"));
    var type = assembly.GetType("Brutal.ShaderCApi.ShaderC", throwOnError: true)!;
    try
    {
        // The type initializer is what the first member access runs.
        RuntimeHelpers.RunClassConstructor(type.TypeHandle);
    }
    catch (TypeInitializationException exception) when (exception.InnerException is DllNotFoundException)
    {
        Console.WriteLine($"PROBE PASS: {exception.GetType().Name} wrapping {exception.InnerException.GetType().Name}: {exception.InnerException.Message}");
        context.Unload();
        return 0;
    }
    catch (Exception exception)
    {
        Console.WriteLine($"PROBE FAIL: unexpected {exception.GetType().Name}: {exception.Message}");
        return 1;
    }

    Console.WriteLine("PROBE FAIL: the type initializer ran without the native library.");
    return 1;
    """;

var probeDirectory = Path.Combine(Path.GetTempPath(), "DocsShaderC-missing-native-probe");
if (Directory.Exists(probeDirectory))
    Directory.Delete(probeDirectory, true);
Directory.CreateDirectory(probeDirectory);
var probeFile = Path.Combine(probeDirectory, "MissingNativeProbe.cs");
File.WriteAllText(probeFile, MissingNativeProbe);

using var probeProcess = new Process
{
    StartInfo = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = probeDirectory,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true,
    },
};
probeProcess.StartInfo.ArgumentList.Add("run");
probeProcess.StartInfo.ArgumentList.Add(probeFile);
probeProcess.StartInfo.ArgumentList.Add("--");
probeProcess.StartInfo.ArgumentList.Add(missingNativeDir);

if (!probeProcess.Start())
    throw new InvalidOperationException("Could not start the missing-native probe process.");

var probeOutputTask = probeProcess.StandardOutput.ReadToEndAsync();
var probeErrorTask = probeProcess.StandardError.ReadToEndAsync();
if (!probeProcess.WaitForExit(180_000))
{
    probeProcess.Kill(entireProcessTree: true);
    throw new InvalidOperationException("The missing-native probe process timed out.");
}

var probeOutput = probeOutputTask.GetAwaiter().GetResult();
var probeError = probeErrorTask.GetAwaiter().GetResult();
var probePassLine = probeOutput
    .Split('\n')
    .Select(line => line.Trim())
    .FirstOrDefault(line => line.StartsWith("PROBE PASS:", StringComparison.Ordinal));

Console.WriteLine($"Missing native: {probePassLine ?? "no PASS line"}");
if (probeProcess.ExitCode != 0 || probePassLine is null)
    throw new InvalidOperationException(
        $"The missing-native probe failed (exit {probeProcess.ExitCode}).\nstdout:\n{probeOutput}\nstderr:\n{probeError}"
    );

// The returned word uses the SPIR-V header layout: bits 23-16 major, bits 15-8 minor, bits 7-0 zero.
ShaderC.GetSpvVersion(out var spvVersion, out var spvRevision);
var spvMajor = (int)((spvVersion >> 16) & 0xFF);
var spvMinor = (int)((spvVersion >> 8) & 0xFF);
Console.WriteLine($"GetSpvVersion: major={spvMajor} minor={spvMinor} packed=0x{spvVersion:x8} revision={spvRevision}");
if (spvMajor != 1 || (spvVersion & 0xFF) != 0)
    throw new InvalidOperationException($"Unexpected SPIR-V version word: 0x{spvVersion:x8}");

// shaderc_parse_version_profile reads a NUL-terminated C string.
var parsed = ShaderC.TryParseVersionProfile("450core\0"u8, out var glslVersion, out var profile);
Console.WriteLine($"TryParseVersionProfile(\"450core\"): {parsed} version={glslVersion} profile={profile}");
if (!parsed || glslVersion != 450 || profile != Profile.Core)
    throw new InvalidOperationException("TryParseVersionProfile did not return 450/core.");

// File-extension inference is case-insensitive and rejects unknown extensions.
foreach (var (path, expected) in new (string Path, ShaderKind? Kind)[]
{
    ("shader.vert", ShaderKind.VertexShader),
    ("shader.FRAG", ShaderKind.FragmentShader),
    ("shader.rchit", ShaderKind.ClosestHitShader),
    ("shader.mesh", ShaderKind.MeshShader),
    ("shader.txt", null),
    ("shader", null),
})
{
    var found = ShaderC.TryInferShaderKind(path, out var kind);
    Console.WriteLine($"TryInferShaderKind(\"{path}\"): {found} kind={kind}");
    if (found != expected.HasValue)
        throw new InvalidOperationException($"Unexpected inference result for '{path}'.");
    if (found && kind != expected!.Value)
        throw new InvalidOperationException($"Wrong kind for '{path}': {kind}.");
}

var inferenceThrew = false;
try
{
    ShaderC.InferShaderKind("shader.txt");
}
catch (ArgumentException)
{
    inferenceThrew = true;
}
Console.WriteLine($"InferShaderKind(\"shader.txt\") threw ArgumentException: {inferenceThrew}");
if (!inferenceThrew)
    throw new InvalidOperationException("InferShaderKind accepted an unknown extension.");

var fragmentSource = """
    #version 450
    layout(location = 0) out vec4 color;

    void main()
    {
        color = vec4(0.25, 0.5, 0.75, 1.0);
    }
    """u8;

using var compiler = ShaderC.CreateCompiler();
if (compiler.IsNull())
    throw new InvalidOperationException("CreateCompiler returned a null handle.");

// RefString8 wraps NUL-terminated UTF-8; the span carries the byte length separately.
using (var result = compiler.Compile(
    fragmentSource,
    ShaderKind.FragmentShader,
    new RefString8("shader.frag\0"u8),
    new RefString8("main\0"u8),
    default
))
{
    if (result.GetCompilationStatus() != CompilationStatus.Success)
        throw new InvalidOperationException($"Unexpected status: {result.GetCompilationStatus()}");

    var warnings = (int)result.GetNumWarnings();
    var errors = (int)result.GetNumErrors();
    int length;
    byte[] spirv;
    unsafe
    {
        length = (int)result.GetLength();
        spirv = CopyBytes(result.GetBytes(), length);
    }

    var magic = BinaryPrimitives.ReadUInt32LittleEndian(spirv);

    Console.WriteLine($"Compile: status={result.GetCompilationStatus()} bytes={length} warnings={warnings} errors={errors}");
    Console.WriteLine($"  SPIR-V magic: 0x{magic:x8} (expected 0x{SpirvMagic:x8})");
    Console.WriteLine($"  word count: {spirv.Length / 4}, version word: 0x{BinaryPrimitives.ReadUInt32LittleEndian(spirv.AsSpan(4)):x8}");

    if (length == 0 || spirv.Length % 4 != 0)
        throw new InvalidOperationException("Compilation produced an empty or unaligned SPIR-V module.");
    if (magic != SpirvMagic)
        throw new InvalidOperationException($"Bad SPIR-V magic: 0x{magic:x8}");

    var spvPath = Path.Combine(Path.GetTempPath(), "DocsShaderC.spv");
    File.WriteAllBytes(spvPath, spirv);
    Console.WriteLine($"  wrote {spvPath} ({new FileInfo(spvPath).Length} bytes)");
}

// Preprocess returns the preprocessed text bytes through the same result type.
var defineSource = """
    #version 450
    #define SCALE 0.5
    layout(location = 0) out vec4 color;
    void main()
    {
        color = vec4(SCALE);
    }
    """u8;

using (var preprocessed = compiler.Preprocess(
    defineSource,
    ShaderKind.FragmentShader,
    new RefString8("scaled.frag\0"u8),
    new RefString8("main\0"u8),
    default
))
{
    int textLength;
    byte[] text;
    unsafe
    {
        textLength = (int)preprocessed.GetLength();
        text = CopyBytes(preprocessed.GetBytes(), textLength);
    }

    var textString = System.Text.Encoding.UTF8.GetString(text);
    var expanded = textString.Contains("0.5");
    Console.WriteLine($"Preprocess: status={preprocessed.GetCompilationStatus()} bytes={textLength} macro expanded={expanded}");
    if (preprocessed.GetCompilationStatus() != CompilationStatus.Success || textLength == 0 || !expanded)
        throw new InvalidOperationException("Preprocessing did not return expanded text.");
}

// A failed compile throws a typed exception instead of returning a non-success status.
var brokenSource = """
    #version 450
    void main()
    {
        gl_Position = vec4(0.0, 0.0, 0.0, 1.0)
        this is not GLSL
    }
    """u8;

try
{
    using var ignored = compiler.Compile(
        brokenSource,
        ShaderKind.VertexShader,
        new RefString8("broken.vert\0"u8),
        new RefString8("main\0"u8),
        default
    );
    throw new InvalidOperationException("Expected ShaderCompilationException for the broken shader.");
}
catch (ShaderCompilationException ex)
{
    if (ex.GetType() != typeof(ShaderCompilationException))
        throw new InvalidOperationException($"Wrong exception type: {ex.GetType()}");

    var firstLine = ex.Message.Split('\n')[0].Trim();
    Console.WriteLine($"Compile failure: {ex.GetType().Name}: {firstLine}");
    if (string.IsNullOrWhiteSpace(ex.Message))
        throw new InvalidOperationException("The exception carried no compiler diagnostic.");
}

// CompileFile anchors relative #include paths against the source path when the
// default disk resolver is installed on the options handle.
var directory = Path.Combine(Path.GetTempPath(), "DocsShaderC-include");
Directory.CreateDirectory(directory);
var includePath = Path.Combine(directory, "common.glsl");
var includeSourcePath = Path.Combine(directory, "shader.frag");
File.WriteAllText(includePath, "vec3 tint() { return vec3(0.25, 0.5, 0.75); }\n");
File.WriteAllText(
    includeSourcePath,
    """
    #version 450
    layout(location = 0) out vec4 color;
    #include "common.glsl"

    void main()
    {
        color = vec4(tint(), 1.0);
    }
    """
);

using (var options = ShaderC.CreateCompilerOptions())
{
    options.SetTargetEnv(TargetEnv.Vulkan, (uint)EnvVersion.Vulkan_1_2);
    options.SetOptimizationLevel(OptimizationLevel.Performance);
    options.SetDefaultIncludeCallbacks();

    using var included = compiler.CompileFile(includeSourcePath, ShaderKind.FragmentShader, options: options);
    int includedLength;
    byte[] includedSpirv;
    unsafe
    {
        includedLength = (int)included.GetLength();
        includedSpirv = CopyBytes(included.GetBytes(), includedLength);
    }

    var includedMagic = BinaryPrimitives.ReadUInt32LittleEndian(includedSpirv);
    Console.WriteLine($"CompileFile with #include: status={included.GetCompilationStatus()} bytes={includedLength} magic=0x{includedMagic:x8}");
    if (included.GetCompilationStatus() != CompilationStatus.Success || includedMagic != SpirvMagic)
        throw new InvalidOperationException("The include-based compile did not produce SPIR-V.");
}

// Assemble turns SPIR-V text assembly into a binary module.
var assembly = """
    OpCapability Shader
    OpMemoryModel Logical GLSL450
    OpEntryPoint Fragment %main "main"
    OpExecutionMode %main OriginUpperLeft
    %void = OpTypeVoid
    %fn = OpTypeFunction %void
    %main = OpFunction %void None %fn
    %label = OpLabel
    OpReturn
    OpFunctionEnd
    """u8;

using (var assembled = compiler.Assemble(assembly, default))
{
    int assemblyLength;
    byte[] assemblySpirv;
    unsafe
    {
        assemblyLength = (int)assembled.GetLength();
        assemblySpirv = CopyBytes(assembled.GetBytes(), assemblyLength);
    }

    var assemblyMagic = BinaryPrimitives.ReadUInt32LittleEndian(assemblySpirv);
    Console.WriteLine($"Assemble: status={assembled.GetCompilationStatus()} bytes={assemblyLength} magic=0x{assemblyMagic:x8}");
    if (assembled.GetCompilationStatus() != CompilationStatus.Success || assemblyMagic != SpirvMagic)
        throw new InvalidOperationException("Assembling the SPIR-V text module failed.");
}

// Without an include resolver the same file fails, so a missing callback is visible.
try
{
    using var withoutIncludes = compiler.CompileFile(includeSourcePath, ShaderKind.FragmentShader);
    throw new InvalidOperationException("Expected #include to fail without include callbacks.");
}
catch (ShaderCompilationException ex)
{
    Console.WriteLine($"CompileFile without include callbacks: {ex.GetType().Name}: {ex.Message.Split('\n')[0].Trim()}");
}

// From the same file, the extension picks the stage without an explicit enum.
Console.WriteLine($"InferShaderKind(\"{Path.GetFileName(includeSourcePath)}\"): {ShaderC.InferShaderKind(includeSourcePath)}");

// The disk resolver rejects include depth above 200. A root shader plus 200 nested
// levels is the deepest chain that resolves; one more level is reported as a cycle.
// Each file includes the next, so level N is requested at depth N.
var depthRoot = Path.Combine(Path.GetTempPath(), "DocsShaderC-depth");
if (Directory.Exists(depthRoot))
    Directory.Delete(depthRoot, true);

using (var depthOptions = ShaderC.CreateCompilerOptions())
{
    depthOptions.SetDefaultIncludeCallbacks();

    var allowedRoot = WriteIncludeChain(depthRoot, "allowed", 200);
    using (var allowed = compiler.CompileFile(allowedRoot, ShaderKind.FragmentShader, options: depthOptions))
    {
        int allowedLength;
        byte[] allowedSpirv;
        unsafe
        {
            allowedLength = (int)allowed.GetLength();
            allowedSpirv = CopyBytes(allowed.GetBytes(), allowedLength);
        }

        Console.WriteLine($"Include depth 200: status={allowed.GetCompilationStatus()} bytes={allowedLength}");
        if (allowed.GetCompilationStatus() != CompilationStatus.Success || allowedLength == 0)
            throw new InvalidOperationException("A 200-level include chain should compile.");
        if (BinaryPrimitives.ReadUInt32LittleEndian(allowedSpirv) != SpirvMagic)
            throw new InvalidOperationException("The 200-level include chain did not produce SPIR-V.");
    }

    var rejectedRoot = WriteIncludeChain(depthRoot, "rejected", 201);
    try
    {
        using var ignored = compiler.CompileFile(rejectedRoot, ShaderKind.FragmentShader, options: depthOptions);
        throw new InvalidOperationException("A 201-level include chain should be rejected.");
    }
    catch (ShaderCompilationException ex)
    {
        var depthLine = ex.Message
            .Split('\n')
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.Contains("Include depth 201", StringComparison.Ordinal));

        Console.WriteLine($"Include depth 201: {ex.GetType().Name}: {depthLine}");
        if (depthLine is null)
            throw new InvalidOperationException($"The failure was not the depth limit: {ex.Message}");
    }
}

// Options are borrowed only for the duration of the compile call, so disposing the
// handle immediately afterwards leaves the result readable. Disposing it any earlier
// would hand native code a dangling pointer, which is why the sample never does.
CompilationResult configured;
using (var lifetimeOptions = ShaderC.CreateCompilerOptions())
{
    lifetimeOptions.SetTargetEnv(TargetEnv.Vulkan, (uint)EnvVersion.Vulkan_1_2);
    lifetimeOptions.SetOptimizationLevel(OptimizationLevel.Performance);
    configured = compiler.Compile(
        fragmentSource,
        ShaderKind.FragmentShader,
        new RefString8("shader.frag\0"u8),
        new RefString8("main\0"u8),
        lifetimeOptions
    );
}

try
{
    int configuredLength;
    byte[] configuredSpirv;
    unsafe
    {
        configuredLength = (int)configured.GetLength();
        configuredSpirv = CopyBytes(configured.GetBytes(), configuredLength);
    }

    var configuredMagic = BinaryPrimitives.ReadUInt32LittleEndian(configuredSpirv);
    Console.WriteLine($"Options disposed after compile: status={configured.GetCompilationStatus()} bytes={configuredLength} magic=0x{configuredMagic:x8}");
    if (configured.GetCompilationStatus() != CompilationStatus.Success || configuredMagic != SpirvMagic)
        throw new InvalidOperationException("The result was not readable after its options handle was disposed.");
}
finally
{
    configured.Dispose();
}

// The bytes behind GetBytes stay valid until the result is disposed. Reading them
// again after another compile (and its native allocations) must not change.
using (var stable = compiler.Compile(
    fragmentSource,
    ShaderKind.FragmentShader,
    new RefString8("stable.frag\0"u8),
    new RefString8("main\0"u8),
    default
))
{
    unsafe
    {
        var firstPointer = stable.GetBytes();
        var firstLength = (int)stable.GetLength();
        var firstCopy = new ReadOnlySpan<byte>(firstPointer, firstLength).ToArray();

        using (compiler.Compile(
            fragmentSource,
            ShaderKind.FragmentShader,
            new RefString8("second.frag\0"u8),
            new RefString8("main\0"u8),
            default
        ))
        {
        }

        var secondPointer = stable.GetBytes();
        var secondLength = (int)stable.GetLength();
        var samePointer = firstPointer == secondPointer;
        var sameBytes = secondLength == firstLength &&
                        new ReadOnlySpan<byte>(secondPointer, secondLength).SequenceEqual(firstCopy);
        var stableMagic = BinaryPrimitives.ReadUInt32LittleEndian(firstCopy);

        Console.WriteLine($"GetBytes valid until Dispose: status={stable.GetCompilationStatus()} bytes={firstLength} samePointer={samePointer} sameBytes={sameBytes} magic=0x{stableMagic:x8}");
        if (!samePointer || !sameBytes || stableMagic != SpirvMagic)
            throw new InvalidOperationException("GetBytes changed while the result was still alive.");
    }
}

static string WriteIncludeChain(string root, string name, int levels)
{
    var directory = Path.Combine(root, name);
    Directory.CreateDirectory(directory);

    var rootPath = Path.Combine(directory, "root.frag");
    File.WriteAllText(rootPath, """
        #version 450
        layout(location = 0) out vec4 color;
        #include "level1.glsl"

        void main()
        {
            color = vec4(tint(), 1.0);
        }
        """);

    for (var level = 1; level < levels; level++)
        File.WriteAllText(Path.Combine(directory, $"level{level}.glsl"), $"#include \"level{level + 1}.glsl\"\n");

    File.WriteAllText(Path.Combine(directory, $"level{levels}.glsl"), "vec3 tint() { return vec3(0.25, 0.5, 0.75); }\n");
    return rootPath;
}

static unsafe byte[] CopyBytes(byte* pointer, int length) =>
    pointer == null || length == 0 ? [] : new ReadOnlySpan<byte>(pointer, length).ToArray();

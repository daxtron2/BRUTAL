/*
 * DocsSlang
 *
 * Creates a Slang global session and a session with a SPIR-V target, compiles a
 * compute shader from source, asserts the SPIR-V magic number, exercises the
 * hand-written blob and string helpers, and triggers one compile failure through
 * the deprecated compile-request API to observe Result and SlangException.
 *
 * It also checks the proxy lifetime rules: children are released before their
 * owner, the same proxy is released twice, and the session and global session are
 * reused after their children/sessions are released. Finally it omits each
 * StructureSize field in turn and probes the GetDynamicObjectRTTIBytes buffer
 * boundary.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Slang@2026.10.3
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Interop@2026.10.2
#:package Ahwoo.Brutal.Strings@2026.10.2

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Brutal;
using Brutal.SlangApi;
using Brutal.Strings;

const uint SpirvMagic = 0x07230203;
const int RttiBufferTooSmall = unchecked((int)0x82000001);
const int OmittedSessionSizeResult = unchecked((int)0x80070057);
const int OmittedTargetSizeResult = unchecked((int)0x80004005);

Run();

static unsafe void Run()
{
    var globalSession = Slang.CreateGlobalSession();
    try
    {
        var buildTag = globalSession.GetBuildTag();
        Console.WriteLine($"GetBuildTag: {buildTag ?? "<null>"}");
        if (string.IsNullOrEmpty(buildTag))
            throw new InvalidOperationException("GetBuildTag returned null or empty.");

        var target = new TargetDesc
        {
            StructureSize = (ByteSize)sizeof(TargetDesc),
            Format = CompileTarget.Spirv,
        };
        var sessionDesc = new SessionDesc
        {
            StructureSize = (ByteSize)sizeof(SessionDesc),
            Targets = &target,
            TargetCount = 1,
        };

        var session = globalSession.CreateSession(ref sessionDesc);
        if (session is null)
            throw new InvalidOperationException("CreateSession returned null.");
        try
        {
            Console.WriteLine("CreateSession: True");

            const string shaderSource = """
                [shader("compute")]
                [numthreads(4, 1, 1)]
                void main(uint3 tid : SV_DispatchThreadID)
                {
                    // Nothing to store; the entry point only has to compile.
                }
                """;

            var module = session.LoadModuleFromSourceString(
                "docsSlang",
                "docsSlang.slang",
                shaderSource,
                out var loadDiagnostics
            );
            try
            {
                var loadText = ReadDiagnostics(loadDiagnostics);
                Console.WriteLine($"LoadModuleFromSourceString: loaded={module is not null} diagnostics={(loadText.Length == 0 ? "<none>" : loadText)}");
                if (module is null)
                    throw new InvalidOperationException($"Slang did not load the module: {loadText}");

                IEntryPoint? entryPoint;
                fixed (byte* name = "main\0"u8)
                    entryPoint = module.FindEntryPointByName(name);
                if (entryPoint is null)
                    throw new InvalidOperationException("FindEntryPointByName returned null.");
                try
                {
                    Console.WriteLine("FindEntryPointByName(\"main\"): True");

                    var composite = session.CreateCompositeComponentType(
                        new IComponentType[] { module, entryPoint },
                        out var compositeDiagnostics
                    );
                    if (composite is null)
                        throw new InvalidOperationException("CreateCompositeComponentType returned null.");
                    try
                    {
                        Console.WriteLine("CreateCompositeComponentType: True");

                        var program = composite.Link(out var linkDiagnostics);
                        if (program is null)
                            throw new InvalidOperationException("Link returned null.");
                        try
                        {
                            var linkText = ReadDiagnostics(linkDiagnostics);
                            Console.WriteLine($"Link: True diagnostics={(linkText.Length == 0 ? "<none>" : linkText)}");

                            var code = program.GetEntryPointCode(0, 0, out var codeDiagnostics);
                            try
                            {
                                var codeText = ReadDiagnostics(codeDiagnostics);
                                var bytes = code.AsSpan();
                                var magic = bytes.Length >= 4
                                    ? BinaryPrimitives.ReadUInt32LittleEndian(bytes[..4])
                                    : 0u;
                                Console.WriteLine($"GetEntryPointCode: bytes={bytes.Length} magic=0x{magic:x8} diagnostics={(codeText.Length == 0 ? "<none>" : codeText)}");
                                if (bytes.Length < 4 || magic != SpirvMagic)
                                    throw new InvalidOperationException($"Expected SPIR-V magic 0x{SpirvMagic:x8}, got 0x{magic:x8}.");
                            }
                            finally
                            {
                                Slang.Release(code);
                                Slang.Release(codeDiagnostics);
                            }

                            var layout = program.GetLayout(0, out var layoutDiagnostics);
                            try
                            {
                                // The entry-point reflection handle borrows from this layout, so it is
                                // read only while `program`, the owner of the layout, is still alive.
                                var entryPointCount = Slang.PInvoke.spReflection_getEntryPointCount(layout);
                                var reflectedEntryPoint = Slang.PInvoke.spReflection_getEntryPointByIndex(layout, 0);
                                var (x, y, z) = reflectedEntryPoint.GetComputeThreadGroupSize();
                                Console.WriteLine($"GetLayout/GetComputeThreadGroupSize: entryPoints={entryPointCount} numthreads=({x}, {y}, {z})");
                                if (entryPointCount != 1 || (x, y, z) != (4UL, 1UL, 1UL))
                                    throw new InvalidOperationException($"Unexpected thread-group size: ({x}, {y}, {z}).");
                            }
                            finally
                            {
                                Slang.Release(layoutDiagnostics);
                            }
                        }
                        finally
                        {
                            Slang.Release(program);
                            Slang.Release(linkDiagnostics);
                        }
                    }
                    finally
                    {
                        Slang.Release(composite);
                        Slang.Release(compositeDiagnostics);
                    }
                }
                finally
                {
                    Slang.Release(entryPoint);
                }
            }
            finally
            {
                Slang.Release(module);
                Slang.Release(loadDiagnostics);
            }

            var blob = Slang.CreateBlob("slang-blob"u8);
            try
            {
                var blobText = System.Text.Encoding.UTF8.GetString(blob.AsSpan());
                Console.WriteLine($"CreateBlob/AsSpan: \"{blobText}\"");
                if (blobText != "slang-blob")
                    throw new InvalidOperationException("CreateBlob round trip failed.");
            }
            finally
            {
                Slang.Release(blob);
            }

            VerifyRepeatedRelease();

            var success = new Result(0);
            var failure = new Result(-1);
            Console.WriteLine($"Result: success={success.IsSuccess}/{success.IsFailure} failure={failure.IsSuccess}/{failure.IsFailure} text={failure}");
            if (!success.IsSuccess || success.IsFailure || failure.IsSuccess || !failure.IsFailure)
                throw new InvalidOperationException("Result did not classify its values.");
            if (failure.ToString() != "0xFFFFFFFF")
                throw new InvalidOperationException($"Unexpected Result text: {failure}.");

            Slang.Release(null);
            var releaseRejected = false;
            try
            {
                Slang.Release(new object());
            }
            catch (ArgumentException)
            {
                releaseRejected = true;
            }

            Console.WriteLine($"Slang.Release(null) is a no-op; Release(non-proxy) threw ArgumentException: {releaseRejected}");
            if (!releaseRejected)
                throw new InvalidOperationException("Slang.Release accepted a non-proxy object.");

            VerifyRttiBuffer(session);

            Console.WriteLine("Release order: session still accepts CreateCompileRequest after its children were released.");
            TriggerCompileFailure(session);
        }
        finally
        {
            Slang.Release(session);
        }

        var secondSession = globalSession.CreateSession(ref sessionDesc);
        if (secondSession is null)
            throw new InvalidOperationException("The global session did not survive the first session's release.");
        try
        {
            Console.WriteLine("Release order: global session still usable after the first session was released.");
        }
        finally
        {
            Slang.Release(secondSession);
        }

        VerifyOmittedStructureSize(globalSession);
    }
    finally
    {
        Slang.Release(globalSession);
    }
}

static unsafe void TriggerCompileFailure(ISession session)
{
    using var request = session.CreateCompileRequest();
    request.SetCodeGenTarget(CompileTarget.Spirv);

    var path = new RefString8("broken.slang\0"u8);
    var translationUnit = request.AddTranslationUnit(SourceLanguage.Slang, path);
    var brokenSource = """
        [shader("compute")]
        [numthreads(1, 1, 1)]
        void main() { int value = ; }
        """u8;
    request.AddTranslationUnitSourceString(translationUnit, path, new RefString8(AppendTerminator(brokenSource)));
    request.AddEntryPoint(translationUnit, new RefString8("main\0"u8), Stage.Compute);

    var result = request.Compile();
    var diagnostics = request.GetDiagnosticOutput().Trim();
    Console.WriteLine($"Compile failure: result={result} IsFailure={result.IsFailure} diagnostics={FirstLine(diagnostics)}");
    if (!result.IsFailure)
        throw new InvalidOperationException("Expected the broken shader to fail compilation.");

    try
    {
        result.ThrowIfFailure();
        throw new InvalidOperationException("ThrowIfFailure did not throw.");
    }
    catch (SlangException ex)
    {
        Console.WriteLine($"ThrowIfFailure: {ex.GetType().Name} result={ex.Result} message=\"{ex.Message}\"");
        if (ex.Result != result)
            throw new InvalidOperationException("SlangException.Result did not match the failing Result.");
    }
}

static void VerifyRepeatedRelease()
{
    var blob = Slang.CreateBlob("double-release"u8);
    var reference = Slang.GetComInstance<ISlangBlob>(blob);
    Slang.Release(blob);
    Slang.Release(blob);
    var remaining = Marshal.Release(reference);

    Console.WriteLine($"Repeated Slang.Release: remainingReferences={remaining}");
    if (remaining != 0)
        throw new InvalidOperationException($"Repeated Slang.Release released the native object twice: {remaining} references remained.");
}

static unsafe void VerifyRttiBuffer(ISession session)
{
    const string shaderSource = """
        interface IDocsRtti { int eval(); }
        struct DocsRttiImpl : IDocsRtti { int eval() { return 1; } }

        [shader("compute")]
        [numthreads(1, 1, 1)]
        void main() { }
        """;

    var module = session.LoadModuleFromSourceString(
        "docsSlangRtti",
        "docsSlangRtti.slang",
        shaderSource,
        out var loadDiagnostics
    );
    try
    {
        var loadText = ReadDiagnostics(loadDiagnostics);
        Console.WriteLine($"LoadModuleFromSourceString(rtti): loaded={module is not null} diagnostics={(loadText.Length == 0 ? "<none>" : loadText)}");
        if (module is null)
            throw new InvalidOperationException($"Slang did not load the RTTI module: {loadText}");

        var layout = module.GetLayout(0, out var layoutDiagnostics);
        try
        {
            if (layout.IsNull())
                throw new InvalidOperationException($"GetLayout returned a null layout for the RTTI module: {ReadDiagnostics(layoutDiagnostics)}");

            var type = Slang.PInvoke.spReflection_FindTypeByName(layout, new RefString8("DocsRttiImpl\0"u8));
            var interfaceType = Slang.PInvoke.spReflection_FindTypeByName(layout, new RefString8("IDocsRtti\0"u8));
            Console.WriteLine($"spReflection_FindTypeByName: typeNull={type.IsNull()} interfaceNull={interfaceType.IsNull()}");
            if (type.IsNull() || interfaceType.IsNull())
                throw new InvalidOperationException("The RTTI probe types were not found in the module layout.");

            var fullBuffer = new byte[32];
            Array.Fill(fullBuffer, (byte)0xAA);
            session.GetDynamicObjectRTTIBytes(type, interfaceType, fullBuffer.AsSpan(0, 16));
            var typeId = BinaryPrimitives.ReadUInt32LittleEndian(fullBuffer.AsSpan(0, 4));
            var conformanceId = BinaryPrimitives.ReadUInt32LittleEndian(fullBuffer.AsSpan(8, 4));
            var tailUntouched = AllEqual(fullBuffer.AsSpan(16), 0xAA);
            Console.WriteLine($"GetDynamicObjectRTTIBytes(16): typeId={typeId} conformanceId={conformanceId} tailUntouched={tailUntouched}");
            if (typeId == 0 || !tailUntouched)
                throw new InvalidOperationException("GetDynamicObjectRTTIBytes with a 16-byte buffer did not write the expected RTTI header.");

            var shortBuffer = new byte[32];
            Array.Fill(shortBuffer, (byte)0xAA);
            var shortRejected = false;
            try
            {
                session.GetDynamicObjectRTTIBytes(type, interfaceType, shortBuffer.AsSpan(0, 15));
            }
            catch (SlangException ex) when (ex.Result.Value == RttiBufferTooSmall)
            {
                shortRejected = true;
            }

            var shortUntouched = AllEqual(shortBuffer, 0xAA);
            Console.WriteLine($"GetDynamicObjectRTTIBytes(15): threwBufferTooSmall={shortRejected} bufferUntouched={shortUntouched}");
            if (!shortRejected || !shortUntouched)
                throw new InvalidOperationException("A 15-byte RTTI buffer was not rejected with SLANG_E_BUFFER_TOO_SMALL without writes.");
        }
        finally
        {
            Slang.Release(layoutDiagnostics);
        }
    }
    finally
    {
        Slang.Release(module);
        Slang.Release(loadDiagnostics);
    }
}

static unsafe void VerifyOmittedStructureSize(IGlobalSession globalSession)
{
    var sizedTarget = new TargetDesc
    {
        StructureSize = (ByteSize)sizeof(TargetDesc),
        Format = CompileTarget.Spirv,
    };
    var unsizedTarget = new TargetDesc
    {
        Format = CompileTarget.Spirv,
    };

    var sessionWithoutSize = new SessionDesc
    {
        Targets = &sizedTarget,
        TargetCount = 1,
    };
    var session = globalSession.CreateSession(ref sessionWithoutSize);
    if (session is null)
        throw new InvalidOperationException("CreateSession returned null with SessionDesc.StructureSize omitted.");
    try
    {
        var result = CompileEntryPointCode(session);
        Console.WriteLine($"SessionDesc.StructureSize omitted: session={session is not null} GetEntryPointCode={result}");
        if (result.Value != OmittedSessionSizeResult)
            throw new InvalidOperationException($"Expected 0x80070057 with SessionDesc.StructureSize omitted, got {result}.");
    }
    finally
    {
        Slang.Release(session);
    }

    var sessionWithSize = new SessionDesc
    {
        StructureSize = (ByteSize)sizeof(SessionDesc),
        Targets = &unsizedTarget,
        TargetCount = 1,
    };
    var targetlessSession = globalSession.CreateSession(ref sessionWithSize);
    if (targetlessSession is null)
        throw new InvalidOperationException("CreateSession returned null with TargetDesc.StructureSize omitted.");
    try
    {
        var result = CompileEntryPointCode(targetlessSession);
        Console.WriteLine($"TargetDesc.StructureSize omitted: session={targetlessSession is not null} GetEntryPointCode={result}");
        if (result.Value != OmittedTargetSizeResult)
            throw new InvalidOperationException($"Expected 0x80004005 with TargetDesc.StructureSize omitted, got {result}.");
    }
    finally
    {
        Slang.Release(targetlessSession);
    }
}

static unsafe Result CompileEntryPointCode(ISession session)
{
    const string shaderSource = """
        [shader("compute")]
        [numthreads(1, 1, 1)]
        void main() { }
        """;

    var module = session.LoadModuleFromSourceString(
        "docsSlangSizeProbe",
        "docsSlangSizeProbe.slang",
        shaderSource,
        out var loadDiagnostics
    );
    try
    {
        var loadText = ReadDiagnostics(loadDiagnostics);
        Console.WriteLine($"LoadModuleFromSourceString(size probe): loaded={module is not null} diagnostics={(loadText.Length == 0 ? "<none>" : loadText)}");
        if (module is null)
            throw new InvalidOperationException($"Slang did not load the size-probe module: {loadText}");

        IEntryPoint? entryPoint;
        fixed (byte* name = "main\0"u8)
            entryPoint = module.FindEntryPointByName(name);
        if (entryPoint is null)
            throw new InvalidOperationException("FindEntryPointByName returned null for the size probe.");
        try
        {
            var composite = session.CreateCompositeComponentType(
                new IComponentType[] { module, entryPoint },
                out var compositeDiagnostics
            );
            try
            {
                if (composite is null)
                    throw new InvalidOperationException("CreateCompositeComponentType returned null for the size probe.");
                var program = composite.Link(out var linkDiagnostics);
                try
                {
                    if (program is null)
                        throw new InvalidOperationException("Link returned null for the size probe.");
                    var result = program.TryGetEntryPointCode(0, 0, out var code, out var codeDiagnostics);
                    try
                    {
                        Console.WriteLine($"GetEntryPointCode(size probe): result={result} IsFailure={result.IsFailure} codeBytes={(code is null ? 0 : code.AsSpan().Length)}");
                    }
                    finally
                    {
                        Slang.Release(code);
                        Slang.Release(codeDiagnostics);
                    }
                    return result;
                }
                finally
                {
                    Slang.Release(program);
                    Slang.Release(linkDiagnostics);
                }
            }
            finally
            {
                Slang.Release(composite);
                Slang.Release(compositeDiagnostics);
            }
        }
        finally
        {
            Slang.Release(entryPoint);
        }
    }
    finally
    {
        Slang.Release(module);
        Slang.Release(loadDiagnostics);
    }
}

static bool AllEqual(ReadOnlySpan<byte> bytes, byte value)
{
    foreach (var item in bytes)
        if (item != value)
            return false;
    return true;
}

static string ReadDiagnostics(ISlangBlob? diagnostics)
{
    if (diagnostics is null)
        return string.Empty;
    return System.Text.Encoding.UTF8.GetString(diagnostics.AsSpan()).Trim().ReplaceLineEndings(" ");
}

static string FirstLine(string text)
{
    var line = text.AsSpan();
    var newline = line.IndexOfAny('\r', '\n');
    return (newline >= 0 ? line[..newline] : line).ToString();
}

static byte[] AppendTerminator(ReadOnlySpan<byte> bytes)
{
    var terminated = new byte[bytes.Length + 1];
    bytes.CopyTo(terminated);
    return terminated;
}

# Brutal.ShaderC public type index

Command: `python docs/tools/gen_type_index.py Brutal.ShaderC --output docs/api/shaderc.index.md --enums-output docs/api/shaderc.enums.md`

Source: `Brutal.ShaderC/`. Every public type declaration is listed, including nested and generated types. Partial declarations are merged by namespace, kind, and qualified name. Entries not documented individually are marked `skipped` with a reason in the API page, not here.

| Type | Arity | Kind | Namespace | File |
| --- | --- | --- | --- | --- |
| `CompilationResult` | 0 | struct | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Structs.gen.cs` |
| `CompilationStatus` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `CompileOptions` | 0 | struct | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Structs.gen.cs`<br>`Brutal.ShaderC/Types/CompileOptions.cs` |
| `Compiler` | 0 | struct | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Structs.gen.cs` |
| `CompilerExtensions` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/HighLevel.cs` |
| `EnvVersion` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `IncludeResolveFn` | 0 | struct | `Brutal.ShaderCApi` | `Brutal.ShaderC/Types/Delegates.cs` |
| `IncludeResult` | 0 | struct | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Structs.gen.cs` |
| `IncludeResultReleaseFn` | 0 | struct | `Brutal.ShaderCApi` | `Brutal.ShaderC/Types/Delegates.cs` |
| `IncludeType` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `Limit` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `OptimizationLevel` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `Profile` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `ShaderC` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/ShaderC.gen.cs`<br>`Brutal.ShaderC/ShaderC.cs`<br>`Brutal.ShaderC/ShaderKindInference.cs`<br>`Brutal.ShaderC/Utilities/Callbacks.cs` |
| `ShaderC.Callbacks` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/Callbacks.cs` |
| `ShaderC.PInvoke` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/ShaderC.gen.cs` |
| `ShaderCompilationException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `ShaderConfigurationException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `ShaderException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `ShaderInternalException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `ShaderInvalidAssemblyException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `ShaderInvalidStageException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `ShaderKind` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `ShaderNullResultObjectException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `ShaderTransformationException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `ShaderValidationException` | 0 | class | `Brutal.ShaderCApi` | `Brutal.ShaderC/Utilities/ShaderException.cs` |
| `SourceLanguage` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `SpirvVersion` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `TargetEnv` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |
| `UniformKind` | 0 | enum | `Brutal.ShaderCApi` | `Brutal.ShaderC/Generated/Enumerations.gen.cs` |

# Brutal.Stb public type index

Command: `python docs/tools/gen_type_index.py Brutal.Stb --output docs/api/stb.index.md --enums-output docs/api/stb.enums.md`

Source: `Brutal.Stb/`. Every public type declaration is listed, including nested and generated types. Partial declarations are merged by namespace, kind, and qualified name. Entries not documented individually are marked `skipped` with a reason in the API page, not here.

| Type | Arity | Kind | Namespace | File |
| --- | --- | --- | --- | --- |
| `Stb` | 0 | class | `Brutal.StbApi` | `Brutal.Stb/DataType.cs`<br>`Brutal.Stb/Stb.cs` |
| `Stb.DataType` | 0 | enum | `Brutal.StbApi` | `Brutal.Stb/DataType.cs` |
| `StbImage16` | 0 | struct | `Brutal.StbApi` | `Brutal.Stb/StbImage16.cs` |
| `StbImage8` | 0 | struct | `Brutal.StbApi` | `Brutal.Stb/StbImage8.cs` |
| `StbImageF` | 0 | struct | `Brutal.StbApi` | `Brutal.Stb/StbImageF.cs` |

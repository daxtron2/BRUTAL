# Brutal.ImGui naming exceptions

Dear ImGui and stb types keep their `Im`/`stb`/`stbrp` prefix; methods and properties are PascalCase. Generated struct fields and enum members preserve native names.

Generated source only. 6 exceptions.

Rule coverage: 3857 / 3863 symbols (99.84%).

| Kind | Rule | Count |
| --- | --- | ---: |
| `struct` | type name | 6 |

| Kind | Symbol | Rule | Source |
| --- | --- | --- | --- |
| `struct` | `Ptr_byte__13` | type name | `Brutal.ImGui/Generated/InlineArrays.gen.cs` |
| `struct` | `byte_17` | type name | `Brutal.ImGui/Generated/InlineArrays.gen.cs` |
| `struct` | `float2_5` | type name | `Brutal.ImGui/Generated/InlineArrays.gen.cs` |
| `struct` | `float4_33` | type name | `Brutal.ImGui/Generated/InlineArrays.gen.cs` |
| `struct` | `float4_60` | type name | `Brutal.ImGui/Generated/InlineArrays.gen.cs` |
| `struct` | `ushort_5` | type name | `Brutal.ImGui/Generated/InlineArrays.gen.cs` |

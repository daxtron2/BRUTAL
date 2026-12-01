# Scanner and comparison report

Generated on 2026-10-28. Tools: `symbol_index.cs`, `gen_type_index.py`, `compare_types.py`, `compare_all.py`, `check_names.py`.

## Regeneration

The 22 earlier type indexes and their enum appendices were regenerated, and 10 large-library indexes were added for the Vulkan and ImGui package groups. They do not consume `symbol_index.cs`; the fixed scanner was rerun for all 48 libraries for type, member, naming, and lookup checks. Existing row counts did not change. `docs/api/monitor-host.enums.md` was created with zero enum members. Four enum appendices with escaped pipes were rewritten with `\|`.

The scanner parses with `LanguageVersion.Preview` and **no preprocessor symbols**. The index is platform-neutral source syntax. Inactive `#if` branches are omitted; use `--define SYMBOL` to describe a conditional build.

| Artifact group | Old | New |
| --- | --- | --- |
| Type index pages | 22 | 32 |
| Enum appendices | 21 existing + 1 new | 32 |
| Type/enum row counts | unchanged | 10 new indexes added |

## Naming exceptions

| Library | Old coverage | New coverage | Old exceptions | New exceptions |
| --- | ---: | ---: | ---: | ---: |
| Vulkan | 95.28% | 99.79% | 1,001 | 45 |
| Jolt | 99.83% | 99.83% | 17 | 17 |
| ImGui | 89.05% | 99.84% | 423 | 6 |
| Fmod | 100.00% | 100.00% | 0 | 0 |
| Sdl | 84.45% | 100.00% | 808 | 0 |

The new counts are 21,161 / 21,206 for Vulkan, 10,125 / 10,142 for Jolt, 3,857 / 3,863 for ImGui, 3,458 / 3,458 for Fmod, and 5,196 / 5,196 for Sdl.

Denominator: scanner rows under paths containing `/Generated/` whose kind is type, method, constructor, property, field, event, or enum member. It excludes hand-written source, indexers, operators, destructors, and kinds the naming checker does not classify. ImGui's 3,863 is the generated subset of its roughly 9,000 total symbol lines. Jolt's 10,142 is the generated subset of 10,894 total symbol lines; the 752-row difference is hand-written or unsupported-kind rows.

Rule changes verified by rerunning `check_names.py`. Rule definitions, up to 30 sampled matches per rule, and up to 20 mutation tests per rule are in [`NAMING_TESTS.md`](NAMING_TESTS.md). Every mutation was rejected. The ImGui `constant` rule has only 4 matching symbols, so it reports 4 samples and 4/4 mutations rather than 30 and 20/20.

- Generated struct fields preserve native names: all Vulkan, ImGui, and Sdl fields now pass.
- Vulkan `_Count` and `_Write` helper suffixes are accepted.
- ImGui generated `_<n>` overload suffixes and native property names are accepted.
- Sdl now has no exceptions. Its page is the rule plus `None`.

Remaining groups:

| Library | Pattern | Count |
| --- | --- | ---: |
| Vulkan | generated infrastructure/type names | 41 |
| Vulkan | raw `vk...` P/Invoke method names | 4 |
| ImGui | generated inline-array/native type names | 6 |
| Jolt | generated `Type_Method`/suffix names | 17 |

## Per-library comparison

Columns after `kind-mismatch` are checkout/package counts for class, struct, interface, enum, and delegate. Last three columns are checkout members, package-only members, and checkout-only members.

| library | types | package | missing | extra | kind-mismatch | class | struct | interface | enum | delegate | members | package-only | checkout-only |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Brutal.Box2D | 104 | 104 | 0 | 0 | 0 | 10/10 | 72/72 | 1/1 | 5/5 | 16/16 | 921 | 12 | 0 |
| Brutal.Collections | 12 | 12 | 0 | 0 | 0 | 5/5 | 4/4 | 3/3 | 0/0 | 0/0 | 106 | 0 | 0 |
| Brutal.Concurrency | 9 | 9 | 0 | 0 | 0 | 4/4 | 1/1 | 1/1 | 2/2 | 1/1 | 42 | 0 | 0 |
| Brutal.Core | 37 | 37 | 0 | 0 | 0 | 17/17 | 12/12 | 7/7 | 1/1 | 0/0 | 167 | 29 | 0 |
| Brutal.Fmod | 380 | 399 | 19 | 0 | 0 | 7/7 | 174/193 | 0/0 | 102/102 | 97/97 | 1772 | 38 | 0 |
| Brutal.FreeType | 0 | 0 | 0 | 0 | 0 | 0/0 | 0/0 | 0/0 | 0/0 | 0/0 | 0 | 0 | 0 |
| Brutal.Glfw | 100 | 100 | 0 | 0 | 0 | 13/13 | 15/15 | 0/0 | 23/23 | 49/49 | 697 | 0 | 0 |
| Brutal.Gli | 7 | 7 | 0 | 0 | 0 | 3/3 | 1/1 | 0/0 | 3/3 | 0/0 | 30 | 0 | 0 |
| Brutal.Gltf | 72 | 72 | 0 | 0 | 0 | 56/56 | 0/0 | 3/3 | 13/13 | 0/0 | 558 | 0 | 0 |
| Brutal.ImGui | 428 | 428 | 0 | 0 | 0 | 54/54 | 276/276 | 0/0 | 85/85 | 13/13 | 6027 | 23 | 0 |
| Brutal.ImGui.Abstractions | 20 | 20 | 0 | 0 | 0 | 12/12 | 5/5 | 0/0 | 3/3 | 0/0 | 121 | 7 | 0 |
| Brutal.ImGui.Backends | 7 | 7 | 0 | 0 | 0 | 3/3 | 1/1 | 2/2 | 1/1 | 0/0 | 22 | 0 | 0 |
| Brutal.ImGui.Extensions | 2 | 2 | 0 | 0 | 0 | 2/2 | 0/0 | 0/0 | 0/0 | 0/0 | 22 | 0 | 0 |
| Brutal.ImGui.FreeType | 3 | 3 | 0 | 0 | 0 | 2/2 | 0/0 | 0/0 | 1/1 | 0/0 | 6 | 0 | 0 |
| Brutal.ImPlot | 115 | 115 | 0 | 0 | 0 | 20/20 | 55/55 | 0/0 | 36/36 | 4/4 | 1530 | 0 | 0 |
| Brutal.Interop | 8 | 8 | 0 | 0 | 0 | 6/6 | 1/1 | 1/1 | 0/0 | 0/0 | 9 | 0 | 0 |
| Brutal.Jolt | 447 | 716 | 269 | 0 | 0 | 22/22 | 375/644 | 0/0 | 50/50 | 0/0 | 9497 | 538 | 0 |
| Brutal.Ktx | 37 | 37 | 0 | 0 | 0 | 6/6 | 13/13 | 0/0 | 17/17 | 1/1 | 285 | 0 | 0 |
| Brutal.Localization | 20 | 20 | 0 | 0 | 0 | 16/16 | 2/2 | 1/1 | 0/0 | 1/1 | 66 | 10 | 0 |
| Brutal.Logging | 14 | 14 | 0 | 0 | 0 | 5/5 | 8/8 | 1/1 | 0/0 | 0/0 | 28 | 0 | 0 |
| Brutal.Maths | 1 | 1 | 0 | 0 | 0 | 1/1 | 0/0 | 0/0 | 0/0 | 0/0 | 20 | 0 | 0 |
| Brutal.Memory | 4 | 4 | 0 | 0 | 0 | 2/2 | 0/0 | 2/2 | 0/0 | 0/0 | 27 | 0 | 0 |
| Brutal.MeshOptimizer | 9 | 9 | 0 | 0 | 0 | 1/1 | 7/7 | 0/0 | 1/1 | 0/0 | 107 | 0 | 0 |
| Brutal.Monitor.Common | 4 | 4 | 0 | 0 | 0 | 1/1 | 2/2 | 0/0 | 1/1 | 0/0 | 11 | 0 | 0 |
| Brutal.Monitor.Host | 3 | 3 | 0 | 0 | 0 | 2/2 | 1/1 | 0/0 | 0/0 | 0/0 | 28 | 0 | 0 |
| Brutal.NativeFileDialog | 8 | 8 | 0 | 0 | 0 | 1/1 | 6/6 | 0/0 | 1/1 | 0/0 | 20 | 0 | 0 |
| Brutal.NotCurses | 71 | 90 | 19 | 0 | 0 | 5/5 | 45/64 | 0/0 | 21/21 | 0/0 | 1517 | 38 | 0 |
| Brutal.Numerics | 106 | 106 | 0 | 0 | 0 | 16/16 | 58/58 | 26/26 | 6/6 | 0/0 | 4692 | 0 | 0 |
| Brutal.OpenAl | 133 | 136 | 3 | 0 | 0 | 23/23 | 36/39 | 0/0 | 70/70 | 4/4 | 1495 | 46 | 0 |
| Brutal.OpenGl | 37 | 37 | 0 | 0 | 0 | 5/5 | 14/14 | 0/0 | 17/17 | 1/1 | 2672 | 70 | 0 |
| Brutal.RakNet | 30 | 30 | 0 | 0 | 0 | 4/4 | 17/17 | 0/0 | 9/9 | 0/0 | 153 | 0 | 0 |
| Brutal.Render.Mesh | 8 | 8 | 0 | 0 | 0 | 4/4 | 1/1 | 3/3 | 0/0 | 0/0 | 71 | 0 | 0 |
| Brutal.RenderDoc | 12 | 12 | 0 | 0 | 0 | 4/4 | 3/3 | 0/0 | 5/5 | 0/0 | 85 | 6 | 0 |
| Brutal.RenderDoc.ImGui | 1 | 1 | 0 | 0 | 0 | 1/1 | 0/0 | 0/0 | 0/0 | 0/0 | 3 | 0 | 0 |
| Brutal.Sdl | 290 | 299 | 9 | 0 | 0 | 17/17 | 129/138 | 0/0 | 108/108 | 36/36 | 3455 | 18 | 0 |
| Brutal.Sdl.Image | 7 | 9 | 2 | 0 | 0 | 3/3 | 3/5 | 0/0 | 1/1 | 0/0 | 245 | 4 | 0 |
| Brutal.Sdl.Mixer | 18 | 23 | 5 | 0 | 0 | 3/3 | 7/12 | 0/0 | 0/0 | 8/8 | 309 | 10 | 0 |
| Brutal.Sdl.Ttf | 20 | 21 | 1 | 0 | 0 | 3/3 | 9/10 | 0/0 | 8/8 | 0/0 | 378 | 2 | 0 |
| Brutal.ShaderC | 30 | 33 | 3 | 0 | 0 | 13/13 | 6/9 | 0/0 | 11/11 | 0/0 | 109 | 6 | 0 |
| Brutal.Slang | 129 | 146 | 17 | 0 | 0 | 21/21 | 35/52 | 23/23 | 50/50 | 0/0 | 934 | 92 | 0 |
| Brutal.Stb | 5 | 5 | 0 | 0 | 0 | 1/1 | 3/3 | 0/0 | 1/1 | 0/0 | 42 | 0 | 0 |
| Brutal.Strings | 21 | 21 | 0 | 0 | 0 | 14/14 | 5/5 | 2/2 | 0/0 | 0/0 | 175 | 0 | 0 |
| Brutal.Texture | 39 | 39 | 0 | 0 | 0 | 32/32 | 4/4 | 1/1 | 2/2 | 0/0 | 109 | 7 | 0 |
| Brutal.Texture.Abstractions | 16 | 16 | 0 | 0 | 0 | 9/9 | 5/5 | 0/0 | 2/2 | 0/0 | 70 | 13 | 0 |
| Brutal.Vulkan | 2782 | 2782 | 0 | 0 | 0 | 17/17 | 2392/2392 | 2/2 | 371/371 | 0/0 | 10731 | 25 | 0 |
| Brutal.Vulkan.Abstractions | 103 | 103 | 0 | 0 | 0 | 46/46 | 39/39 | 14/14 | 4/4 | 0/0 | 438 | 89 | 0 |
| Brutal.Vulkan.Vma | 44 | 44 | 0 | 0 | 0 | 5/5 | 30/30 | 1/1 | 8/8 | 0/0 | 294 | 0 | 0 |
| Brutal.ZLib | 0 | 0 | 0 | 0 | 0 | 0/0 | 0/0 | 0/0 | 0/0 | 0/0 | 0 | 0 | 0 |

All 48 libraries have zero kind mismatches. Totals: 1,083 package-only members and 0 checkout-only members.
## Changes from the previous baseline

| Library | Changed fields (old → new) |
| --- | --- |
| Brutal.Box2D | package 107→104; missing 3→0 |
| Brutal.Collections | members 101→106; package_only 5→0 |
| Brutal.Concurrency | members 41→42; package_only 1→0 |
| Brutal.Core | members 148→167; package_only 49→29 |
| Brutal.Fmod | package 409→399; missing 29→19 |
| Brutal.Glfw | package 102→100; missing 2→0; members 675→697; package_only 22→0 |
| Brutal.ImGui | package 444→428; missing 16→0; members 6026→6027; package_only 24→23; checkout_only 0→0 |
| Brutal.ImPlot | package 116→115; missing 1→0 |
| Brutal.Interop | members 8→9; package_only 1→0 |
| Brutal.Jolt | members 9495→9497; package_only 540→538 |
| Brutal.Ktx | package 39→37; missing 2→0 |
| Brutal.Localization | members 65→66; package_only 11→10 |
| Brutal.Logging | members 27→28; package_only 1→0 |
| Brutal.Memory | members 26→27; package_only 1→0 |
| Brutal.NotCurses | package 93→90; missing 22→19 |
| Brutal.Numerics | members 4516→4692; package_only 176→0 |
| Brutal.OpenAl | members 1486→1495; package_only 55→46 |
| Brutal.RakNet | package 36→30; missing 6→0 |
| Brutal.Render.Mesh | members 69→71; package_only 2→0 |
| Brutal.Sdl | package 313→299; missing 23→9 |
| Brutal.Slang | package 149→146; missing 20→17; members 804→934; package_only 222→92 |
| Brutal.Strings | members 172→175; package_only 3→0 |
| Brutal.Texture | members 108→109; package_only 14→7 |
| Brutal.Texture.Abstractions | members 69→70; package_only 14→13 |
| Brutal.Vulkan | package 2903→2782; missing 121→0 |
| Brutal.Vulkan.Abstractions | members 423→438; package_only 104→89 |
| Brutal.Vulkan.Vma | members 223→294; package_only 71→0 |

Package `types` drops are the fixed-buffer exclusion. Member increases include interface members, indexers, operators, explicit-interface members, primary constructors, and extension-block members.
P/Invoke name validation is recorded in [`PINVOKE_NAMES.md`](PINVOKE_NAMES.md).

## Fixed-buffer exclusion

Every excluded package-only type has a name containing `e__FixedBuffer` and carries `[CompilerGenerated]` in metadata. Confirmed with `list_public_types` metadata inspection. They are excluded from `compare_types.py` and listed only in the five `*.generated-types.md` explanatory pages. Excluded counts: Vulkan 121, ImGui 16, Fmod 10, Sdl 14, Ktx 2, Glfw 2, Box2D 3, NotCurses 3, RakNet 6, Slang 3, ImPlot 1. Total 181.

## Comparator exclusion rules

- Package type with `[CompilerGenerated]` and a name matching `*e__FixedBuffer`: excluded from type comparison.
- Constructors: excluded from member comparison on both sides.
- Enum types and `value__` fields: excluded from member comparison.
- Delegate types and their generated members: excluded from member comparison.
- Explicit interface implementations: excluded by the `Type.Member` name pattern on the source side.
- Operators and conversion operators: excluded from source member comparison by the `operator` signature token.
- Destructors: not classified as public members.
- Package special-name methods: excluded except constructors.
- Compiler-generated accessor methods: excluded from the package side only when no source method with the same `get_`/`set_` name exists. This keeps real methods named `get_line_begin`/`get_line_end` comparable while dropping extension-property accessors. The final result is 0 checkout-only rows.
- Indexers: normalized to the property name `Item` for comparison; parameter count is normalized to the package property count.
- Package members whose declaring type is not in the checkout type set: excluded.

## Package-only member causes

| Library | Total | Generated handle members | Compiler-generated record members | Scanner gaps |
| --- | ---: | ---: | ---: | ---: |
| `Box2D` | 12 | 0 | 12 | 0 |
| `Core` | 29 | 0 | 15 | 14 |
| `Fmod` | 38 | 38 | 0 | 0 |
| `ImGui` | 23 | 0 | 23 | 0 |
| `ImGui.Abstractions` | 7 | 0 | 7 | 0 |
| `Jolt` | 538 | 538 | 0 | 0 |
| `Localization` | 10 | 0 | 10 | 0 |
| `NotCurses` | 38 | 38 | 0 | 0 |
| `OpenAl` | 46 | 6 | 40 | 0 |
| `OpenGl` | 70 | 0 | 70 | 0 |
| `RenderDoc` | 6 | 0 | 6 | 0 |
| `Sdl` | 18 | 18 | 0 | 0 |
| `Sdl.Image` | 4 | 4 | 0 | 0 |
| `Sdl.Mixer` | 10 | 10 | 0 | 0 |
| `Sdl.Ttf` | 2 | 2 | 0 | 0 |
| `ShaderC` | 6 | 6 | 0 | 0 |
| `Slang` | 92 | 34 | 0 | 58 |
| `Texture` | 7 | 0 | 7 | 0 |
| `Texture.Abstractions` | 13 | 0 | 13 | 0 |
| `Vulkan` | 25 | 0 | 25 | 0 |
| `Vulkan.Abstractions` | 89 | 0 | 89 | 0 |
| **Total** | **1,083** | **694** | **317** | **72** |

Remaining scanner gaps: `Slang` 58 (COM interface flattening) and `Core` 14 (generated operator metadata). `Texture` is now 7 record members with no gap.

Checkout-only rows: 0. The comparator now retains real source methods named `get_*`/`set_*` and filters only package accessors with no source method row, so `ImGuiTextIndexExtensions.get_line_begin` and `get_line_end` match instead of disappearing.
## Old package-only explanations

| Library | Previous count | Cause and correction |
| --- | ---: | --- |
| `Numerics` | 176 | Implicit interface members and indexers were not emitted by the scanner. Now 0. |
| `Core` | 49 | 15 record members plus 29 extension-block gaps. Now 29 package-only (15 record + 14 generated-operator metadata) and 0 checkout-only. |
| `Slang` | 222 | 34 generated handle members plus 188 COM interface members. Now 92. |
| `ImGui` | 24 | Record-generated members. Now 23. |
| `Collections` | 5 | Interface `Item` members and indexers. Now 0. |
| `Strings` | 3 | Interface `Item` members. Now 0. |
| `Jolt` | 540 | 538 generated handle members and 2 other rows. Now 538, all handle members. |
| `Texture` | 14 | 7 record members plus 7 extension rows. Now 7 package-only record members and 0 checkout-only. |
| **Total** | **1,209** | **1,083 package-only + 0 checkout-only** |


## Package-only types

| Library | Package-only types |
| --- | ---: |
| Brutal.Fmod | 19 |
| Brutal.Jolt | 269 |
| Brutal.NotCurses | 19 |
| Brutal.OpenAl | 3 |
| Brutal.Sdl | 9 |
| Brutal.Sdl.Image | 2 |
| Brutal.Sdl.Mixer | 5 |
| Brutal.Sdl.Ttf | 1 |
| Brutal.ShaderC | 3 |
| Brutal.Slang | 17 |

All are generated handles. Compiler fixed buffers are excluded and listed in the generated-types pages.

## Declaration-shape probe

A temporary fixture was parsed with no preprocessor defines. The probe included:

```csharp
[Obsolete]
public class Attributed { [Obsolete] public int Value { get; set; } [Obsolete] public void Run() { } }
public class Expr { public int Value => 1; public int Add(int x) => x + 1; }
public partial class PartialType { public void A() { } }
public partial class PartialType { public void B() { } }
#if NEVER
public class Conditional { public void Hidden() { } }
#else
public class Conditional { public void Shown() { } }
#endif
public class Outer { public class Inner { public void M() { } } }
public class Advanced {
    public int this[int i] => i;
    public static Advanced operator +(Advanced a, Advanced b) => a;
    public static implicit operator int(Advanced a) => 0;
    public event Action? Changed { add { } remove { } }
    ~Advanced() { }
}
public class Impl : IFoo { void IFoo.Foo() { } }
public record Rec(int X);
public struct Primary(int y) { public int Y => y; }
```

All listed shapes now emit. Partial type rows dedupe to one. C# extension blocks are emitted after the Vma fix; the receiver is included as the first parameter. Still unsupported: conditional branches under undefined symbols (only the active branch is indexed).

## Handles

| Library | Top-level handles in checkout | Package-only nested `Handle` types | Other package-only types |
| --- | ---: | ---: | --- |
| Fmod | 19 | 19 | none after fixed-buffer exclusion |
| Sdl | 9 | 9 | none after fixed-buffer exclusion |
| Jolt | 269 | 269 | none |
| NotCurses | 19 | 19 | none after fixed-buffer exclusion |
| OpenAl | 3 | 3 | none |
| Slang | 17 | 17 | none |
| ShaderC | 3 | 3 | none |
| Sdl.Image | 2 | 2 | none |
| Sdl.Mixer | 5 | 5 | none |
| Sdl.Ttf | 1 | 1 | none |

The top-level handle structs exist in checkout. The nested `.Handle` type and the `Pointer` property plus `IsNull()` method are generated. `Pointer`/`IsNull` account for 38 Fmod, 18 Sdl, 538 Jolt, 38 NotCurses, 6 OpenAl, 34 Slang, 6 ShaderC, 4 Sdl.Image, 10 Sdl.Mixer, and 2 Sdl.Ttf package-only members.

## Fmod retagging

`concepts/fmod.md` and `api/fmod.md` now state that the pilot is not runtime-verified. The sample verified only `Fmod.VERSION`, `Result.Ok`, `ErrInvalidParam.GetErrorString()`, `Check()` throw/return and message, `AdvancedSettings.CbSize`, `CreateSoundExInfo.Default` size/zero fields, the three DSP struct sizes and offsets, `UserProperty` union offsets, four reverb presets, and the zero-pointer `FileAsyncDoneFuncPtr.Invoke` path. Native Core/Studio behavior remains Unverified.

## Remaining items

| Item | State |
| --- | --- |
| Analyzer investigation | Core analyzers: `FixedAnalyzer`, `OperatingSystemAnalyzer`, `Resources`, `VarAnalyzer`; no generator. Interop: `InteropHandleGenerator`. |
| Generated-types docs | `[InteropHandle]` corrected; fixed buffers documented with literal `<Field>e__FixedBuffer` examples and excluded from comparison. |
| Naming-exception grouping | Pages have kind/rule count summaries and sorted rows. Five libraries only. |
| `lookup_symbol.py` | Returns one line for multiline declarations and tags summaries Unverified. |
| Fmod pilot | Pages complete, native behavior Unverified. |
| Sdl pilot | Pages complete, sample passed on Windows. |
| Fmod/Sdl missing data | See the Pilot data section below. |

## Pilot data

| Page | Lines | Bytes |
| --- | ---: | ---: |
| `concepts/fmod.md` | 180 | 26,161 |
| `api/fmod.md` | 272 | 22,621 |
| `api/fmod.index.md` | 388 | 47,390 |
| `api/fmod.enums.md` | 948 | 101,191 |
| `api/fmod.generated-types.md` | 47 | 1,797 |
| `api/fmod.exceptions.md` | 9 | 206 |
| `samples/Docs/DocsFmod.cs` | 190 | 7,394 |
| `concepts/sdl.md` | 140 | 22,011 |
| `api/sdl.md` | 340 | 34,103 |
| `api/sdl.index.md` | 298 | 31,910 |
| `api/sdl.enums.md` | 1,508 | 145,238 |
| `api/sdl.generated-types.md` | 41 | 1,588 |
| `api/sdl.exceptions.md` | 822 | 67,388 |
| `samples/Docs/DocsSdl.cs` | 190 | 6,500 |

Agent-written pages: Fmod 2 pages, 452 lines. Sdl 2 pages, 480 lines.

Exception pages present a heading, the rule note, the exception count, a kind/rule count table, and sorted rows. Fmod has 0 rows. Sdl has 808 rows, all `field` / `member name`.

## Sdl add-ons

The Sdl pilot covers only `Brutal.Sdl`. It does not include concept or API pages for `Brutal.Sdl.Image`, `Brutal.Sdl.Mixer`, or `Brutal.Sdl.Ttf`. Their type counts appear only in `SIZES.md`, and their handle rows appear in this report. Treat them as unwritten.

## Recommended template changes

- Add optional concept sections for native library loading, hardware detection, result codes, and callback threading.
- Add a `Native assets` header line and a managed-only sample recipe that prints `SKIPPED` and exits 0.
- Allow grouped rows in skipped-type tables for generated families.
- Add a wrapper-convention slot for `TryX`/`X` bindings.
- Require comment-derived behavior to be tagged Unverified.

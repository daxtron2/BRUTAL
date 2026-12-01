---
name: brutal-docs
description: >
  Local BRUTAL framework documentation and samples. Use when answering questions
  about BRUTAL APIs, ownership, lifecycle, native bindings, package versions,
  generated types, or when writing code against the BRUTAL NuGet packages.
---

# BRUTAL documentation

Use this skill for any BRUTAL framework question. The copied documentation is the
authoritative agent-facing reference. The copied samples are the executable checks.

## Start here

1. Read `docs/INDEX.md` for every page and when to use it.
2. Read `docs/STATUS.md` before trusting a claim. It records blocked and
   non-testable items, known discrepancies, sample hardware, and exact package pins.
3. Use `NAVIGATION.json` for machine-readable page, symbol-index, and sample discovery.
4. Read the concept page first, then the API page, then grep the generated index.
5. Grep `docs/symbols/*.symbols.txt`; never read a symbol index whole.

## Navigate

```sh
python tools/search_docs.py "CreateDevice"
python tools/search_docs.py "VmaAllocator" --regex --limit 20
python tools/search_docs.py "SdlWindowFlags.Hidden" --path sdl --limit 3
python tools/search_symbols.py "BodyInterface"
python tools/search_symbols.py "VmaAllocator" --library Vulkan --limit 20
```

Without Python:

```sh
rg -n "BodyInterface" docs/symbols
# PowerShell
Select-String -Path docs/symbols/*.symbols.txt -Pattern "BodyInterface"
```

Each symbol line is:
`namespace|kind|DeclaringType|signature-with-return-type|modifiers|package`.

The symbol files are built from the pinned package assemblies, including generator-emitted members.

- `docs/concepts/<subsystem>.md`: mental model and lifecycle.
- `docs/api/<subsystem>.md`: hand-written surface and skipped types.
- `docs/api/<subsystem>.index.md`: every public type by namespace and file.
- `docs/api/<subsystem>.enums.md`: every enum member and value.
- `docs/api/<subsystem>.exceptions.md`: naming exceptions.
- `docs/api/<subsystem>.generated-types.md`: package-only generated types.
- `samples/Docs/Docs<Subsystem>.cs`: runnable package-pinned sample.

## Trust rules

- **Verified** means code or a named sample run supports the claim.
- **Unverified** means source or a comment states it without a confirming run.
- **Inferred** claims are only in a page's Inferences section or `docs/INFERENCES.md`.
- Read `docs/STATUS.md` for blocked items before treating native behavior as known.
- The documentation describes the pinned packages in `docs/PACKAGES.md`, not a
  source build. This checkout has no solution or project files.
- `Brutal.Maths` is documented inside `numerics`; native-only packages have no pages.

## Verification

```sh
python tools/check_staleness.py
python tools/check_headers.py
python tools/validate_skill.py
```

`check_staleness.py` compares checkout framework source, pinned package assemblies,
and documentation/sample copies against the manifest. It lists the concept/API
pages whose source or package changed. `check_headers.py` compares copied demo
samples and license files against the checkout, lists demos without a copyright
header, and fails if a copied header was lost. `validate_skill.py` checks the skill
manifest, navigation (docs, symbols, and samples), links, table shapes, copied-file
hashes, sample pins, and builds every copied `samples/Docs/Docs*.cs` file.

Run a sample with:

```sh
dotnet run samples/Docs/DocsVulkan.cs
```

A sample that lacks native hardware or a native library prints `SKIPPED: <reason>`
and exits 0. A skip is not a pass.

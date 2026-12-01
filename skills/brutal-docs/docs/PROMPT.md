# Task: Write agent-facing documentation for the BRUTAL framework

## Purpose
BRUTAL is a C# game development framework (repo root: this directory). It has demos but no real documentation. Write documentation that a coding agent can read before building a game with BRUTAL, so the agent does not need to read the framework source.

The reader is an AI coding agent. A human (TJ) uses the docs for private learning and will review them. The docs are not a tutorial and not marketing material. Do not write getting-started guides yet.

## Ground truth
- The code in this repo at its current state is the only source of truth for what the framework does.
- You may read any file in the repo: source, demos, README, LICENSE, NOTICE, comments.
- You may use external resources (articles, talks, posts) only to clarify intent. Never let them override the code.
- Document only what the code does today. Do not document planned, roadmap, or future features. If you find TODOs, stubs, or NotImplemented members, record them in docs/STATUS.md and describe the member in the docs as "not implemented".
- Do not call the license "open source" or "source-available" in the docs. Quote the license terms as written in LICENSE and NOTICE, including attribution requirements, and link the files.
- Discover the repo structure yourself. Do not assume subsystem names, folder layout, or conventions. Derive them from the repo.

## Environment and boundaries
- Windows 11, .NET 10.
- You may build and run the demos. Running them to confirm behavior is encouraged but not required.
- You may create and edit files only in `docs/` and in one new subdirectory under `samples/`. Follow the naming convention of the existing sample directories.
- Do not modify anything else. This includes framework source, existing samples, solution files, and shared build files such as Directory.Build.props or Directory.Packages.props.
- Your samples must be self-contained. Put every project file and setting they need inside your new samples subdirectory.
- If a sample cannot build without a change outside the allowed locations, do not make the change. Record the blocker in docs/STATUS.md and continue with other work.

## Status tags
Tag every claim in the docs with one of these:
- **Verified**: confirmed by reading the code, or by building or running a sample. Cite the source file path and symbol.
- **Unverified**: stated by the code or a comment, but not confirmed. Cite the source.
- **Inferred**: your conclusion from usage patterns or behavior. Inferred claims never go in the main body of a page. Put them in the page's "Inferences" section.

If you cannot tell whether a claim is Verified or Unverified, use Unverified. Never invent an API, parameter, default value, or behavior. If a symbol is not in the repo, it does not exist.

## Output layout
- `docs/INDEX.md`: every page with a one-line description of what it covers and when to read it. Agents read this first.
- `docs/GLOSSARY.md`: canonical names for framework terms. Use these names everywhere.
- `docs/STATUS.md`: per-subsystem state (not started, in progress, done), the list of unverified items, the list of stubs and unimplemented members, the list of skipped items with reasons, the list of build blockers, and the next subsystem to document. This file is your handoff note between sessions. Keep it current.
- `docs/OUTLINE.md`: the approved Phase 0 outline.
- `docs/concepts/<subsystem>.md`: the mental model of a subsystem.
- `docs/api/<subsystem>.md`: reference for public types and members, organized to mirror the source namespaces.
- Each concept and API page ends with an "Inferences" section. Each entry gives the claim, the evidence (file and symbol, or observed demo behavior), and a confidence level (low, medium, high). Write "None" if empty. TJ will read these and confirm or reject them.

### Concept page contents
Purpose, key types, lifecycle, how it interacts with other subsystems (link, do not re-explain), constraints and gotchas, and a minimal example.

### API reference entry contents
Signature copied from source, parameters, return value, behavior, threading or ordering constraints if they exist in code, exceptions that the code throws, and status tag. Skip fields you cannot fill. Do not pad.

## Code samples
- Put every sample in the new `samples/` subdirectory as a buildable project.
- Build each sample before you reference it in docs. Do not include code in docs that you have not compiled.
- Docs may show short excerpts. Link to the full sample.
- If a sample fails to build or run, record the failure in STATUS.md. Do not hide it.

## Writing rules
- Use plain verbs and active voice.
- One idea per sentence.
- No semicolons.
- No marketing adjectives (powerful, robust, seamless, flexible, easy).
- No filler openings or closings. No summaries that repeat the page.
- Prefer tables and short lists for reference material. Use prose only for concept explanations.
- Use the names in GLOSSARY.md consistently. Do not rename a thing between pages.
- Do not restate what the signature already says.
- Do not explain C# or .NET basics.

## Process (follow in order, stop where stated)

### Phase 0: Inventory and outline
1. Read the repo. List every subsystem, its location, and its public surface.
2. Determine the dependency order between subsystems.
3. Classify subsystems as core or non-core. Justify the classification using the demos and the README.
4. Write docs/OUTLINE.md with: subsystem list, dependency order, core vs non-core, proposed pages, and a draft glossary.
5. STOP. Wait for TJ's approval of the outline.

### Phase 1: Pilot
1. Pick the smallest self-contained core subsystem.
2. Write its concept page, API page, sample, glossary entries, INDEX entry, and STATUS entry.
3. STOP. Wait for TJ's review of format, tagging, tone, and sample quality.

### Phase 2: Core subsystems
1. Document the remaining core subsystems in dependency order.
2. Start each subsystem with a fresh context. If subagents are available, use one per subsystem. If not, start a new session per subsystem. Each subsystem's context should contain only INDEX.md, GLOSSARY.md, STATUS.md, the pages for its dependencies, and its own source.
3. Finish each subsystem by updating INDEX.md, GLOSSARY.md, and STATUS.md.
4. Do not stop between subsystems. STOP after the last core subsystem and wait for review.

### Phase 3: Remaining framework
1. Repeat the Phase 2 procedure for all non-core subsystems.
2. Cover as much public surface as you can, so a game-building agent rarely needs the source.
3. When finished, report: subsystems completed, every item tagged Unverified (grouped by subsystem), every stub or unimplemented member, every skipped item with its reason, every build blocker, and the count of inferences awaiting review.
4. STOP and wait for review.

## Done criteria for each subsystem
- Every public type in the subsystem appears in the API page or is listed in STATUS.md as skipped with a reason.
- Every claim has a tag and a source citation.
- Every sample builds.
- Terms match GLOSSARY.md.
- Links resolve.
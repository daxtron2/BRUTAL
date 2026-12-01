# Logging

**Subsystem:** `logging`
**Libraries:** `Brutal.Logging` (`Brutal.Logging`, `Brutal.Logging.Internal`)
**Sample:** [`samples/Docs/DocsLogging.cs`](../../samples/Docs/DocsLogging.cs) pinned to `Ahwoo.Brutal.Logging@2026.10.3`

**Package differences:** Pinned `Ahwoo.Brutal.Logging@2026.10.3`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Logging@2026.10.3`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

`Brutal.Logging` wraps `Microsoft.Extensions.Logging` in a static registry of named categories. A caller writes `LogCategory.Make("Network").Warning($"retry {attempt}")`, and the interpolation is skipped entirely when the category, the level, or global logging is off. **Verified** (`Brutal.Logging/LogCategory.cs`, `LogCategory.Make` and `LogCategory.Warning`, `Brutal.Logging/LogString.cs`, `LogString<TLevel>` constructor, `samples/Docs/DocsLogging.cs`, observed `levelEvaluations == 0`, `categoryEvaluations == 0`, and `globalEvaluations == 0`).

A suppressed call also allocates nothing, whether the argument is an interpolated string or a `ReadOnlySpan<char>`. **Verified** (`samples/Docs/DocsLogging.cs`, printed `suppressed interpolated allocation: 0 bytes` and `suppressed span allocation: 0 bytes`).

The subsystem solves three problems. It removes the `ILogger` plumbing from call sites by holding one logger per category. It encodes the level in the handler's type parameter, so the call site passes no `LogLevel` and the handler can ask the logger whether the level is enabled before the interpolated arguments are evaluated. It adds a global kill switch that no provider filter can override. **Verified** (`Brutal.Logging/LogCategory.cs`, `Log`, `LoggingEnabled`, `IsEnabled`, `Brutal.Logging/LogString.cs`, the constructor calls `category.IsEnabled(logLevel)`).

`LogSystem.Initialize(Action<ILoggingBuilder>)` builds the underlying `ILoggerFactory` from a caller-supplied builder, so providers, filters, and console formatting come from `Microsoft.Extensions.Logging`. **Verified** (`Brutal.Logging/LogSystem.cs`, `LogSystem.Initialize`, `samples/Docs/DocsLogging.cs`, passes `SetMinimumLevel` and `AddProvider` and captures only the levels that pass).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `LogSystem` | `Brutal.Logging` | Static entry point. `Initialize` builds the factory and enables logging. `IsEnabled` is the global switch. | **Verified** (`Brutal.Logging/LogSystem.cs`, `LogSystem`) |
| `LogCategory` | `Brutal.Logging` | Named channel with `Trace`, `Debug`, `Info`, `Warning`, `Error`, `Critical`, `Log`, and exception overloads. Also the per-category enable flag. | **Verified** (`Brutal.Logging/LogCategory.cs`, `LogCategory`) |
| `DefaultCategory` | `Brutal.Logging` | Static holder of `Log`, a category named `Default`. | **Verified** (`Brutal.Logging/DefaultCategory.cs`, `DefaultCategory.Log`, `samples/Docs/DocsLogging.cs`, captured category `Default`) |
| `LogString<TLevel>` | `Brutal.Logging.Internal` | Interpolated-string handler that suppresses interpolation when the level is not enabled. Carries `[InterpolatedStringHandler]` and `[EditorBrowsable(Never)]`. | **Verified** (`Brutal.Logging/LogString.cs`, `LogString<TLevel>`, `samples/Docs/DocsLogging.cs`, the suppressed interpolation checks and the `0 bytes` allocation prints) |
| `ILogLevel` | `Brutal.Logging.Internal` | Marker that exposes one `LogLevel`. The level structs implement it. | **Verified** (`Brutal.Logging/LogString.cs`, `ILogLevel`) |
| `Trace`, `Debug`, `Information`, `Warning`, `Error`, `Critical` | `Brutal.Logging.Internal` | Level structs used as the `TLevel` argument of `LogString<TLevel>`. Each `Level` property returns the matching `LogLevel`. | **Verified** (`Brutal.Logging/LogString.cs`, the six structs, `samples/Docs/DocsLogging.cs`, one entry per level) |
| `Dynamic` | `Brutal.Logging.Internal` | Level struct for `Log(LogLevel, ...)`. Its parameterless `Level` throws, because the level arrives through the five-argument handler constructor. | **Verified** (`Brutal.Logging/LogString.cs`, `Dynamic.Level`, `Brutal.Logging/LogCategory.cs`, `Log`) |
| `LogException` | `Brutal.Logging` | Base class for logging exceptions. | **Verified** (`Brutal.Logging/LogSystem.cs`, `LogException`) |
| `LogNotInitializedException` | `Brutal.Logging` | Thrown when global and category logging are on but the category has no logger. Carries a fixed message. | **Verified** (`Brutal.Logging/LogSystem.cs`, `LogNotInitializedException`, `samples/Docs/DocsLogging.cs`, caught before `Initialize`) |

## Lifecycle

1. Create or fetch a category. `LogCategory.Make(name)` returns the registered instance or adds one. A new category takes `Logger` from the current factory, which is null before `Initialize`. `Get` throws `KeyNotFoundException` for an unknown name, and `TryGet` returns false. **Verified** (`Brutal.Logging/LogCategory.cs`, `Make`, `Get`, `TryGet`, `samples/Docs/DocsLogging.cs`, `LoggerIsNull=True` before `Initialize` and the `KeyNotFoundException` check).
2. Initialize once. `LogSystem.Initialize(builder)` sets `IsEnabled = true`, calls `LoggerFactory.Create(builder)`, and assigns a fresh logger to every category already in the registry. Categories created later take their logger from the same factory. **Verified** (`Brutal.Logging/LogSystem.cs`, `Initialize`, `samples/Docs/DocsLogging.cs`, `Early.LoggerIsNull=False` after `Initialize`).
3. Write a message. The compiler builds `LogString<TLevel>` with the category and the level. Its constructor calls `IsEnabled(logLevel)` and rents a pooled `StringBuilder<char>` only when that returns true. A suppressed call rents no builder and allocates nothing. `Log` then drains the handler, checks the global and category switches, checks the logger and the logger's own level filter, and forwards the text to `ILogger.Log`. **Verified** (`Brutal.Logging/LogString.cs`, constructor and `AppendFormatted`, `Brutal.Logging/LogCategory.cs`, `Log`, `samples/Docs/DocsLogging.cs`, `suppressed interpolated allocation: 0 bytes`).
4. Optionally append caller info. When `LogCategory.AppendCallerInfo` is true, the message goes through the template `"{Message} {SourceMemberName} (in {SourceFilePath}:{SourceLineNumber})"`. The `Error(Exception)` and `Critical(Exception)` overloads force this on regardless of the flag. **Verified** (`Brutal.Logging/LogCategory.cs`, `Log` and the exception overloads, `samples/Docs/DocsLogging.cs`, printed `with caller info <Main>$ (in ...DocsLogging.cs:<line>)` and the forced caller info on the exception entry).
5. Disable and re-enable. `IsCategoryEnabled` stops one category, and `LogSystem.IsEnabled` stops all logging. Both are checked before the handler appends, so a disabled call evaluates no interpolated argument. `Log` checks both switches again before forwarding, so a handler built while a switch was on is discarded when the switch flips before the call. Re-enabling resumes without rebuilding the category. **Verified** (`Brutal.Logging/LogCategory.cs`, `IsEnabled` and `LoggingEnabled`, `Brutal.Logging/LogString.cs`, constructor, `samples/Docs/DocsLogging.cs`, both zero-evaluation checks, the discarded stale handler, and the resume after each switch).
6. Reinitialize if the provider setup changes. A second `Initialize` creates a new factory and replaces the logger on every registered category. The old factory is not disposed, and there is no shutdown method. **Verified** (`Brutal.Logging/LogSystem.cs`, `Initialize`, `samples/Docs/DocsLogging.cs`, reinitializes from `Warning` to `Trace` and all six levels then arrive).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| [`strings`](strings.md) | `LogString<TLevel>` rents `StringBuilder<char>` from `StringBuilderPool<char>.Shared`, appends literals and formatted values into it, and returns it in `ToStringAndClear`. See [`docs/concepts/strings.md`](strings.md) and [`docs/api/strings.md`](../api/strings.md). | **Verified** (`Brutal.Logging/LogString.cs`, `_sb`, the constructor, `ToStringAndClear`) |
| `Microsoft.Extensions.Logging` | `LogSystem.Initialize` takes `Action<ILoggingBuilder>` and stores an `ILoggerFactory`. `LogCategory` holds an `ILogger?`, calls `ILogger.IsEnabled(LogLevel)` and `ILogger.Log`, and maps each level struct to a `LogLevel`. The package depends on `Microsoft.Extensions.Logging` and `Microsoft.Extensions.Logging.Console` 10.0.0. | **Verified** (`Brutal.Logging/LogSystem.cs`, `Factory` and `Initialize`, `Brutal.Logging/LogCategory.cs`, `Logger` and `IsEnabled`, the `Ahwoo.Brutal.Logging` 2026.10.2 `.nuspec` dependency group) |
| `core` | No `Brutal.Core` symbol is used in this library. The dependency comes from the package graph, not from a type reference. The [core](core.md) page documents those types. | **Verified** (`Brutal.Logging/**`, the four `using` directives name only `System.*`, `Brutal.Logging.Internal`, `Brutal.Strings`, and `Microsoft.Extensions.Logging`) |

No other BRUTAL library is referenced. **Verified** (the `using` directives across `Brutal.Logging/`).

## Related pages

- [`docs/concepts/strings.md`](strings.md) — the builders and pool that `LogString<TLevel>` uses.
- [`docs/api/strings.md`](../api/strings.md) — `StringBuilder<TChar>` and `StringBuilderPool<TChar>` members.

## Constraints and gotchas

- Logging is off by default. `LogSystem.IsEnabled` starts as `false`, and no message reaches a provider until `Initialize` runs or the field is set. **Verified** (`Brutal.Logging/LogSystem.cs`, `IsEnabled = false`, `samples/Docs/DocsLogging.cs`, printed `IsEnabled=False` before `Initialize`).
- `LogSystem.IsEnabled` is a public mutable field, not a property. A caller can enable logging without a factory. **Verified** (`Brutal.Logging/LogSystem.cs`, `public static bool IsEnabled`, `samples/Docs/DocsLogging.cs`, sets it directly).
- A category with no logger throws `LogNotInitializedException` only after the global and category switches pass. With global logging off, the same call returns silently. **Verified** (`Brutal.Logging/LogCategory.cs`, `Log` checks `LoggingEnabled` before `Logger is null`, `samples/Docs/DocsLogging.cs`, the exception check runs with the switch on).
- `LogCategory.IsEnabled` returns false when `Logger` is null, even if both switches are on, so querying it can disagree with the throw that a log call produces. **Verified** (`Brutal.Logging/LogCategory.cs`, `IsEnabled` uses `Logger?.IsEnabled(level) == true`, `Log` throws separately).
- The provider's minimum level filters twice. `LogString<TLevel>` asks `IsEnabled` before interpolating, and `Log` asks `Logger.IsEnabled(logLevel)` before forwarding. A level below the filter never reaches the provider. **Verified** (`Brutal.Logging/LogString.cs`, constructor, `Brutal.Logging/LogCategory.cs`, `Log`, `samples/Docs/DocsLogging.cs`, three of six entries at `Warning`).
- `AppendCallerInfo` changes the forwarded message to a four-placeholder template. The structured fields are `Message`, `SourceMemberName`, `SourceFilePath`, and `SourceLineNumber`. A provider that formats the state sees one string with the member and `file:line` appended. **Verified** (`Brutal.Logging/LogCategory.cs`, the caller-info branch, `samples/Docs/DocsLogging.cs`, printed `with caller info <Main>$ (in ...DocsLogging.cs:<line>)`).
- `Error(Exception)` and `Critical(Exception)` ignore `AppendCallerInfo` and always append caller info. The exception text is interpolated into the message, not passed as the `ILogger` exception argument. **Verified** (`Brutal.Logging/LogCategory.cs`, both overloads pass `appendCallerInfo: true` and call `Log<TLevel>`, `samples/Docs/DocsLogging.cs`, the exception entry carries caller info with the flag false).
- The level methods are `Trace`, `Debug`, `Info`, `Warning`, `Error`, and `Critical`. There is no `Information` method. The struct `Information` backs `Info`. **Verified** (`Brutal.Logging/LogCategory.cs`, `Info`, `Brutal.Logging/LogString.cs`, `Information`).
- `Dynamic.Level` throws `InvalidOperationException`. Only `Log(LogLevel, ...)` uses `LogString<Dynamic>`, and only through the five-argument handler constructor that stores the requested level. **Verified** (`Brutal.Logging/LogString.cs`, `Dynamic.Level`, `Brutal.Logging/LogCategory.cs`, `Log`, `samples/Docs/DocsLogging.cs`, `default(Dynamic).Level` and the four-argument handler constructor both threw, and the five-argument constructor honoured the requested level).
- Passing a `string` or `ReadOnlySpan<char>` variable uses the implicit conversion instead of the interpolated-string handler. The text is already materialized, so a suppressed call still pays for the argument. The `Log` guards still stop it from reaching the provider. **Verified** (`Brutal.Logging/LogString.cs`, the two `op_Implicit` members, `Brutal.Logging/LogCategory.cs`, `Log`, `samples/Docs/DocsLogging.cs`, a span argument logged `span pass-through` when enabled and reached no provider while suppressed).
- With a span pass-through, `ToStringAndClear` returns null and `Log` calls `message.Span.ToString()` only after the guards. Suppressed span logs therefore allocate nothing. **Verified** (`Brutal.Logging/LogString.cs`, `Span` and `ToStringAndClear`, `Brutal.Logging/LogCategory.cs`, the `??=` line, `samples/Docs/DocsLogging.cs`, `suppressed span allocation: 0 bytes`).
- `LogString<TLevel>.AppendFormatted` accepts a format string only for the generic and `string` overloads. The `ReadOnlySpan<byte>` and `ReadOnlySpan<char>` overloads silently ignore the format and apply only alignment. **Verified** (`Brutal.Logging/LogString.cs`, the four `AppendFormatted` overloads).
- The category registry is a static `Dictionary<string, LogCategory>` with no removal or clear member. Every name ever created stays for the life of the process. **Verified** (`Brutal.Logging/LogCategory.cs`, `Categories`, no other member touches it).
- Category creation and initialization are not synchronized. `Make` checks and then adds without a lock, and `Initialize` enumerates the dictionary while assigning loggers. Concurrent creation or concurrent creation and initialization is not safe. **Verified** (`Brutal.Logging/LogCategory.cs`, `Make`, `Brutal.Logging/LogSystem.cs`, `Initialize`, no lock in either file).
- `Initialize` replaces the factory without disposing the previous one, and the class has no shutdown or flush method. Each call leaves the earlier factory and its providers alive. **Verified** (`Brutal.Logging/LogSystem.cs`, `Factory` is overwritten, there is no `Dispose` call and no other member).
- `DefaultCategory.Log` is created by the type initializer of `DefaultCategory`. If that type is first touched after `Initialize`, the category is created with a logger. If it is touched before, `Initialize` assigns it one later. **Verified** (`Brutal.Logging/DefaultCategory.cs`, `Log = LogCategory.Make("Default")`, `Brutal.Logging/LogSystem.cs`, `Initialize`, `samples/Docs/DocsLogging.cs`, the same category instance logged after `Initialize`).
- `LogString<TLevel>` carries `[EditorBrowsable(EditorBrowsableState.Never)]`, as does every type in `Brutal.Logging.Internal`. The compiler uses them, and the API page documents them because they are public. **Verified** (`Brutal.Logging/LogString.cs`, the attributes).

## Minimal example

```csharp
var capture = new CaptureProvider();
LogSystem.Initialize(builder =>
{
    builder.SetMinimumLevel(LogLevel.Trace);
    builder.AddProvider(capture);
});

var named = LogCategory.Make("Sample.Named");
named.Debug($"debug {2}");
named.Error(new InvalidOperationException("kaboom"));
```

The full sample also checks default state, the pre-initialization exception, `Make`/`Get`/`TryGet`, level filtering at `Warning` and `Trace`, the dynamic level overload, the default category, both switches, the handler's suppression state, zero-byte suppressed calls, span pass-through, caller info, and the exception overloads: [`samples/Docs/DocsLogging.cs`](../../samples/Docs/DocsLogging.cs). **Verified** (built with `dotnet build samples/Docs/DocsLogging.cs`, ran with `dotnet run samples/Docs/DocsLogging.cs`, printed `all logging checks passed`, exit code 0).

## Inferences

None.

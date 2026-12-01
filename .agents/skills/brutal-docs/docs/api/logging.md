# Brutal.Logging API

**Namespace:** `Brutal.Logging`, `Brutal.Logging.Internal`
**Library:** `Brutal.Logging`
**Package version:** `2026.10.3` (sample only)

**Package differences:** Pinned `Ahwoo.Brutal.Logging@2026.10.3`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Logging@2026.10.3`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

All four source files are hand-written. The public surface is 14 types: five in `Brutal.Logging` and nine in `Brutal.Logging.Internal`. The nine internal-namespace types carry `[EditorBrowsable(EditorBrowsableState.Never)]` and exist for the compiler and for the level methods. **Verified** (`Brutal.Logging/LogString.cs`, the attributes, reflection over `Brutal.Logging.dll` in `Ahwoo.Brutal.Logging` 2026.10.2 listed exactly the 14 types in the index below).

## Hand-written types

### Namespace `Brutal.Logging`

#### `DefaultCategory`
```csharp
public static class DefaultCategory
{
    public static readonly LogCategory Log;
}
```
- **Parameters:** none.
- **Returns:** `Log` is a `LogCategory` named `"Default"`, created by `LogCategory.Make`.
- **Behavior:** the field is initialized by the type initializer. `Make` is idempotent, so `DefaultCategory.Log` is the same instance that `LogCategory.Get("Default")` returns.
- **Threading or ordering:** the type initializer creates the category, and `LogCategory.Make` is not synchronized. The category object is mutable, so the field being `readonly` does not freeze `IsCategoryEnabled`, `AppendCallerInfo`, or `Logger`.
- **Verified** (`Brutal.Logging/DefaultCategory.cs`, `DefaultCategory.Log`, `samples/Docs/DocsLogging.cs`, printed `Default.Name="Default"` and captured the entry under category `Default`).

#### `LogCategory`
```csharp
public sealed class LogCategory
{
    public static LogCategory Get(string categoryName);
    public static bool TryGet(string categoryName, [MaybeNullWhen(false)] out LogCategory category);
    public static LogCategory Make(string categoryName);

    public string Name { get; }
    public bool IsCategoryEnabled;
    public bool AppendCallerInfo;
    public ILogger? Logger { get; internal set; }

    public bool IsEnabled(LogLevel level);

    public void Log(
        LogLevel logLevel,
        [InterpolatedStringHandlerArgument("", nameof(logLevel))] LogString<Dynamic> message = default,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );

    public void Trace(
        [InterpolatedStringHandlerArgument("")] LogString<Trace> message = default,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );

    public void Debug(
        [InterpolatedStringHandlerArgument("")] LogString<Debug> message = default,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );

    public void Info(
        [InterpolatedStringHandlerArgument("")] LogString<Information> message = default,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );

    public void Warning(
        [InterpolatedStringHandlerArgument("")] LogString<Warning> message = default,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );

    public void Error(
        [InterpolatedStringHandlerArgument("")] LogString<Error> message = default,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );

    public void Critical(
        [InterpolatedStringHandlerArgument("")] LogString<Critical> message = default,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );

    public void Error(
        Exception exception,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );

    public void Critical(
        Exception exception,
        [CallerMemberName] string sourceMemberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0
    );
}
```
- **Parameters:** `categoryName` is the registry key and `Name`. `level` is a `Microsoft.Extensions.Logging.LogLevel`. `logLevel` is the level for the dynamic overload. `message` is filled by the compiler from an interpolated string. A `string` or `ReadOnlySpan<char>` argument converts implicitly instead. `exception` is formatted with `$"{exception}"` into an `Error` or `Critical` message. The caller-info parameters are filled by the compiler and need not be passed.
- **Returns:** `Get`, `Make`, and `TryGet` return the registered `LogCategory`. `IsEnabled` returns true only when `LogSystem.IsEnabled`, `IsCategoryEnabled`, and `Logger.IsEnabled(level)` are all true. Log methods return `void`.
- **Behavior:** `Make` returns the existing instance for a name, or constructs a private category with `Logger = LogSystem.Factory?.CreateLogger(categoryName)` and registers it. `Get` uses the dictionary indexer. `Log` drains the handler, returns when global or category logging is off, throws `LogNotInitializedException` when the logger is null, and forwards only when `Logger.IsEnabled(logLevel)` is true. It rechecks both switches, so a handler built while a switch was on is discarded when the switch flips before the call. When caller info applies, it logs the template `"{Message} {SourceMemberName} (in {SourceFilePath}:{SourceLineNumber})"`. Otherwise it logs the message alone. `Error(Exception)` and `Critical(Exception)` force caller info on. `Info` logs at `Information`. There is no `Information` method.
- **Threading or ordering:** the registry is a plain `Dictionary<string, LogCategory>` and `Make` is check-then-add, so concurrent creation or creation during `Initialize` is not safe. The class performs no locking. State fields are mutable and are read without synchronization.
- **Exceptions:** `Get` throws `KeyNotFoundException` for an unknown name. `Log` and the six level methods throw `LogNotInitializedException` when the global and category switches are on and `Logger` is null. `LogString<Dynamic>` construction through the four-argument handler constructor throws `InvalidOperationException` from `Dynamic.Level`.
- **Verified** (`Brutal.Logging/LogCategory.cs`, the members above, reflection over `Brutal.Logging.dll` 2026.10.2 listed the same public members, `samples/Docs/DocsLogging.cs`, exercised `Get`, `TryGet`, `Make`, `IsEnabled`, all six levels, the dynamic overload, both switches, a stale handler built while enabled, caller info, and the exception overloads).

#### `LogException`
```csharp
public class LogException(string message) : Exception(message);
```
- **Parameters:** `message` is forwarded to `Exception(string)`.
- **Returns:** nothing.
- **Behavior:** base class for logging exceptions. The primary constructor is the only declared member.
- **Verified** (`Brutal.Logging/LogSystem.cs`, `LogException`, `samples/Docs/DocsLogging.cs`, `ex is LogException` succeeded for `LogNotInitializedException`).

#### `LogNotInitializedException`
```csharp
public class LogNotInitializedException()
    : LogException("Log not initialized. Call Log.Initialize before using the logging system.");
```
- **Parameters:** none.
- **Returns:** nothing.
- **Behavior:** the message is fixed by the declaration. `LogCategory.Log` throws it when `LogSystem.IsEnabled` and `IsCategoryEnabled` are both true and `Logger` is null. A call made while global logging is disabled returns before the null check, so it does not throw.
- **Exceptions:** the type is the exception.
- **Verified** (`Brutal.Logging/LogSystem.cs`, `LogNotInitializedException`, `Brutal.Logging/LogCategory.cs`, `Log`, `samples/Docs/DocsLogging.cs`, caught it after setting `LogSystem.IsEnabled = true` without `Initialize` and printed the message).

#### `LogSystem`
```csharp
public static class LogSystem
{
    public static bool IsEnabled;
    public static void Initialize(Action<ILoggingBuilder> builder);
}
```
- **Parameters:** `builder` configures the `ILoggingBuilder` passed to `LoggerFactory.Create`. Providers, minimum levels, and filters are supplied through it.
- **Returns:** `Initialize` returns `void`.
- **Behavior:** `Initialize` sets `IsEnabled = true`, creates the factory, and assigns `Factory.CreateLogger(categoryName)` to every category already registered in `LogCategory.Categories`. Categories created after the call take a logger from the same factory. `IsEnabled` starts as `false`. Setting it to `false` suppresses every category without consulting a logger.
- **Threading or ordering:** `Initialize` is not synchronized against `LogCategory.Make` or against log calls. The previous factory is overwritten without being disposed, and the class has no shutdown or flush member.
- **Exceptions:** none are declared or thrown by `Initialize` itself. `LoggerFactory.Create` and the builder callback can throw their own exceptions.
- **Verified** (`Brutal.Logging/LogSystem.cs`, `LogSystem`, `samples/Docs/DocsLogging.cs`, printed `IsEnabled=False` before the call, `IsEnabled=True` after it, and `Early.LoggerIsNull=False` for a category created earlier).

### Namespace `Brutal.Logging.Internal`

#### `Critical`
```csharp
public readonly struct Critical : ILogLevel
{
    public LogLevel Level => LogLevel.Critical;
}
```
- **Returns:** `LogLevel.Critical`.
- **Behavior:** the `TLevel` argument of `LogString<Critical>`, used by `LogCategory.Critical`. Carries `[EditorBrowsable(EditorBrowsableState.Never)]`.
- **Verified** (`Brutal.Logging/LogString.cs`, `Critical`, `samples/Docs/DocsLogging.cs`, captured a `Critical` entry).

#### `Debug`
```csharp
public readonly struct Debug : ILogLevel
{
    public LogLevel Level => LogLevel.Debug;
}
```
- **Returns:** `LogLevel.Debug`.
- **Behavior:** the `TLevel` argument of `LogString<Debug>`, used by `LogCategory.Debug`. Carries `[EditorBrowsable(EditorBrowsableState.Never)]`.
- **Verified** (`Brutal.Logging/LogString.cs`, `Debug`, `samples/Docs/DocsLogging.cs`, captured a `Debug` entry).

#### `Dynamic`
```csharp
public readonly struct Dynamic : ILogLevel
{
    public LogLevel Level =>
        throw new InvalidOperationException(
            "LogString<Dynamic> must receive its LogLevel via the 5-param ctor; never call default(Dynamic).Level."
        );
}
```
- **Returns:** `Level` always throws.
- **Behavior:** the `TLevel` argument of `LogString<Dynamic>`, used by `LogCategory.Log(LogLevel, ...)`. The requested level travels through the five-argument `LogString` constructor, which takes a `LogLevel` instead of reading `default(TLevel).Level`. Constructing a handler for any other level member with the four-argument constructor reads `Level`. Carries `[EditorBrowsable(EditorBrowsableState.Never)]`.
- **Exceptions:** `InvalidOperationException` with the message `LogString<Dynamic> must receive its LogLevel via the 5-param ctor; never call default(Dynamic).Level.`
- **Verified** (`Brutal.Logging/LogString.cs`, `Dynamic.Level`, `Brutal.Logging/LogCategory.cs`, `Log`, `samples/Docs/DocsLogging.cs`, the dynamic overload logged `Information` and reached the provider, `default(Dynamic).Level` threw `InvalidOperationException`, and the five-argument handler constructor returned the requested level and its filter result).

#### `Error`
```csharp
public readonly struct Error : ILogLevel
{
    public LogLevel Level => LogLevel.Error;
}
```
- **Returns:** `LogLevel.Error`.
- **Behavior:** the `TLevel` argument of `LogString<Error>`, used by `LogCategory.Error`. Carries `[EditorBrowsable(EditorBrowsableState.Never)]`.
- **Verified** (`Brutal.Logging/LogString.cs`, `Error`, `samples/Docs/DocsLogging.cs`, captured `Error` entries from both the level method and the exception overload).

#### `ILogLevel`
```csharp
public interface ILogLevel
{
    public LogLevel Level { get; }
}
```
- **Parameters:** none.
- **Returns:** `Level` is the `Microsoft.Extensions.Logging.LogLevel` represented by the implementing struct.
- **Behavior:** marker plus level accessor for `LogString<TLevel>`. The interface declares only the `Level` property. Each level struct returns the matching `LogLevel`, and `Dynamic` throws instead.
- **Verified** (`Brutal.Logging/LogString.cs`, `ILogLevel`).

#### `Information`
```csharp
public readonly struct Information : ILogLevel
{
    public LogLevel Level => LogLevel.Information;
}
```
- **Returns:** `LogLevel.Information`.
- **Behavior:** the `TLevel` argument of `LogString<Information>`, used by `LogCategory.Info`. It does not name a method. Carries `[EditorBrowsable(EditorBrowsableState.Never)]`.
- **Verified** (`Brutal.Logging/LogString.cs`, `Information`, `Brutal.Logging/LogCategory.cs`, `Info`, `samples/Docs/DocsLogging.cs`, captured an `Information` entry).

#### `LogString<TLevel>`
```csharp
[InterpolatedStringHandler]
[EditorBrowsable(EditorBrowsableState.Never)]
public readonly ref struct LogString<TLevel>
    where TLevel : unmanaged, ILogLevel
{
    public LogString(int literalLength, int formattedCount, LogCategory category, LogLevel logLevel, out bool shouldAppend);
    public LogString(int literalLength, int formattedCount, LogCategory category, out bool shouldAppend);

    public void AppendLiteral(string value);
    public void AppendFormatted<T>(T value, int alignment = 0, string? format = null);
    public void AppendFormatted(ReadOnlySpan<byte> value, int alignment = 0, string? format = null);
    public void AppendFormatted(ReadOnlySpan<char> value, int alignment = 0, string? format = null);
    public void AppendFormatted(string? value, int alignment = 0, string? format = null);

    public static implicit operator LogString<TLevel>(string message);
    public static implicit operator LogString<TLevel>(ReadOnlySpan<char> message);
}
```
- **Parameters:** `literalLength` and `formattedCount` are supplied by the compiler. `category` is the category that owns the call. `logLevel` supplies the level for `Dynamic`. The four-argument constructor uses `default(TLevel).Level` instead. `shouldAppend` is set from `category.IsEnabled(logLevel)`. The append members receive compiler-supplied values.
- **Returns:** `shouldAppend` is false when the call should be suppressed. The implicit conversions wrap an already-built `string` or `ReadOnlySpan<char>`.
- **Behavior:** the handler rents `StringBuilderPool<char>.Shared` only when `shouldAppend` is true. Every `Append` member is a null-conditional call on that builder, so a suppressed interpolation evaluates no argument and writes nothing. A suppressed construction rents no builder, so it allocates no memory. A converted `string` or span bypasses the builder and is stored as-is. It is already materialized. Suppression of a converted value happens later in `LogCategory.Log`.
- **Threading or ordering:** the value is a `ref struct` and lives for the duration of the call. The rented builder is returned in `ToStringAndClear`, which `Log` calls once. The type carries `[InterpolatedStringHandler]` and `[EditorBrowsable(EditorBrowsableState.Never)]`, so the compiler emits it at interpolated-string call sites.
- **Exceptions:** reading `default(TLevel).Level` when `TLevel` is `Dynamic` throws `InvalidOperationException`, so the four-argument constructor throws for `Dynamic` and the five-argument constructor is the only usable path. The append members forward to `StringBuilder<char>` and can surface the exceptions that type raises for an invalid value, format, or capacity.
- **Verified** (`Brutal.Logging/LogString.cs`, the members above, reflection over `Brutal.Logging.dll` 2026.10.2 listed the same constructors and methods, `samples/Docs/DocsLogging.cs`, the disabled-category and global-switch checks evaluated no interpolated argument, both suppressed calls printed `0 bytes`, the disabled category reported `shouldAppend == false`, a span argument logged `span pass-through` when enabled, and the four-argument constructor threw for `Dynamic`).

#### `Trace`
```csharp
public readonly struct Trace : ILogLevel
{
    public LogLevel Level => LogLevel.Trace;
}
```
- **Returns:** `LogLevel.Trace`.
- **Behavior:** the `TLevel` argument of `LogString<Trace>`, used by `LogCategory.Trace`. Carries `[EditorBrowsable(EditorBrowsableState.Never)]`.
- **Verified** (`Brutal.Logging/LogString.cs`, `Trace`, `samples/Docs/DocsLogging.cs`, captured a `Trace` entry at minimum level `Trace`).

#### `Warning`
```csharp
public readonly struct Warning : ILogLevel
{
    public LogLevel Level => LogLevel.Warning;
}
```
- **Returns:** `LogLevel.Warning`.
- **Behavior:** the `TLevel` argument of `LogString<Warning>`, used by `LogCategory.Warning`. Carries `[EditorBrowsable(EditorBrowsableState.Never)]`.
- **Verified** (`Brutal.Logging/LogString.cs`, `Warning`, `samples/Docs/DocsLogging.cs`, the first entry that passed the `Warning` minimum).

## Generated bindings

None. All four source files are hand-written. **Verified** (`Brutal.Logging/DefaultCategory.cs`, `LogCategory.cs`, `LogString.cs`, `LogSystem.cs`).

## Skipped public types

| Type | Reason |
| --- | --- |
| None | All 14 public types are documented above. |

## Full type index

The library is hand-written, so the index is inlined rather than generated into `docs/api/logging.index.md`. **Verified** (source tree, reflection over `Ahwoo.Brutal.Logging` 2026.10.2 listed the same 14 types).

| Type | Arity | Kind | Namespace | File |
| --- | --- | --- | --- | --- |
| `DefaultCategory` | 0 | class | `Brutal.Logging` | `Brutal.Logging/DefaultCategory.cs` |
| `LogCategory` | 0 | class | `Brutal.Logging` | `Brutal.Logging/LogCategory.cs` |
| `LogException` | 0 | class | `Brutal.Logging` | `Brutal.Logging/LogSystem.cs` |
| `LogNotInitializedException` | 0 | class | `Brutal.Logging` | `Brutal.Logging/LogSystem.cs` |
| `LogSystem` | 0 | class | `Brutal.Logging` | `Brutal.Logging/LogSystem.cs` |
| `ILogLevel` | 0 | interface | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |
| `Trace` | 0 | struct | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |
| `Debug` | 0 | struct | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |
| `Information` | 0 | struct | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |
| `Warning` | 0 | struct | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |
| `Error` | 0 | struct | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |
| `Critical` | 0 | struct | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |
| `Dynamic` | 0 | struct | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |
| `LogString<TLevel>` | 1 | struct | `Brutal.Logging.Internal` | `Brutal.Logging/LogString.cs` |

The library declares no enums. `LogLevel` comes from `Microsoft.Extensions.Logging`, so there is no enum appendix. **Verified** (the four source files, the reflection list above contains no enum).

## Inferences

None.

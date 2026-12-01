# Brutal.Concurrency API

**Namespace:** `Brutal.Concurrency.Jobs`, `Brutal.Concurrency.Statistics`
**Library:** `Brutal.Concurrency`
**Package version:** `2026.10.2` (sample only). Version match with this checkout: Unknown. The repository contains no version field, changelog or release note. **Verified** (repository root listing, no `*version*` or `CHANGELOG*` file found).

**Package differences:** Pinned `Ahwoo.Brutal.Concurrency@2026.10.2`: none found.

Results quoted from running `samples/Docs/DocsConcurrency.cs` are verified against `Ahwoo.Brutal.Concurrency@2026.10.2`, not against this checkout.

All public types in this library are hand-written. **Verified** (`Brutal.Concurrency/` contains eight `.cs` files, none named `*.gen.cs`, and no `Generated/` folder). Declarations below are copied from source with method bodies omitted. Types appear in alphabetical order.

## Hand-written types

### Namespace `Brutal.Concurrency.Jobs`

#### `ExecutionResult`

```csharp
public enum ExecutionResult
{
    Success, // All jobs ran and completed
    NoJobs, // No jobs were queued when ExecuteJobs was called
    Aborted, // Jobs were aborted before completion
}
```

- **Behavior:** the result a `JobRunner` passes to its completion callback. `Success` means every queued job ran to the end. `NoJobs` is reported by `ExecuteJobs` when the queue is empty. `Aborted` is reported when the runner observes `JobState.Abort` before running another job.
- **Verified** (`Brutal.Concurrency/Jobs/JobState.cs`, `ExecutionResult`, `Brutal.Concurrency/Jobs/JobRunner.cs`, `JobRunner.ExecuteJobs`, `JobRunner.DoWork`, `samples/Docs/DocsConcurrency.cs` printed `Aborted` and `NoJobs`).

#### `IJob`

```csharp
public interface IJob
{
    void Run();
}
```

- **Parameters:** none.
- **Returns:** nothing.
- **Behavior:** `JobRunner.DoWork` calls `Run()` once per queued job. The interface has no cancellation, priority, result or progress members.
- **Threading or ordering:** each runner calls `Run()` serially, in queue order, on one thread.
- **Exceptions:** the runner does not catch exceptions thrown by `Run()`. See the `JobRunner` notes below.
- **Verified** (`Brutal.Concurrency/Jobs/IJob.cs`, `IJob.Run`, `Brutal.Concurrency/Jobs/JobRunner.cs`, `JobRunner.DoWork`).

#### `JobRunner`

```csharp
public class JobRunner
{
    public const int DEFAULT_CAPACITY = 1024;
    public const ThreadPriority DEFAULT_THREAD_PRIORITY = ThreadPriority.AboveNormal;

    public JobRunner(
        string name = "",
        ThreadPriority threadPriority = DEFAULT_THREAD_PRIORITY,
        int capacity = DEFAULT_CAPACITY,
        Lock? @lock = null
    );

    public ThreadPriority ThreadPriority { get; set; }
    public string Name { get; set; }
    public JobState State { get; }

    public void Queue(IJob job);
    public ReadOnlySpan<IJob> GetQueuedJobs();
    public void ExecuteJobs(JobCompletedDelegate? onCompleteHandler = null);
    public void RequestAbort();
    public JobRunnerMetrics GetMetrics();
    public JobRunnerMetrics GetMetricsUnsafe();
    public void Wait();
    public void ResetMetrics();
    public void ResetMetricsUnsafe();
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `JobRunner(...)` | `name` defaults to `""`. `threadPriority` defaults to `AboveNormal`. `capacity` defaults to `1024`. `@lock` is an optional `System.Threading.Lock`. | Throws `ArgumentOutOfRangeException` when `capacity < 1`. Allocates `List<IJob>(capacity)`, a `JobRunnerTimer`, a zeroed `JobRunnerMetrics` and a `Lock` when `@lock` is null. The list can still grow past `capacity`. **Verified** (`JobRunner.cs`, `JobRunner` constructor) |
| `DEFAULT_CAPACITY`, `DEFAULT_THREAD_PRIORITY` | Constants. | `1024` and `ThreadPriority.AboveNormal`. **Verified** (`JobRunner.cs`, `DEFAULT_CAPACITY`, `DEFAULT_THREAD_PRIORITY`) |
| `Name` | `string`, readable and writable. | User-defined. Not synchronized. `JobScheduler` sets it to the scheduler's debug name plus the runner index. **Verified** (`JobRunner.cs`, `Name`, `JobScheduler.cs`, `JobScheduler` constructor) |
| `ThreadPriority` | `ThreadPriority`, readable and writable. | Applied to the working thread inside `DoWork` on the next execution. A runner created with `ThreadPriority.BelowNormal` produced `BelowNormal` inside `Run()`. The thread pool restores the default priority after the work item, so the value does not stay on the thread. Not synchronized. **Verified** (`JobRunner.cs`, `ThreadPriority`, `JobRunner.DoWork`, `samples/Docs/DocsConcurrency.cs` printed `Configured priority BelowNormal, observed in Run(): BelowNormal` and `Worker thread priority after Wait: Normal`) |
| `State` | Returns `JobState`. | Reads the internal `int` state with `Volatile.Read`. **Verified** (`JobRunner.cs`, `State`, `ReadStateSynchronised`) |
| `Queue(IJob job)` | `job` is stored as given. Returns `void`. | Takes `_lock`. Throws `InvalidOperationException("JobRunner is not idle")` unless the state is `Idle`. Appends to the internal list. Does not check `job` for null. **Verified** (`JobRunner.cs`, `JobRunner.Queue`, `samples/Docs/DocsConcurrency.cs` printed that message for a queue attempt during an execution) |
| `GetQueuedJobs()` | Returns `ReadOnlySpan<IJob>`. | Takes `_lock`. Throws `InvalidOperationException` unless the state is `Idle`. Returns a view over the internal list through `CollectionsMarshal.AsSpan`, so later queuing or execution invalidates the span. **Verified** (`JobRunner.cs`, `JobRunner.GetQueuedJobs`) |
| `ExecuteJobs(JobCompletedDelegate? onCompleteHandler = null)` | Optional completion callback. Returns `void`. | Takes `_lock` and moves `Idle` to `Scheduled`. Throws `InvalidOperationException` naming the expected and actual state when the runner is not idle. With an empty queue it writes `Idle`, calls the handler with `NoJobs` and `0`, and returns. Otherwise it starts the timer, stores the handler and posts one work item to the thread pool, then returns while the work runs. **Verified** (`JobRunner.cs`, `JobRunner.ExecuteJobs`, `CheckedTransitionState`, `samples/Docs/DocsConcurrency.cs` printed `state left Idle immediately after ExecuteJobs: Scheduled`) |
| `RequestAbort()` | Returns `void`. | Loops on `Interlocked.CompareExchange` until the state is `Abort`. Does nothing when the state is `Idle` or already `Abort`. **Verified** (`JobRunner.cs`, `JobRunner.RequestAbort`) |
| `GetMetrics()` | Returns `JobRunnerMetrics`. | Takes `_lock` and returns a copy of the stored struct. **Verified** (`JobRunner.cs`, `JobRunner.GetMetrics`) |
| `GetMetricsUnsafe()` | Returns `JobRunnerMetrics`. | Copies each field separately without a lock. Values can mix runs but each field is a single `double` read. **Verified** (`JobRunner.cs`, `JobRunner.GetMetricsUnsafe`) |
| `Wait()` | Returns `void`. | Spins on the state until it reads `Idle`. Does not yield, sleep or take a lock. **Verified** (`JobRunner.cs`, `JobRunner.Wait`) |
| `ResetMetrics()` | Returns `void`. | Takes `_lock`, resets the timer's sampler and zeroes the three metric fields. **Verified** (`JobRunner.cs`, `JobRunner.ResetMetrics`, `JobRunner.ResetMetricsUnsafe`) |
| `ResetMetricsUnsafe()` | Returns `void`. | The same reset without the lock. **Verified** (`JobRunner.cs`, `JobRunner.ResetMetricsUnsafe`) |

Run behavior, taken from `DoWork`:

- The work item moves `Scheduled` to `Running` with `Interlocked.CompareExchange`, then applies `ThreadPriority` to the thread-pool thread. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`).
- Before each job it reads the state. An `Abort` reading ends the loop with `Aborted` and leaves the remaining jobs unrun. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`).
- The `finally` block stops the timer, clears the queue, invokes the callback and only then writes `Idle`. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`).
- `StopTimerAndUpdateMetrics` always stops the timer, which adds a sample to the runner's sampler. It writes `AverageTickTimeMillis`, `MaxTickTimeMillis` and `LastTickTimeMillis` only when the result is `Success`. **Verified** (`JobRunner.cs`, `StopTimerAndUpdateMetrics`, `JobRunnerTimer.cs`, `JobRunnerTimer.Stop`).
- An exception thrown by a job is not caught. The `finally` block still runs and reports `Success`, then the exception leaves the work item. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`, a probe against package `2026.10.2` printed `callback result=Success`, then an unhandled exception whose stack contains `JobRunner.DoWork`).
- A callback that throws prevents the final state write, so the runner stays non-idle and `Wait()` keeps spinning. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`: the handler call precedes `WriteStateSynchronised(JobState.Idle)`).

#### `JobRunner.JobCompletedDelegate`

```csharp
public delegate void JobCompletedDelegate(
    JobRunner runner,
    ExecutionResult result,
    double lastTickTimeMillis
);
```

- **Parameters:** `runner` is the runner that finished. `result` is the `ExecutionResult`. `lastTickTimeMillis` is the stopped timer reading, and `0` for a `NoJobs` execution.
- **Returns:** nothing.
- **Behavior:** passed to `JobRunner.ExecuteJobs` or set by `JobScheduler` for its own runners. For a non-empty queue it runs on the worker thread inside `DoWork`, before the state returns to `Idle`. For an empty queue it runs synchronously on the thread that called `ExecuteJobs`.
- **Threading or ordering:** one call per execution. A callback passed to `JobScheduler.ExecuteJobs` is the scheduler's private `OnRunnerFinished`.
- **Verified** (`Brutal.Concurrency/Jobs/JobRunner.cs`, `JobCompletedDelegate`, `JobRunner.ExecuteJobs`, `JobRunner.DoWork`, `Brutal.Concurrency/Jobs/JobScheduler.cs`, `JobScheduler.ExecuteJobs`, `OnRunnerFinished`).

#### `JobRunnerMetrics`

```csharp
public struct JobRunnerMetrics
{
    public double AverageTickTimeMillis;
    public double MaxTickTimeMillis;
    public double LastTickTimeMillis;
}
```

- **Fields:** public mutable fields, all `double`, all in milliseconds. There are no methods.
- **Behavior:** `AverageTickTimeMillis` is the average of the runner's last 50 samples. `MaxTickTimeMillis` is the largest sample since the last `ResetMetrics`. `LastTickTimeMillis` is the most recent sample. Samples include aborted runs, while the stored struct is only refreshed on `Success`. **Verified** (`Brutal.Concurrency/Jobs/JobRunnerMetrics.cs`, `JobRunnerMetrics`, `Brutal.Concurrency/Jobs/Sampler.cs`, `Sampler<TNumber>.Add`, `Brutal.Concurrency/Jobs/JobRunner.cs`, `StopTimerAndUpdateMetrics`).
- **Threading or ordering:** the struct is copied by value from `GetMetrics` and `GetMetricsUnsafe`. It carries no synchronization of its own. **Verified** (`JobRunner.cs`, `JobRunner.GetMetrics`, `JobRunner.GetMetricsUnsafe`).

#### `JobScheduler`

```csharp
public class JobScheduler
{
    public JobScheduler(
        uint jobRunnerCount,
        string debugName = "",
        ThreadPriority threadPriority = JobRunner.DEFAULT_THREAD_PRIORITY
    );

    public string Name { get; set; }
    public bool IsExecuting { get; }

    public void Queue(IJob job, int timeCostEstimate);
    public void ExecuteJobs();
    public void AbortJobs(bool waitForCompletion = false);
    public void Wait();

    public void GetMetrics(Span<JobRunnerMetrics> targetMetrics);
    public void GetMetricsUnsafe(Span<JobRunnerMetrics> targetMetrics);
    public ReadOnlySpan<JobRunnerMetrics> GetMetricsUnsafe();
    public double GetMaxLastTickTime();
    public void ResetMetrics();
    public void ResetMetricsUnsafe();
    public void SetThreadPriority(ThreadPriority threadPriority);

    public ReadOnlySpan<JobRunner> GetRunners();
    public ReadOnlySpan<int> GetWorkLoads();
}
```

Member reference:

| Member | Parameters and returns | Behavior and constraints |
| --- | --- | --- |
| `JobScheduler(...)` | `jobRunnerCount` must be greater than zero. `debugName` defaults to `""`. `threadPriority` defaults to `JobRunner.DEFAULT_THREAD_PRIORITY`. | Throws `ArgumentOutOfRangeException` when `jobRunnerCount` is `0`. Creates that many runners, named `{debugName}{index}`, each with `JobRunner.DEFAULT_CAPACITY` and its own lock. Allocates a workload array, a metrics cache and a completion delegate. **Verified** (`JobScheduler.cs`, `JobScheduler` constructor, `samples/Docs/DocsConcurrency.cs` printed `DocsScheduler0` to `DocsScheduler2`) |
| `Name` | `string`, readable and writable. | Set to `debugName` by the constructor. Not synchronized. **Verified** (`JobScheduler.cs`, `JobScheduler` constructor, `Name`) |
| `IsExecuting` | Returns `bool`. | True when any owned runner is not `Idle`, so it is also true during `Abort`. **Verified** (`JobScheduler.cs`, `IsExecuting`, `IsAllRunnersIdle`) |
| `Queue(IJob job, int timeCostEstimate)` | `timeCostEstimate` is added to the chosen runner's workload. Returns `void`. | Throws `InvalidOperationException("Jobs in progress")` when any runner is not idle. Chooses the lowest-indexed runner with the smallest workload, adds the estimate, then calls that runner's `Queue`. The check is not under the scheduler lock. **Verified** (`JobScheduler.cs`, `JobScheduler.Queue`, `LeastBurdenedRunner`, `samples/Docs/DocsConcurrency.cs` printed that message for a queue attempt after `ExecuteJobs`, and printed 3 jobs per runner for 9 jobs) |
| `ExecuteJobs()` | Returns `void`. | Throws `InvalidOperationException("Jobs already in progress.")` when any runner is not idle. Clears the workloads, sets the max last tick time to `0`, then calls `ExecuteJobs` on every runner with the scheduler's completion delegate. Returns while the runners are still working. **Verified** (`JobScheduler.cs`, `JobScheduler.ExecuteJobs`, `ResetWorkloadCosts`, `samples/Docs/DocsConcurrency.cs` had the following `JobScheduler.Queue` rejected and printed `Scheduler idle after Wait: True`) |
| `AbortJobs(bool waitForCompletion = false)` | When `waitForCompletion` is true, blocks until `Wait()` returns. Returns `void`. | Calls `RequestAbort` on every runner. Running jobs are not interrupted. **Verified** (`JobScheduler.cs`, `JobScheduler.AbortJobs`) |
| `Wait()` | Returns `void`. | Calls `Wait()` on each runner in order. Busy-spins in each. **Verified** (`JobScheduler.cs`, `JobScheduler.Wait`) |
| `GetMetrics(Span<JobRunnerMetrics> targetMetrics)` | `targetMetrics` needs at least one entry per runner. | Takes `_lock` and copies the cached metrics for all runners into the span. The cache is written only when a runner finishes with `Success`, so a runner that never succeeded contributes zeros. **Verified** (`JobScheduler.cs`, `JobScheduler.GetMetrics`, `OnRunnerFinished`) |
| `GetMetricsUnsafe(Span<JobRunnerMetrics> targetMetrics)` | Same span input. | Writes `targetMetrics[i]` from `runner.GetMetricsUnsafe()` for each runner, without a lock. A shorter span throws `IndexOutOfRangeException`. **Verified** (`JobScheduler.cs`, `JobScheduler.GetMetricsUnsafe`) |
| `GetMetricsUnsafe()` | Returns `ReadOnlySpan<JobRunnerMetrics>`. | Fills the scheduler's cache from every runner and returns a span over that cache. A later metrics call overwrites the span. **Verified** (`JobScheduler.cs`, `GetMetricsUnsafe()`, `_metricsCache`) |
| `GetMaxLastTickTime()` | Returns `double`. | The largest tick time reported by a successful runner completion since the last `ExecuteJobs`. Reads with `Volatile.Read`. Stays `0` when every runner aborted. **Verified** (`JobScheduler.cs`, `GetMaxLastTickTime`, `OnRunnerFinished`) |
| `ResetMetrics()` | Returns `void`. | Takes `_lock`, calls `ResetMetrics` on each runner and clears the cache. Does not change the max last tick time. **Verified** (`JobScheduler.cs`, `JobScheduler.ResetMetrics`) |
| `ResetMetricsUnsafe()` | Returns `void`. | Calls `ResetMetricsUnsafe` on each runner and clears the cache, without a lock. **Verified** (`JobScheduler.cs`, `JobScheduler.ResetMetricsUnsafe`) |
| `SetThreadPriority(ThreadPriority threadPriority)` | Returns `void`. | Assigns the priority to every owned runner, applied on each runner's next execution. **Verified** (`JobScheduler.cs`, `SetThreadPriority`, `JobRunner.cs`, `JobRunner.DoWork`) |
| `GetRunners()` | Returns `ReadOnlySpan<JobRunner>`. | A view over the internal runner array. **Verified** (`JobScheduler.cs`, `GetRunners`) |
| `GetWorkLoads()` | Returns `ReadOnlySpan<int>`. | A view over the accumulated cost estimates. `ExecuteJobs` clears them before running. **Verified** (`JobScheduler.cs`, `GetWorkLoads`, `ResetWorkloadCosts`) |

Scheduler completion handling, from the private `OnRunnerFinished`:

- The metrics cache entry for the runner is replaced with the runner's current metrics, under the scheduler lock. **Verified** (`JobScheduler.cs`, `OnRunnerFinished`).
- The max last tick time is raised with a compare-exchange loop, and only for `Success` results. **Verified** (`JobScheduler.cs`, `OnRunnerFinished`).

#### `JobState`

```csharp
public enum JobState : int
{
    Idle = 0,
    Scheduled = 1,
    Running = 2,
    Abort = 3,
}
```

- **Behavior:** `Idle` means jobs can be queued or executed. `Scheduled` means execution was requested and the work item has not started. `Running` means the queue is being processed. `Abort` means the runner should not start more jobs.
- **Constraints:** the underlying type is `int` because `JobRunner` stores the state in a `private int _state` field and exchanges it with `Interlocked`. The source remark asks for the field to be checked before the underlying type changes.
- **Verified** (`Brutal.Concurrency/Jobs/JobState.cs`, `JobState`, `Brutal.Concurrency/Jobs/JobRunner.cs`, `_state`, `ReadStateSynchronised`, `CheckedTransitionState`).

### Namespace `Brutal.Concurrency.Statistics`

#### `MovingAverage<TNumber>`

```csharp
public class MovingAverage<TNumber>
    where TNumber : INumber<TNumber>,
        IDivisionOperators<TNumber, TNumber, TNumber>,
        IModulusOperators<TNumber, TNumber, TNumber>
{
    public MovingAverage(uint maxWindowSampleCount);
    public TNumber Update(TNumber sample);
    public void Reset();
    public uint SampleCount { get; }
    public TNumber CurrentAverage { get; }
}
```

- **Parameters:** the constructor takes `maxWindowSampleCount`, a `uint`. It throws `ArgumentOutOfRangeException` when the value is `0`, and allocates a `TNumber[]` of that size. `Update` takes one sample.
- **Returns:** `Update` returns the average after the sample is stored. `CurrentAverage` returns the current average, or `TNumber.Zero` when no samples are stored.
- **Behavior:** `Update` subtracts the value in the oldest slot from a running sum, writes the new sample into that slot, advances the index modulo the window and increments the sample count up to the window size. The division uses `TNumber.CreateTruncating` on the sample count, so integer types truncate the result. `Reset` clears the array, the index, the count and the sum.
- **`SampleCount`:** the number of samples considered, capped at the window size. It is not the total number of samples added.
- **Threading or ordering:** no synchronization. Not safe for concurrent `Update` calls.
- **Verified** (`Brutal.Concurrency/Statistics/MovingAverage.cs`, `MovingAverage<TNumber>`, `Update`, `Reset`, `SampleCount`, `CurrentAverage`, `samples/Docs/DocsConcurrency.cs` printed window and average values for four samples with a window of three).

#### `Sampler<TNumber>`

```csharp
public class Sampler<TNumber>
    where TNumber : INumber<TNumber>,
        IAdditionOperators<TNumber, TNumber, TNumber>,
        ISubtractionOperators<TNumber, TNumber, TNumber>,
        IMinMaxValue<TNumber>,
        INumberBase<TNumber>
{
    public Sampler();
    public void Add(TNumber value);
    public void Reset();
    public TNumber Average { get; private set; }
    public TNumber Max { get; private set; }
    public TNumber Last { get; private set; }
}
```

- **Parameters:** `Add` takes one sample. The constructor takes no arguments.
- **Returns:** none. The three properties expose the result.
- **Behavior:** the constructor sets `Average` to zero, `Max` to `TNumber.MinValue` and `Last` to zero. `Add` sets `Last` to the sample, raises `Max` with `TNumber.Max` and sets `Average` to the result of `MovingAverage<TNumber>.Update`. `Reset` clears the moving average and restores the three initial values.
- **Window:** fixed at 50 samples and not configurable. `Max` is not windowed, so it keeps the largest sample since the last `Reset`.
- **Threading or ordering:** no synchronization of its own. `JobRunnerTimer` calls it from `JobRunner` paths that hold the runner lock, except `JobRunner.ResetMetricsUnsafe`, which does not. **Verified** (`Brutal.Concurrency/Jobs/JobRunner.cs`, `SafeStartTimer`, `StopTimerAndUpdateMetrics`, `ResetMetricsUnsafe`, `Brutal.Concurrency/Statistics/Sampler.cs`, `Sampler<TNumber>`, `Add`, `Reset`, `_movingAverage`, `Brutal.Concurrency/Jobs/JobRunnerTimer.cs`, `JobRunnerTimer.AddSample`, `samples/Docs/DocsConcurrency.cs` printed average `5.000`, max `9.000` and last `1.000` for samples 5, 9 then 1).

## Generated bindings

None. The library has no generated files. **Verified** (`Brutal.Concurrency/` contains eight `.cs` files, none named `*.gen.cs`, and no `Generated/` or `Manual/` folder).

## Skipped public types

None. All nine public types in the two namespaces are documented above.

`JobRunnerTimer` is excluded because it is declared `internal`, so it is not part of the public surface. **Verified** (`Brutal.Concurrency/Jobs/JobRunnerTimer.cs`, `internal class JobRunnerTimer`).

## Full type index

| Type | Namespace | Kind | Source |
| --- | --- | --- | --- |
| [`ExecutionResult`](#executionresult) | `Brutal.Concurrency.Jobs` | enum | `Brutal.Concurrency/Jobs/JobState.cs` |
| [`IJob`](#ijob) | `Brutal.Concurrency.Jobs` | interface | `Brutal.Concurrency/Jobs/IJob.cs` |
| [`JobRunner`](#jobrunner) | `Brutal.Concurrency.Jobs` | class | `Brutal.Concurrency/Jobs/JobRunner.cs` |
| [`JobRunner.JobCompletedDelegate`](#jobrunnerjobcompleteddelegate) | `Brutal.Concurrency.Jobs` | delegate (nested) | `Brutal.Concurrency/Jobs/JobRunner.cs` |
| [`JobRunnerMetrics`](#jobrunnermetrics) | `Brutal.Concurrency.Jobs` | struct | `Brutal.Concurrency/Jobs/JobRunnerMetrics.cs` |
| [`JobScheduler`](#jobscheduler) | `Brutal.Concurrency.Jobs` | class | `Brutal.Concurrency/Jobs/JobScheduler.cs` |
| [`JobState`](#jobstate) | `Brutal.Concurrency.Jobs` | enum | `Brutal.Concurrency/Jobs/JobState.cs` |
| [`MovingAverage<TNumber>`](#movingaveragetnumber) | `Brutal.Concurrency.Statistics` | class | `Brutal.Concurrency/Statistics/MovingAverage.cs` |
| [`Sampler<TNumber>`](#samplertnumber) | `Brutal.Concurrency.Statistics` | class | `Brutal.Concurrency/Statistics/Sampler.cs` |

This is the complete public surface of `Brutal.Concurrency`. The library is hand-written, so it has no generated type index. **Verified** (directory listing of `Brutal.Concurrency/` and the declarations in the eight files).

## Inferences

None.

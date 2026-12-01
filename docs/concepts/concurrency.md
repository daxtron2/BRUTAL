# Concurrency

**Subsystem:** `concurrency`
**Libraries:** `Brutal.Concurrency` (`Brutal.Concurrency.Jobs`, `Brutal.Concurrency.Statistics`)
**Sample:** [`samples/Docs/DocsConcurrency.cs`](../../samples/Docs/DocsConcurrency.cs) pinned to `Ahwoo.Brutal.Concurrency@2026.10.2`

**Package differences:** Pinned `Ahwoo.Brutal.Concurrency@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Concurrency@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

`Brutal.Concurrency` runs units of work on threads taken from the .NET thread pool. A unit of work is any class that implements `IJob` and does its work in `Run()`. **Verified** (`Brutal.Concurrency/Jobs/IJob.cs`, `IJob.Run`).

A `JobRunner` owns one job queue and one thread-pool work item. It runs its queued jobs one after another, in queue order, on one thread. **Verified** (`Brutal.Concurrency/Jobs/JobRunner.cs`, `JobRunner.DoWork`).

A `JobScheduler` owns a fixed set of runners and places each queued job on the runner with the lowest accumulated cost estimate. **Verified** (`Brutal.Concurrency/Jobs/JobScheduler.cs`, `JobScheduler.Queue`, `JobScheduler.LeastBurdenedRunner`).

The library does not create threads. A runner posts one work item to the thread pool and the pool chooses the thread. **Verified** (`Brutal.Concurrency/Jobs/JobRunner.cs`, `JobRunner.ExecuteJobs` calls `ThreadPool.UnsafeQueueUserWorkItem` with an `IThreadPoolWorkItem`).

The library depends only on the base class library. **Verified** (the only `using Brutal.*` directive in `Brutal.Concurrency/**` names `Brutal.Concurrency.Statistics`, in `Brutal.Concurrency/Jobs/JobRunnerTimer.cs`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `IJob` | `Brutal.Concurrency.Jobs` | Unit of work with a single `Run()` method. | **Verified** (`IJob.cs`, `IJob`) |
| `JobRunner` | `Brutal.Concurrency.Jobs` | Queue plus one thread-pool execution at a time. Holds `JobState`, metrics and a completion callback. | **Verified** (`JobRunner.cs`, `JobRunner`) |
| `JobRunner.JobCompletedDelegate` | `Brutal.Concurrency.Jobs` | Callback called with the runner, the `ExecutionResult` and the tick time. | **Verified** (`JobRunner.cs`, `JobCompletedDelegate`) |
| `JobState` | `Brutal.Concurrency.Jobs` | `Idle`, `Scheduled`, `Running`, `Abort`. | **Verified** (`JobState.cs`, `JobState`) |
| `ExecutionResult` | `Brutal.Concurrency.Jobs` | `Success`, `NoJobs`, `Aborted`. | **Verified** (`JobState.cs`, `ExecutionResult`) |
| `JobScheduler` | `Brutal.Concurrency.Jobs` | Owns several runners and distributes jobs by cost estimate. | **Verified** (`JobScheduler.cs`, `JobScheduler`) |
| `JobRunnerMetrics` | `Brutal.Concurrency.Jobs` | Three tick times in milliseconds: average, max and last. | **Verified** (`JobRunnerMetrics.cs`, `JobRunnerMetrics`) |
| `MovingAverage<TNumber>` | `Brutal.Concurrency.Statistics` | Fixed-window moving average over numeric samples. | **Verified** (`MovingAverage.cs`, `MovingAverage<TNumber>`) |
| `Sampler<TNumber>` | `Brutal.Concurrency.Statistics` | Average, max and last sample, backed by a 50-sample `MovingAverage<TNumber>`. | **Verified** (`Sampler.cs`, `Sampler<TNumber>`, `_movingAverage`) |

## Lifecycle

1. Create a scheduler with a runner count and a debug name. Runner names are the debug name followed by the runner index. **Verified** (`JobScheduler.cs`, `JobScheduler` constructor, `samples/Docs/DocsConcurrency.cs` printed `DocsScheduler0`, `DocsScheduler1`, `DocsScheduler2`).
2. Queue jobs. `JobScheduler.Queue` takes a cost estimate and adds it to the chosen runner's workload. **Verified** (`JobScheduler.cs`, `JobScheduler.Queue`).
3. Call `ExecuteJobs()`. The scheduler zeroes the workload counters, zeroes its max last tick time, then calls `ExecuteJobs` on every runner. **Verified** (`JobScheduler.cs`, `JobScheduler.ExecuteJobs`, `ResetWorkloadCosts`).
4. Each runner moves from `Idle` to `Scheduled`, starts its timer and posts one work item to the thread pool. **Verified** (`JobRunner.cs`, `JobRunner.ExecuteJobs`, `SafeStartTimer`).
5. The work item sets the runner state to `Running`, applies `ThreadPriority` to the current thread, then calls `Run()` on each queued job in order. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`).
6. Before each job the runner reads its state. If the state is `Abort`, it stops, reports `Aborted` and leaves the remaining jobs unrun. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`).
7. In the `finally` block the runner stops its timer, clears the queue, calls the completion callback and writes `Idle`. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`, `StopTimerAndUpdateMetrics`).
8. `Wait()` spins until the runner reads `Idle`. A callback passed to `ExecuteJobs` has already run when `Wait()` returns, because the state write is the last step. **Verified** (`JobRunner.cs`, `JobRunner.Wait`, `JobRunner.DoWork`, `samples/Docs/DocsConcurrency.cs` read the callback result after `Wait()`).
9. Read metrics with `JobRunner.GetMetrics` or with the scheduler's span overloads. **Verified** (`JobRunner.cs`, `JobRunner.GetMetrics`, `JobScheduler.cs`, `JobScheduler.GetMetrics`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| `JobRunner` to `JobRunnerTimer` to `Sampler<double>` to `MovingAverage<double>` | The internal timer wraps a sampler with a window of 50. A successful execution writes the average, max and last values into `JobRunnerMetrics`. | **Verified** (`Brutal.Concurrency/Jobs/JobRunnerTimer.cs`, `JobRunnerTimer.Stop`, `AverageMillis`, `Sampler.cs`, `_movingAverage`, `JobRunner.cs`, `StopTimerAndUpdateMetrics`) |
| `JobRunner` to `JobScheduler` | The scheduler's completion delegate replaces the cache entry for that runner, under the scheduler lock, and only when the result is `Success`. | **Verified** (`JobScheduler.cs`, `JobScheduler.OnRunnerFinished`, `_metricsCache`) |
| `JobRunner` to `JobScheduler` | The same callback raises the max last tick time with a compare-exchange loop. The value is the largest tick among successful completions since the last `ExecuteJobs`. | **Verified** (`JobScheduler.cs`, `JobScheduler.OnRunnerFinished`, `JobScheduler.GetMaxLastTickTime`) |
| `JobScheduler` to `JobRunner` | `Queue`, `ExecuteJobs`, `AbortJobs`, `Wait`, `SetThreadPriority` and the metrics resets are delegated to every owned runner. | **Verified** (`JobScheduler.cs`, `JobScheduler.Queue`, `JobScheduler.ExecuteJobs`, `JobScheduler.AbortJobs`, `JobScheduler.Wait`, `JobScheduler.SetThreadPriority`, `JobScheduler.ResetMetrics`) |
| `MovingAverage<TNumber>` and `Sampler<TNumber>` to nothing | Both types are standalone and do not depend on the job types. | **Verified** (`MovingAverage.cs`, `Sampler.cs`, `samples/Docs/DocsConcurrency.cs` uses both directly) |

## Constraints and gotchas

- `Wait()` busy-spins with an empty loop. It does not yield, sleep or take a lock, so the calling thread stays runnable for the whole wait. **Verified** (`JobRunner.cs`, `JobRunner.Wait`, `JobScheduler.cs`, `JobScheduler.Wait`).
- A runner accepts jobs only while it is `Idle`. `JobRunner.Queue` throws `InvalidOperationException("JobRunner is not idle")` otherwise. **Verified** (`JobRunner.cs`, `JobRunner.Queue`, `samples/Docs/DocsConcurrency.cs` printed that message).
- `JobRunner.ExecuteJobs` returns after it posts the work item, with the state already `Scheduled` or `Running`. A `Queue` call at that point is rejected. **Verified** (`JobRunner.cs`, `JobRunner.ExecuteJobs`, `samples/Docs/DocsConcurrency.cs` printed `state left Idle immediately after ExecuteJobs: Scheduled` and the rejection).
- `JobScheduler.ExecuteJobs` returns while the owned runners work. A `JobScheduler.Queue` call at that point throws `InvalidOperationException("Jobs in progress")`. **Verified** (`JobScheduler.cs`, `JobScheduler.Queue`, `samples/Docs/DocsConcurrency.cs` printed that message).
- One runner runs jobs strictly in queue order on one thread. Parallelism comes from the number of runners, not from one runner. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`, `samples/Docs/DocsConcurrency.cs` printed one thread id per runner).
- `RequestAbort` does not stop a job that is already inside `Run()`. It only prevents jobs that have not started. **Verified** (`JobRunner.cs`, `JobRunner.RequestAbort`, `JobRunner.DoWork`).
- An aborted or empty execution does not update `JobRunnerMetrics`. The fields keep the last successful values. **Verified** (`JobRunner.cs`, `StopTimerAndUpdateMetrics`, a probe against package `2026.10.2` read zeros after an abort).
- The aborted execution's tick time still enters the runner's private sampler. The next successful execution reports an average and a max that include it. **Verified** (`JobRunner.cs`, `StopTimerAndUpdateMetrics` calls `_timer.Stop()` before the result check, `JobRunnerTimer.cs`, `JobRunnerTimer.Stop` always adds a sample, a probe against package `2026.10.2` reported `average 34.643` from an aborted tick of `69.185` and a successful tick of `0.100`).
- `JobRunnerMetrics.AverageTickTimeMillis` is the moving average of the last 50 samples. `MaxTickTimeMillis` is the largest sample since the last `ResetMetrics`, not the largest in the window. **Verified** (`Sampler.cs`, `Sampler<TNumber>.Add`, `_movingAverage`, `MovingAverage.cs`, `MovingAverage<TNumber>` constructor).
- `JobScheduler.GetMetricsUnsafe()` writes the runners' metrics into the scheduler's cache and returns a span over that cache. A later metrics call overwrites the span. **Verified** (`JobScheduler.cs`, `GetMetricsUnsafe()`, `_metricsCache`).
- `JobScheduler.ResetMetrics` does not reset the value returned by `JobScheduler.GetMaxLastTickTime()`. Only the next `ExecuteJobs` does. **Verified** (`JobScheduler.cs`, `JobScheduler.ResetMetrics`, `JobScheduler.ExecuteJobs`).
- `JobScheduler.GetWorkLoads` reports the cost estimates accumulated since the last `ExecuteJobs`. `ExecuteJobs` clears them before running, so the span reads all zeros during and after a run. **Verified** (`JobScheduler.cs`, `JobScheduler.Queue`, `ResetWorkloadCosts`, `GetWorkLoads`).
- `JobRunner.GetQueuedJobs` returns a span over the runner's internal list. Queuing another job or executing the queue invalidates the span. **Verified** (`JobRunner.cs`, `JobRunner.GetQueuedJobs` uses `CollectionsMarshal.AsSpan`).
- `ThreadPriority` is applied to the thread-pool thread inside `DoWork` before the first job starts. A runner created with `ThreadPriority.BelowNormal` produced `BelowNormal` from `Thread.CurrentThread.Priority` inside `Run()`. A change takes effect on the next execution. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`, `JobRunner.ThreadPriority`, `samples/Docs/DocsConcurrency.cs` printed `Configured priority BelowNormal, observed in Run(): BelowNormal`).
- The thread pool restores the worker thread's default priority after the work item, so a `ThreadPriority` change does not stay on the thread. A `Thread` captured inside `Run()` under `BelowNormal` reported `Normal` shortly after `Wait()` returned. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`, `samples/Docs/DocsConcurrency.cs` printed `Worker thread priority after Wait: Normal`).
- An exception thrown by `Run()` is not caught. The `finally` block still clears the queue, reports `Success` to the callback and returns the runner to `Idle`, then the exception escapes the work item. **Verified** (`JobRunner.cs`, `JobRunner.DoWork`, a probe against package `2026.10.2` printed `callback result=Success`, then an unhandled exception with `JobRunner.DoWork` in the stack).
- `MovingAverage<TNumber>` and `Sampler<TNumber>` have no synchronization. **Verified** (`MovingAverage.cs`, `Sampler.cs` contain no locks or interlocked operations).

## Minimal example

```csharp
const int RunnerCount = 3;
const int JobCount = 9;

var scheduler = new JobScheduler((uint)RunnerCount, "DocsScheduler");

for (var i = 0; i < JobCount; i++)
    scheduler.Queue(new MatrixJob(i), 10 + i);

scheduler.ExecuteJobs();
scheduler.Wait();

Span<JobRunnerMetrics> metrics = stackalloc JobRunnerMetrics[RunnerCount];
scheduler.GetMetrics(metrics);
```

This is an excerpt from the compiled sample. The full sample adds the `MatrixJob` class, per-runner queue counts, a direct `JobRunner` abort run, an empty run, the thread-priority check and the statistics types: [`samples/Docs/DocsConcurrency.cs`](../../samples/Docs/DocsConcurrency.cs). It built and ran with `dotnet build samples/Docs/DocsConcurrency.cs` and `dotnet run samples/Docs/DocsConcurrency.cs`. **Verified** (`samples/Docs/DocsConcurrency.cs`, top-level statements, against package `2026.10.2`).

## Related pages

- [concurrency API](../api/concurrency.md)

## Inferences

None.

/*
 * DocsConcurrency
 *
 * Queues jobs on a JobScheduler, runs them, waits, reads the per-runner metrics,
 * checks the runner state and queue rejection during an execution, checks the
 * thread priority a job observes, then aborts a standalone JobRunner mid-queue
 * and reports the ExecutionResult.
 */

#:package Ahwoo.Brutal.Concurrency@2026.10.2

using Brutal.Concurrency.Jobs;
using Brutal.Concurrency.Statistics;

const int RunnerCount = 3;
const int JobCount = 9;

var scheduler = new JobScheduler((uint)RunnerCount, "DocsScheduler");

for (var i = 0; i < JobCount; i++)
    scheduler.Queue(new MatrixJob(i), 10 + i);

Console.WriteLine($"Queued {JobCount} jobs across {RunnerCount} runners:");
foreach (var queuedRunner in scheduler.GetRunners())
    Console.WriteLine($"  {queuedRunner.Name}: {queuedRunner.GetQueuedJobs().Length} queued, state {queuedRunner.State}");

scheduler.ExecuteJobs();

// The runners leave Idle before their work finishes, so a second Queue is rejected.
var schedulerRejected = false;
var schedulerRejection = "";
try
{
    scheduler.Queue(new MatrixJob(99), 1);
}
catch (InvalidOperationException exception)
{
    schedulerRejected = true;
    schedulerRejection = exception.Message;
}
Check(schedulerRejected, $"JobScheduler.Queue threw during execution: {schedulerRejection}");

scheduler.Wait();
Console.WriteLine($"Scheduler idle after Wait: {!scheduler.IsExecuting}");

Span<JobRunnerMetrics> metrics = stackalloc JobRunnerMetrics[RunnerCount];
scheduler.GetMetrics(metrics);
for (var i = 0; i < metrics.Length; i++)
{
    ref var metric = ref metrics[i];
    Console.WriteLine(
        $"  metrics[{i}] average {metric.AverageTickTimeMillis:F3} ms, max {metric.MaxTickTimeMillis:F3} ms, last {metric.LastTickTimeMillis:F3} ms"
    );
}

Console.WriteLine($"Max last tick time: {scheduler.GetMaxLastTickTime():F3} ms");

// ExecuteJobs returns while the queued work is still running.
var busyRunner = new JobRunner("BusyDemo");
busyRunner.Queue(new SleepJob(0, 50));
busyRunner.ExecuteJobs();

var stateAfterExecute = busyRunner.State;
Check(
    stateAfterExecute != JobState.Idle,
    $"state left Idle immediately after ExecuteJobs: {stateAfterExecute}"
);

var queueRejected = false;
var queueRejection = "";
try
{
    busyRunner.Queue(new SleepJob(1, 1));
}
catch (InvalidOperationException exception)
{
    queueRejected = true;
    queueRejection = exception.Message;
}
Check(queueRejected, $"JobRunner.Queue threw while the runner was busy: {queueRejection}");

busyRunner.Wait();
Console.WriteLine($"Busy runner state after Wait: {busyRunner.State}");

// A JobRunner can also be driven directly. Abort stops jobs that have not started.
var runner = new JobRunner("AbortDemo");
var abortResult = ExecutionResult.Success;
var abortTickMillis = 0.0;

for (var i = 0; i < 8; i++)
    runner.Queue(new SleepJob(i, 25));

runner.ExecuteJobs(
    (_, result, tickMillis) =>
    {
        abortResult = result;
        abortTickMillis = tickMillis;
    }
);
Thread.Sleep(60);
runner.RequestAbort();
runner.Wait();

Console.WriteLine(
    $"Abort demo: result {abortResult}, callback tick time {abortTickMillis:F3} ms, state {runner.State}"
);

// An execution with an empty queue reports NoJobs and does not run a work item.
runner.ExecuteJobs((_, result, tickMillis) => Console.WriteLine($"Empty run: result {result}, tick time {tickMillis:F3} ms"));
runner.Wait();

// The runner applies its ThreadPriority to the thread that calls Run().
var priorityJob = new PriorityJob();
var priorityRunner = new JobRunner("PriorityDemo", ThreadPriority.BelowNormal);
priorityRunner.Queue(priorityJob);
priorityRunner.ExecuteJobs();
priorityRunner.Wait();

Console.WriteLine($"Configured priority {ThreadPriority.BelowNormal}, observed in Run(): {priorityJob.Observed}");
Check(
    priorityJob.Observed == ThreadPriority.BelowNormal,
    "Run() observed the configured thread priority"
);

// The thread pool restores the worker thread's default priority after the work item.
var priorityAfterRun = priorityJob.WorkerThread.Priority;
for (var spin = 0; priorityAfterRun != ThreadPriority.Normal && spin < 2000; spin++)
{
    Thread.Sleep(1);
    priorityAfterRun = priorityJob.WorkerThread.Priority;
}
Console.WriteLine($"Worker thread priority after Wait: {priorityAfterRun}");
Check(
    priorityAfterRun == ThreadPriority.Normal,
    "the thread pool restored Normal priority after the run"
);

var average = new MovingAverage<double>(3);
Console.WriteLine("MovingAverage<double>(3):");
foreach (var sample in new[] { 10.0, 20.0, 30.0, 40.0 })
{
    var updated = average.Update(sample);
    Console.WriteLine($"  sample {sample}: window {average.SampleCount}, Update returned {updated:F3}, CurrentAverage {average.CurrentAverage:F3}");
}

var sampler = new Sampler<double>();
sampler.Add(5);
sampler.Add(9);
sampler.Add(1);
Console.WriteLine($"Sampler<double>: average {sampler.Average:F3}, max {sampler.Max:F3}, last {sampler.Last:F3}");

static void Check(bool condition, string description)
{
    if (!condition)
        throw new InvalidOperationException($"FAILED: {description}");

    Console.WriteLine($"PASS {description}");
}

class MatrixJob(int id) : IJob
{
    public void Run()
    {
        var checksum = 0.0;
        for (var i = 1; i <= 200_000; i++)
            checksum += Math.Sqrt(i + id);

        Console.WriteLine($"Job {id} on thread {Environment.CurrentManagedThreadId}, checksum {checksum:F0}");
    }
}

class SleepJob(int id, int millis) : IJob
{
    public void Run()
    {
        Console.WriteLine($"Start job {id} on thread {Environment.CurrentManagedThreadId}");
        Thread.Sleep(millis);
    }
}

class PriorityJob : IJob
{
    public ThreadPriority Observed { get; private set; } = ThreadPriority.Normal;

    public Thread WorkerThread { get; private set; } = Thread.CurrentThread;

    public void Run()
    {
        WorkerThread = Thread.CurrentThread;
        Observed = Thread.CurrentThread.Priority;
    }
}

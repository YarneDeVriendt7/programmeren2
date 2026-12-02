# Async & Parallel in C# vs JavaScript

*ParallelAsyncDemo · Lesson 2 December 2026*

Measured timings of the Ministerie scenarios (one run): **386 / 457 / 592 / 464 ms**.

## 1. What the solution does

### Patisserie: parallelism (several threads working at the same time)

```csharp
Parallel.ForEach(pistolets, pistolet => pistolet.Bak());   // Bakkerij.cs:46
```

- `RunSequential100` takes about 100 × 20 ms ≈ 2 s, because one thread bakes all 100 pistolets in turn.
- `RunParallel` splits the list over threads from the **ThreadPool**, which run on several CPU cores at once.
- One detail: `Bak()` uses `Thread.Sleep`, which is not CPU work. The thread just sits blocked. The speedup still appears because more threads are blocked side by side. The ThreadPool slowly adds threads when they all block, so the measured time depends on how many cores the machine has.

### Ministerie: asynchrony (not waiting while someone else works)

`RunDrukkeDagChefTerugAsync` (`Ministerie.cs:53`) follows this pattern:

```csharp
var wachtendeToestemming = ambtenaar.VraagToestemmingAsync(2); // start, don't wait
ambtenaar.VerrichtKleineTaak(1);                               // do useful work meanwhile
ambtenaar.VerrichtKleineTaak(3);
Console.WriteLine(await wachtendeToestemming);                 // only now wait for the result
ambtenaar.VerrichtGroteTaak(2);
```

- The request starts first and returns a `Task<string>` right away, which works like an IOU for the answer.
- Karel does his other work while the request is pending. He only waits at the `await`.
- `Ambtenaar.VraagToestemmingAsync` is not marked `async`. It passes the chef's `Task` straight through. That's fine and is the usual way to forward a task.

> **Note on the timings:** the sync chef waits 125 ms (`Thread.Sleep(125)`) but the async chef waits only 10 ms (`Task.Delay(10)`). Part of the 592 → 464 ms gain comes from that difference, not from async. To compare fairly, use the same delay in both, e.g. `Task.Delay(125)`. You should still get about 450 ms, because the 125 ms wait overlaps the two small tasks.

## 2. Where C# and JavaScript are the same

| Concept | C# | JavaScript |
|---|---|---|
| Value for a result that isn't ready yet | `Task<T>` | `Promise<T>` |
| Starts right away when called ("hot") | yes | yes |
| Runs synchronously until the first `await` | yes | yes |
| `async` method returns a wrapper | `Task<string>` | `Promise<string>` |
| Start first, `await` later | as in `Ministerie.cs:60–63` | same pattern |
| Wait for several at once | `Task.WhenAll` | `Promise.all` |
| Top-level `await` | `Program.cs:21` | ES modules |

Almost the same code in JS:

```js
async function geefToestemming(id) {
  await new Promise(r => setTimeout(r, 10));
  return `Chef Bernard geeft toestemming voor taak ${id}`;
}
const wachtend = geefToestemming(2);
verrichtKleineTaak(1);
verrichtKleineTaak(3);
console.log(await wachtend);
```

## 3. Where they differ

### a) Threads: C# has many, JS has one

- **C#:** after `await Task.Delay(10)`, the rest of `GeefToestemmingAsync` runs on a **ThreadPool thread**. That happens while the main thread is still inside `Thread.Sleep` in `VerrichtKleineTaak`. The chef really does finish his work *during* Karel's small tasks.
- **JS:** there is a single thread with an **event loop**. When the timer fires, the code after the `await` can only run once the call stack is empty. If Karel's tasks are synchronous, the chef's code is stuck in the queue until Karel reaches `await wachtend`.

You can see this by adding a `Console.WriteLine` after the `Task.Delay` in `GeefToestemmingAsync`. In C# it prints *between* "kleine taak 1" and "kleine taak 3". In JS the same log would only appear after both tasks.

### b) Blocking

- `Thread.Sleep`, `.Result` and `.Wait()` block one thread in C#. That is bad practice in async code, but it works and the other threads carry on.
- JS has nothing like that. A busy-wait loop freezes everything: timers, I/O and UI rendering. That's why everything slow in JS is async by design (`fs.promises`, `fetch`).

### c) Parallelism (the Bakkerij scenario)

- `Parallel.ForEach` and `Task.Run` use real CPU parallelism with shared memory.
- In JS, `Promise.all` only gives **concurrency**: it overlaps waiting time, not computation. Running 100 CPU-heavy `bak()` calls via `Promise.all` would take just as long as running them one after another. Real parallel work needs **Web Workers** or Node's `worker_threads`. Those use separate memory and pass messages instead of sharing objects.
- So C# has two separate tools: **`Parallel`/`Task.Run` for CPU-bound work** and **`async/await` for I/O-bound work**. JS only has the second (without workers).

### d) Thread safety

In C#, code inside `Parallel.ForEach` can touch shared state from several threads, so you need `lock`, `Interlocked` or `ConcurrentBag`. `Console.WriteLine` is thread-safe, which is why the Bakkerij output stays readable. In JS, code between two `await`s can never be interrupted, so race conditions only happen *across* `await` points.

### e) Where the code continues after `await`

C# uses the `SynchronizationContext`: a UI app (WPF, MAUI) returns to the UI thread, while a console app or ASP.NET Core continues on any pool thread. `ConfigureAwait(false)` controls this. JS always continues on the same single thread, so it has no such setting.

### f) Other differences

- **Cancellation:** C# passes a `CancellationToken` around. JS uses `AbortController`/`AbortSignal`.
- **Errors in tasks nobody awaits:** in C# they disappear silently (the `TaskScheduler.UnobservedTaskException` event). Node raises `unhandledRejection` and by default stops the process.
- **`async void`** exists in C# (only for event handlers, and dangerous). JS has no equivalent, because an async function always returns a Promise.
- **`ValueTask<T>`** in C# avoids allocations when a result is often available right away. JS has nothing similar.

## Summary

> **async/await is the same idea in both languages:** start something, do other work, and only wait when you need the result.
>
> **What runs underneath differs:** C# continues on a pool of threads and also offers real parallelism (`Parallel`, `Task.Run`). JavaScript has one thread and an event loop, so `await` there only overlaps waiting time, not computation.

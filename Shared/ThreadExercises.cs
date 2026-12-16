internal static class ThreadExercises
{
    public static void CountInOrder(Action<string> output)
    {
        RunInOrder(
            () => output(string.Join(" ", Enumerable.Range(0, 21))),
            () => output(string.Join(" ", Enumerable.Range(0, 11).Reverse())));
    }

    public static void GenerateRandomSets(Action<string> output)
    {
        using var slots = new Semaphore(3, 3);
        var threads = Enumerable.Range(0, 10).Select(_ => new Thread(() =>
        {
            slots.WaitOne();
            try
            {
                var numbers = Enumerable.Range(0, 8).Select(_ => Random.Shared.Next(1, 101));
                output($"Потік {Environment.CurrentManagedThreadId}: {string.Join(" ", numbers)}");
                Thread.Sleep(100);
            }
            finally
            {
                slots.Release();
            }
        })).ToArray();

        foreach (var thread in threads)
            thread.Start();
        foreach (var thread in threads)
            thread.Join();
    }

    private static void RunInOrder(Action first, Action second)
    {
        using var mutex = new Mutex();
        using var firstFinished = new ManualResetEventSlim();
        Exception? failure = null;

        var firstThread = new Thread(() =>
        {
            mutex.WaitOne();
            try
            {
                first();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                mutex.ReleaseMutex();
                firstFinished.Set();
            }
        });

        var secondThread = new Thread(() =>
        {
            firstFinished.Wait();
            mutex.WaitOne();
            try
            {
                if (failure is null)
                    second();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        });

        firstThread.Start();
        secondThread.Start();
        firstThread.Join();
        secondThread.Join();
        if (failure is not null)
            throw new InvalidOperationException("Не вдалося завершити вправу.", failure);
    }
}

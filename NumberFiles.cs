internal static class NumberFiles
{
    // Завдання 4. Перший потік записує випадкові числа у файл, другий —
    // прості числа в новий файл, третій — прості числа, що закінчуються на 7.
    // Кожен наступний потік чекає на завершення попереднього. Використайте м'ютекси.
    public static string Run(bool includeReport)
    {
        var folder = CreateOutputDirectory("Numbers");
        var numbers = Path.Combine(folder, "numbers.txt");
        var primes = Path.Combine(folder, "primes.txt");
        var endingInSeven = Path.Combine(folder, "primes-ending-7.txt");
        var report = Path.Combine(folder, "report.txt");

        var stages = new List<Action>
        {
            () => File.WriteAllLines(numbers, Enumerable.Range(0, 100)
                .Select(_ => Random.Shared.Next(1, 1000).ToString())),
            () => Filter(numbers, primes, IsPrime),
            () => Filter(primes, endingInSeven, number => number % 10 == 7)
        };

        if (includeReport)
            stages.Add(() => WriteReport(report, [numbers, primes, endingInSeven]));

        using var mutex = new Mutex();
        Thread? previous = null;
        Exception? failure = null;
        foreach (var stage in stages)
        {
            var predecessor = previous;
            var thread = new Thread(() =>
            {
                predecessor?.Join();
                mutex.WaitOne();
                try
                {
                    if (failure is null)
                        stage();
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
            thread.Start();
            previous = thread;
        }

        previous!.Join();
        if (failure is not null)
            throw new InvalidOperationException("Помилка обробки файлів.", failure);

        return includeReport ? $"Звіт: {report}{Environment.NewLine}{File.ReadAllText(report)}" :
            $"Файли збережено в {folder}{Environment.NewLine}Числа, що закінчуються на 7: " +
            string.Join(", ", File.ReadLines(endingInSeven));
    }

    private static void Filter(string source, string destination, Func<int, bool> matches)
    {
        File.WriteAllLines(destination, File.ReadLines(source).Where(line => matches(int.Parse(line))));
    }

    private static bool IsPrime(int number)
    {
        if (number < 2)
            return false;

        for (var divisor = 2; divisor <= number / divisor; divisor++)
        {
            if (number % divisor == 0)
                return false;
        }
        return true;
    }

    // Завдання 5. Четвертий потік записує до звіту кількість чисел,
    // розмір у байтах і вміст кожного з трьох файлів.
    private static void WriteReport(string report, string[] files)
    {
        using var writer = new StreamWriter(report);
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(file);
            writer.WriteLine(Path.GetFileName(file));
            writer.WriteLine($"Кількість чисел: {lines.Length}");
            writer.WriteLine($"Розмір у байтах: {new FileInfo(file).Length}");
            writer.WriteLine($"Вміст: {string.Join(", ", lines)}");
            writer.WriteLine();
        }
    }

    internal static string CreateOutputDirectory(string exercise)
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(root, "MutexSemaphoreHomework", exercise, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }
}

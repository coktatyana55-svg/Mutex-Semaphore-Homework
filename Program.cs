internal static class Program
{
    // Завдання 3. Віконний додаток може запускатися тільки в трьох копіях.
    // При запуску четвертої копії покажіть повідомлення і закрийте додаток.
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        for (var slot = 1; slot <= 3; slot++)
        {
            using var mutex = new Mutex(false, $@"Local\MutexSemaphoreHomework.Slot{slot}");
            if (!TryAcquire(mutex))
                continue;

            try
            {
                using var form = CreateForm();
                Application.Run(form);
            }
            finally
            {
                mutex.ReleaseMutex();
            }
            return;
        }

        MessageBox.Show("Уже запущено три копії додатка.", "М'ютекси та семафори",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static bool TryAcquire(Mutex mutex)
    {
        try
        {
            return mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    private static ExerciseForm CreateForm()
    {
        var form = new ExerciseForm("Домашнє завдання — м'ютекси та семафори");

        // Завдання 1. Реалізуйте п'яте практичне завдання у віконному додатку.
        form.AddExercise("1. Десять потоків", ThreadExercises.GenerateRandomSets);

        // Завдання 2. Реалізуйте шосте практичне завдання у віконному додатку.
        form.AddExercise("2. Послідовність чисел", ThreadExercises.CountInOrder);

        form.AddExercise("4. Прості числа", output => output(NumberFiles.Run(false)));
        form.AddExercise("5. Звіт про файли", output => output(NumberFiles.Run(true)));
        form.AddExercise("6. Рулетка", output => output(Roulette.Run()));
        return form;
    }
}

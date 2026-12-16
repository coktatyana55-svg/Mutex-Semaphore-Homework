internal static class Roulette
{
    private const int Seats = 5;
    private const int StartingMoney = 100;
    private const int WheelSize = 37;

    // Завдання 6. Імітуйте день роботи рулетки з п'ятьма місцями, випадковими
    // ставками та 20–100 гравцями. Гравця без грошей замінює новий потік.
    // День завершується, коли всі зіграли хоча б раз. Запишіть початковий
    // і кінцевий баланс кожного гравця у файл.
    public static string Run()
    {
        var playerCount = Random.Shared.Next(20, 101);
        var finalBalances = new int[playerCount];
        var roundsPlayed = new int[playerCount];
        using var seats = new SemaphoreSlim(Seats, Seats);
        var active = new List<Player>(Seats);
        var nextId = 0;
        try
        {
            while (true)
            {
                while (active.Count < Seats && nextId < playerCount)
                    active.Add(new Player(nextId++, seats));

                var winningNumber = Random.Shared.Next(WheelSize);
                foreach (var player in active)
                    player.StartRound(winningNumber);

                foreach (var player in active)
                {
                    player.WaitForRound();
                    roundsPlayed[player.Id]++;
                    finalBalances[player.Id] = player.Balance;
                }

                if (roundsPlayed[^1] > 0)
                    break;

                for (var index = active.Count - 1; index >= 0; index--)
                {
                    if (active[index].Balance == 0)
                    {
                        active[index].Dispose();
                        active.RemoveAt(index);
                    }
                }
            }
        }
        finally
        {
            foreach (var player in active)
                player.Dispose();
        }

        var report = Path.Combine(NumberFiles.CreateOutputDirectory("Roulette"), "report.txt");
        var lines = finalBalances.Select((balance, index) =>
            $"Гравець{index + 1} [{StartingMoney}] [{balance}]").ToArray();
        File.WriteAllLines(report, lines);
        return $"Гравців за день: {playerCount}{Environment.NewLine}Звіт: {report}" +
            Environment.NewLine + string.Join(Environment.NewLine, lines);
    }

    private sealed class Player : IDisposable
    {
        private readonly SemaphoreSlim seats;
        private readonly AutoResetEvent roundReady = new(false);
        private readonly AutoResetEvent roundDone = new(false);
        private readonly Thread thread;
        private int winningNumber;
        private bool finished;

        public int Id { get; }
        public int Balance { get; private set; } = StartingMoney;

        public Player(int id, SemaphoreSlim seats)
        {
            Id = id;
            this.seats = seats;
            thread = new Thread(Play);
            thread.Start();
        }

        public void StartRound(int result)
        {
            winningNumber = result;
            roundReady.Set();
        }

        public void WaitForRound() => roundDone.WaitOne();

        private void Play()
        {
            seats.Wait();
            try
            {
                while (true)
                {
                    roundReady.WaitOne();
                    if (finished)
                        return;

                    var bet = Random.Shared.Next(1, Balance + 1);
                    var chosenNumber = Random.Shared.Next(WheelSize);
                    Balance += chosenNumber == winningNumber ? bet : -bet;
                    roundDone.Set();
                }
            }
            finally
            {
                seats.Release();
            }
        }

        public void Dispose()
        {
            finished = true;
            roundReady.Set();
            thread.Join();
            roundReady.Dispose();
            roundDone.Dispose();
        }
    }
}

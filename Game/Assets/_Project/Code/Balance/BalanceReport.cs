using System;
using System.Linq;
using Game.Core;

namespace Game.Balance
{
    public sealed class BalanceResult
    {
        internal BalanceResult(double winRate, int[] lostAt, double drawsPerFight)
        {
            WinRate = winRate;
            LostAt = lostAt;
            DrawsPerFight = drawsPerFight;
        }

        /// <summary>From 0 to 1.</summary>
        public double WinRate { get; }

        /// <summary>Lost runs by enemy.</summary>
        public int[] LostAt { get; }

        public double DrawsPerFight { get; }
    }

    /// <summary>Lets the bot play many runs, to see what a changed number does to the game.</summary>
    public static class BalanceReport
    {
        private const int k_MaxCommands = 5000; // a real fight needs far fewer

        public static BalanceResult Play(HeroClass hero, Element element, bool isCareful, int runs, uint seed)
        {
            var random = new GameRandom(seed);
            var bot = new Bot(isCareful, random);
            var lostAt = new int[Enemies.All.Count];
            int fights = 0;
            int draws = 0;
            for (int i = 0; i < runs; i++)
            {
                var run = new Run(hero, element, (uint)random.Next(int.MaxValue));
                while (!run.IsWon && !run.IsLost)
                {
                    draws += PlayFight(run.StartFight(), bot);
                    fights++;
                    if (!run.IsWon && !run.IsLost)
                        bot.Visit(run.OpenShop(), run);
                }
                if (run.IsLost)
                    lostAt[run.FightIndex]++;
            }
            return new BalanceResult(1 - (double)lostAt.Sum() / runs, lostAt, (double)draws / fights);
        }

        private static int PlayFight(Fight fight, Bot bot)
        {
            int draws = 0;
            for (int i = 0; i < k_MaxCommands; i++)
            {
                if (!bot.Act(fight))
                    throw new InvalidOperationException("The fight refused a command of the bot.");
                if (fight.Events[0].Kind == FightEventKind.ChainEnded)
                    draws++;
                if (fight.Outcome != Outcome.None)
                    return draws;
            }
            throw new InvalidOperationException("The fight never ends.");
        }
    }
}

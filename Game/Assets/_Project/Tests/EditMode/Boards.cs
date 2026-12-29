using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Tests
{
    /// <summary>Writes a fight as text: columns split by |, the front card last, letters S (sword), T (staff), P (potion), M (mask).</summary>
    internal static class Boards
    {
        private static readonly string[] s_Ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

        private static int s_NextId = 1000; // far from the ids a fight gives its own cards

        public static Fight Fight(string columns, string current, HeroClass hero = HeroClass.Warrior, Element element = Element.Poison, EnemyDefinition enemy = null) =>
            Fight(new Run(hero, element, 1), columns, current, enemy);

        public static Fight Fight(Run run, string columns, string current, EnemyDefinition enemy = null)
        {
            List<Card>[] cards = columns.Split('|').Select(column => column.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Card).ToList()).ToArray();
            foreach (SkillDefinition skill in Skills.All)
            {
                if (!run.Wears(skill.Id))
                    run.Wear(skill.Id); // every test can cast every skill
            }
            return new Fight(run, enemy ?? Enemy(new EnemyCard("Poke", EnemyEffect.Damage, damage: 1)), cards, Card(current));
        }

        /// <summary>With the cards the enemy deals.</summary>
        public static Fight NewFight(EnemyDefinition enemy) => new Fight(new Run(HeroClass.Warrior, Element.Poison, 1), enemy);

        public static EnemyDefinition Enemy(params EnemyCard[] deck) => new EnemyDefinition(EnemyId.QueueJumper, 5, 20, deck);

        public static string Show(Card card) => s_Ranks[card.Rank] + "STPM"[(int)card.Type];

        public static string Show(Fight fight) =>
            string.Join(" | ", Enumerable.Range(0, fight.ColumnCount).Select(i => string.Join(" ", fight.Column(i).Select(Show))));

        private static Card Card(string text) =>
            new Card(s_NextId++, Array.IndexOf(s_Ranks, text[..^1]), (CardType)"STPM".IndexOf(text[^1]));
    }
}

using System;
using System.Text;
using Game.Balance;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    internal static class BalanceMenu
    {
        private const int k_Runs = 4000;

        [MenuItem("Game/Balance Report")]
        private static void Report()
        {
            var text = new StringBuilder($"Balance report, {k_Runs} runs each\n");
            foreach (bool isCareful in new[] { true, false })
            {
                foreach (HeroClass hero in Enum.GetValues(typeof(HeroClass)))
                {
                    foreach (Element element in new[] { Element.Poison, Element.Electricity })
                    {
                        BalanceResult result = BalanceReport.Play(hero, element, isCareful, k_Runs, 1);
                        text.AppendLine(FormattableString.Invariant($"{(isCareful ? "careful" : "careless")} {hero} {element}: won {result.WinRate:P0}, lost at {string.Join(" ", result.LostAt)}, draws per fight {result.DrawsPerFight:0.0}"));
                    }
                }
            }
            Debug.Log(text);
        }
    }
}

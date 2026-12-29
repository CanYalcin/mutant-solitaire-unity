using System;
using System.Collections.Generic;

namespace Game.Core
{
    // in the order of Skills.All
    public enum SkillId
    {
        Smash,
        AnyCard,
        Headbutt,
        ShuffleAndHope,
        Plaster,
        BackDoor,
        ThrownSlipper,
        ExpiredMilk,
        ShockingDoorHandle,
        CoffeeFortune,
        UncoveredSneeze,
        ForkInTheSocket,
        Vaccine,
        DetoxTea,
        JumpStart,
        Peek,
        MicrowavedFish,
        FakeCharger
    }

    public enum SkillKind
    {
        /// <summary>Belongs to one hero class.</summary>
        Class,

        /// <summary>Every run starts with the basic skills of the other three types.</summary>
        Basic,

        Shop
    }

    public sealed class SkillDefinition
    {
        internal SkillDefinition(SkillId id, SkillKind kind, CardType type, int cost, Action<Fight, int, int> effect,
            Element element = Element.None, int amount = 0, int matchedAmount = 0, int targetCards = 0, bool reachesLocked = false, Func<Fight, bool> isUseful = null)
        {
            Id = id;
            Kind = kind;
            Type = type;
            Cost = cost;
            Effect = effect;
            Element = element;
            Amount = amount;
            MatchedAmount = matchedAmount;
            TargetCards = targetCards;
            ReachesLocked = reachesLocked;
            IsUseful = isUseful;
        }

        public SkillId Id { get; }
        public SkillKind Kind { get; }
        public CardType Type { get; }
        public int Cost { get; }
        public Element Element { get; }

        /// <summary>The number in its effect, for the rules and the text.</summary>
        public int Amount { get; }

        /// <summary><see cref="Amount"/> for a hero with the same element.</summary>
        public int MatchedAmount { get; }

        /// <summary>The player picks a column.</summary>
        public bool NeedsTarget => TargetCards > 0;

        /// <summary>So many cards the picked column must have.</summary>
        internal int TargetCards { get; }

        /// <summary>For skills that take no card away.</summary>
        internal bool ReachesLocked { get; }

        /// <summary>Gets the amount and the picked column.</summary>
        internal Action<Fight, int, int> Effect { get; }

        /// <summary>Null when the skill always does something.</summary>
        internal Func<Fight, bool> IsUseful { get; }
    }

    public static class Skills
    {
        /// <summary>The part of Detox Tea that never grows.</summary>
        public const int FreeHeal = 2;

        public static IReadOnlyList<SkillDefinition> All { get; } = new[]
        {
            new SkillDefinition(SkillId.Smash, SkillKind.Class, CardType.Sword, 3, targetCards: 1,
                effect: (fight, amount, column) => fight.Destroy(column)),
            new SkillDefinition(SkillId.AnyCard, SkillKind.Class, CardType.Mask, 3, isUseful: fight => !fight.NextFitsAnything,
                effect: (fight, amount, column) => fight.LetNextFit()),

            new SkillDefinition(SkillId.Headbutt, SkillKind.Basic, CardType.Sword, 2,
                effect: (fight, amount, column) => fight.Destroy(fight.LongestColumn())),
            new SkillDefinition(SkillId.ShuffleAndHope, SkillKind.Basic, CardType.Staff, 2,
                effect: (fight, amount, column) => fight.ChangeAllNumbers()),
            new SkillDefinition(SkillId.Plaster, SkillKind.Basic, CardType.Potion, 2, amount: 3, isUseful: fight => fight.Health < Fight.MaxHealth,
                effect: (fight, amount, column) => fight.Heal(amount)),
            new SkillDefinition(SkillId.BackDoor, SkillKind.Basic, CardType.Mask, 2, targetCards: 2, reachesLocked: true,
                effect: (fight, amount, column) => fight.MoveToBack(column)),

            new SkillDefinition(SkillId.ThrownSlipper, SkillKind.Shop, CardType.Sword, 3, amount: 1, targetCards: 1,
                effect: (fight, amount, column) =>
                {
                    fight.Destroy(column);
                    fight.DelayCharge(amount);
                }),
            new SkillDefinition(SkillId.ExpiredMilk, SkillKind.Shop, CardType.Sword, 4, element: Element.Poison, amount: 3, matchedAmount: 4, targetCards: 1,
                effect: (fight, amount, column) =>
                {
                    for (int i = 0; i < amount; i++)
                        fight.Destroy(column);
                }),
            new SkillDefinition(SkillId.ShockingDoorHandle, SkillKind.Shop, CardType.Sword, 4, element: Element.Electricity, amount: 1, matchedAmount: 2, targetCards: 1,
                effect: (fight, amount, column) =>
                {
                    fight.Destroy(column);
                    fight.MakeColumnFollow(column, amount);
                }),

            new SkillDefinition(SkillId.CoffeeFortune, SkillKind.Shop, CardType.Staff, 2, amount: 3, isUseful: fight => fight.KnownCount < 3,
                effect: (fight, amount, column) => fight.ShowFuture(amount)),
            new SkillDefinition(SkillId.UncoveredSneeze, SkillKind.Shop, CardType.Staff, 4, element: Element.Poison, amount: 0, matchedAmount: 1, targetCards: 1,
                effect: (fight, amount, column) =>
                {
                    fight.Destroy(column);
                    fight.Destroy(column - 1);
                    fight.Destroy(column + 1);
                    fight.DestroyRandom(amount);
                }),
            new SkillDefinition(SkillId.ForkInTheSocket, SkillKind.Shop, CardType.Staff, 3, element: Element.Electricity, amount: 1, matchedAmount: 2,
                effect: (fight, amount, column) => fight.MakeCardsFollow(amount)),

            new SkillDefinition(SkillId.Vaccine, SkillKind.Shop, CardType.Potion, 3, amount: 3,
                effect: (fight, amount, column) =>
                {
                    fight.GainArmor(amount);
                    fight.Guard();
                }),
            new SkillDefinition(SkillId.DetoxTea, SkillKind.Shop, CardType.Potion, 3, element: Element.Poison, amount: 1, matchedAmount: 2,
                effect: (fight, amount, column) =>
                {
                    fight.Heal(FreeHeal);
                    fight.DestroyRandom(amount);
                }),
            new SkillDefinition(SkillId.JumpStart, SkillKind.Shop, CardType.Potion, 3, element: Element.Electricity, amount: 1, matchedAmount: 2,
                isUseful: fight => fight.Energy(CardType.Sword) < Fight.MaxEnergy || fight.Energy(CardType.Staff) < Fight.MaxEnergy || fight.Energy(CardType.Mask) < Fight.MaxEnergy,
                effect: (fight, amount, column) =>
                {
                    fight.GainEnergy(CardType.Sword, amount);
                    fight.GainEnergy(CardType.Staff, amount);
                    fight.GainEnergy(CardType.Mask, amount);
                }),

            new SkillDefinition(SkillId.Peek, SkillKind.Shop, CardType.Mask, 3, isUseful: fight => fight.HasClosedSecondCard(),
                effect: (fight, amount, column) => fight.OpenSecondCards()),
            new SkillDefinition(SkillId.MicrowavedFish, SkillKind.Shop, CardType.Mask, 3, element: Element.Poison, amount: 1, matchedAmount: 2,
                effect: (fight, amount, column) => fight.DestroyRandom(amount)),
            new SkillDefinition(SkillId.FakeCharger, SkillKind.Shop, CardType.Mask, 2, element: Element.Electricity, amount: 0, matchedAmount: 1,
                effect: (fight, amount, column) => fight.ReplaceCurrent(mustFit: amount > 0))
        };

        public static SkillDefinition Get(SkillId id) => All[(int)id];
    }
}

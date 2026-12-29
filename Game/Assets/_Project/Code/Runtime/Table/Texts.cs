using System;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>Every word the player reads. The numbers come from the rules, so a text can never promise something else.</summary>
    internal static class Texts
    {
        public const string Skips = "Skips this turn";
        public const string NothingHappens = "Nothing happens.";
        public const string GoOn = "Tap to go on";

        public const string Won = "You won!";
        public const string FightNow = "Fight!";
        public const string Shop = "Shop";
        public const string SkillsPage = "Skills";
        public const string ItemsPage = "Items";
        public const string New = "New!";
        public const string Again = "Again!";
        public const string AnotherHero = "Another hero";
        public const string LongestRunEver = "Longest run!";

        public static string End(Run run) => run.IsWon ? "You beat them all!" : "You lost";

        public static string HowFar(Run run) => run.IsWon ? $"All {Enemies.All.Count} fights!" : FightNumber(run.FightIndex);

        public static string SkillBan(int turns) => $"No skills for {Count(turns, "turn")}";

        public const string WhoGoesOut = "Who goes out?";
        public const string GoOut = "Go out";

        public static string Name(HeroClass hero) => hero switch
        {
            HeroClass.Warrior => "Warrior",
            HeroClass.Rogue => "Rogue",
            _ => throw new ArgumentOutOfRangeException(nameof(hero), hero, null)
        };

        public static string Rule(HeroClass hero) => hero switch
        {
            HeroClass.Warrior => "Each hit it takes gives 1 sword energy.",
            HeroClass.Rogue => "Keeps a spare card to swap in.",
            _ => throw new ArgumentOutOfRangeException(nameof(hero), hero, null)
        };

        public static string Name(Element element) => element switch
        {
            Element.Poison => "Poison",
            Element.Electricity => "Electricity",
            _ => throw new ArgumentOutOfRangeException(nameof(element), element, null)
        };

        public static string Effect(Element element)
        {
            int first = Fight.ElementCards(element, 1);
            string tap = element == Element.Poison ? $"destroys {Count(first, "random card")}" : $"makes {Count(first, "front card")} fit yours";
            return $"{Fight.CardsPerCharge} cards in one chain fill the ring. A tap then {tap}. With {Fight.MaxCharges} rings saved up it is {Fight.ElementCards(element, Fight.MaxCharges)}.";
        }

        /// <param name="reached">See <see cref="Progress.LongestRun"/>.</param>
        public static string LongestRun(int reached) =>
            reached <= 0 ? "No run yet" : $"Longest run: {(reached > Enemies.All.Count ? $"all {Enemies.All.Count} fights!" : FightNumber(reached - 1))}";

        /// <param name="index">From 0.</param>
        public static string FightNumber(int index) => $"Fight {index + 1} of {Enemies.All.Count}";

        public static string Name(EnemyId id) => id switch
        {
            EnemyId.QueueCutter => "Queue Cutter",
            EnemyId.SalesStaff => "Sales Staff",
            EnemyId.Landlord => "Landlord",
            EnemyId.TrafficOfficer => "Traffic Officer",
            EnemyId.AngryCustomer => "Angry Customer",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        /// <summary>What there is to know before the fight.</summary>
        public static string About(EnemyId id) => id switch
        {
            EnemyId.QueueCutter => "Was here first. Always.",
            EnemyId.SalesStaff => "Can I help you? Can I? Can I?",
            EnemyId.Landlord => "The rent is due. Again.",
            EnemyId.TrafficOfficer => "You were going too fast.",
            EnemyId.AngryCustomer => "Has not kept the receipt.",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        /// <summary>What the enemy says about the end of the run.</summary>
        public static string LastWord(EnemyId id, bool isBeaten) => isBeaten ? "I want a refund!" : id switch
        {
            EnemyId.QueueCutter => "Get in line!",
            EnemyId.SalesStaff => "Please come again!",
            EnemyId.Landlord => "The rent was due!",
            EnemyId.TrafficOfficer => "Nothing to see here!",
            EnemyId.AngryCustomer => "One star!",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        public static string Name(SkillId id) => id switch
        {
            SkillId.Smash => "Smash",
            SkillId.AnyCard => "Any Card",
            SkillId.Headbutt => "Headbutt",
            SkillId.ShuffleAndHope => "Shuffle and Hope",
            SkillId.Plaster => "Plaster",
            SkillId.BackDoor => "Back Door",
            SkillId.ThrownSlipper => "Thrown Slipper",
            SkillId.ExpiredMilk => "Expired Milk",
            SkillId.ShockingDoorHandle => "Shocking Door Handle",
            SkillId.CoffeeFortune => "Coffee Fortune",
            SkillId.UncoveredSneeze => "Uncovered Sneeze",
            SkillId.ForkInTheSocket => "Fork in the Socket",
            SkillId.Vaccine => "Vaccine",
            SkillId.DetoxTea => "Detox Tea",
            SkillId.JumpStart => "Jump-start",
            SkillId.Peek => "Peek",
            SkillId.MicrowavedFish => "Microwaved Fish",
            SkillId.FakeCharger => "Fake Charger",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        /// <param name="amount">What the skill does for this hero, see <see cref="Run.AmountOf"/>.</param>
        public static string Effect(SkillId id, int amount) => id switch
        {
            SkillId.Smash => "Destroy a card you pick.",
            SkillId.AnyCard => "The next card you take can be anything, until you draw.",
            SkillId.Headbutt => "Destroy the front card of the longest column that is not locked.",
            SkillId.ShuffleAndHope => "All front cards get new numbers.",
            SkillId.Plaster => $"Heal {amount}.",
            SkillId.BackDoor => "Send a front card to the back of its column.",
            SkillId.ThrownSlipper => $"Destroy a card you pick. A charging enemy waits {Count(amount, "more turn")}.",
            SkillId.ExpiredMilk => $"Destroy the front {Count(amount, "card")} of a column.",
            SkillId.ShockingDoorHandle => "Destroy a card you pick. " + (amount == 1 ? "1 card under it changes to fit your card." : $"{amount} cards under it change so that you can take both."),
            SkillId.CoffeeFortune => $"See the enemy's next {Count(amount, "card")}.",
            SkillId.UncoveredSneeze => "Destroy a card and the front cards beside it" + (amount > 0 ? $", and {Count(amount, "random card")}." : "."),
            SkillId.ForkInTheSocket => amount == 1 ? "1 front card changes to fit your card." : $"{amount} front cards change so that you can take them one after another.",
            SkillId.Vaccine => $"Get {amount} armor. The next enemy card with no damage on it does nothing.",
            SkillId.DetoxTea => $"Heal {Skills.FreeHeal} and destroy {Count(amount, "random card")}.",
            SkillId.JumpStart => $"Get {amount} of each other energy.",
            SkillId.Peek => "Turn over the card behind every front card.",
            SkillId.MicrowavedFish => $"Destroy {Count(amount, "random card")}.",
            SkillId.FakeCharger => amount > 0 ? "Get a new card that fits a front card. Your chain goes on." : "Get a new card. Your chain goes on.",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        public static string Name(EnemyCard card) => card.Id switch
        {
            "QuickQuestion" => "Just one quick question",
            "HereFirst" => "I was here first",
            "SavedMyPlace" => "My friend saved my place",
            "SuitsYou" => "It suits you",
            "NeedABag" => "Need a bag?",
            "CanIHelp" => "Can I help you?",
            "OfferEndsToday" => "Offer ends today",
            "RentDay" => "Rent day",
            "RentIncrease" => "Rent increase",
            "SonMovesIn" => "My son is moving in",
            "DepositDeduction" => "Deposit deduction",
            "NailInTheWall" => "You put a nail in the wall",
            "RedLight" => "Red light",
            "RoadClosed" => "Road closed",
            "Ticket" => "Ticket",
            "PullOver" => "Pull over",
            "SpeedCamera" => "Speed camera",
            "GetTheManager" => "Get me the manager",
            "LostTheReceipt" => "I lost the receipt",
            "PostAboutThis" => "I will post about this",
            "IAmTheCustomer" => "I am the customer",
            "BoughtAYearAgo" => "I bought it a year ago",
            "ExchangeThis" => "Exchange this",
            "Unbelievable" => "Unbelievable",
            _ => throw new ArgumentOutOfRangeException(nameof(card), card.Id, null)
        };

        /// <param name="bonus">Extra damage of its hit.</param>
        public static string Effect(EnemyCard card, int bonus)
        {
            int damage = card.Damage + bonus;
            return card.Effect switch
            {
                EnemyEffect.Damage => $"{damage} damage",
                EnemyEffect.DamageAfterLongChain => $"{damage} damage if your chain is longer than {Fight.LongChain}",
                EnemyEffect.GoldOrDamage => $"{card.Amount} gold or {damage} damage",
                EnemyEffect.TakeGold => $"Takes {card.Amount} gold",
                EnemyEffect.BanSkills => SkillBan(card.Amount),
                EnemyEffect.AddCards => $"Adds {Count(card.Amount, "card")}",
                EnemyEffect.TakeEnergy => $"Takes {card.Amount} of your highest energy",
                EnemyEffect.NextHitStronger => $"The next hit does {card.Amount} more damage",
                EnemyEffect.LockColumn => $"Locks a column for {Count(card.Amount, "turn")}",
                EnemyEffect.NewNumbers => "All front cards get new numbers",
                _ => throw new ArgumentOutOfRangeException(nameof(card), card.Effect, null)
            };
        }

        private static string Count(int amount, string thing) => amount == 1 ? $"1 {thing}" : $"{amount} {thing}s";
    }
}

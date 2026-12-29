using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>The enemies in the order they are met.</summary>
    public static class Enemies
    {
        public static IReadOnlyList<EnemyDefinition> All { get; } = new[]
        {
            new EnemyDefinition(EnemyId.QueueCutter, 5, 20,
                new EnemyCard("QuickQuestion", EnemyEffect.Damage, damage: 1, copies: 2),
                new EnemyCard("HereFirst", EnemyEffect.BanSkills, amount: 1),
                new EnemyCard("SavedMyPlace", EnemyEffect.AddCards, amount: 1)),
            new EnemyDefinition(EnemyId.SalesStaff, 6, 27,
                new EnemyCard("SuitsYou", EnemyEffect.Damage, damage: 2, copies: 2),
                new EnemyCard("NeedABag", EnemyEffect.TakeGold, amount: 2),
                new EnemyCard("CanIHelp", EnemyEffect.TakeEnergy, amount: 2),
                new EnemyCard("OfferEndsToday", EnemyEffect.Damage, damage: 5, wait: 2)),
            new EnemyDefinition(EnemyId.Landlord, 6, 30,
                new EnemyCard("RentDay", EnemyEffect.GoldOrDamage, amount: 4, damage: 5, wait: 2),
                new EnemyCard("RentIncrease", EnemyEffect.NextHitStronger, amount: 2),
                new EnemyCard("SonMovesIn", EnemyEffect.LockColumn, amount: 2),
                new EnemyCard("DepositDeduction", EnemyEffect.TakeEnergy, amount: 2),
                new EnemyCard("NailInTheWall", EnemyEffect.Damage, damage: 3, copies: 2)),
            new EnemyDefinition(EnemyId.TrafficOfficer, 7, 38,
                new EnemyCard("RedLight", EnemyEffect.BanSkills, amount: 1),
                new EnemyCard("RoadClosed", EnemyEffect.LockColumn, amount: 2),
                new EnemyCard("Ticket", EnemyEffect.GoldOrDamage, amount: 4, damage: 4, wait: 2),
                new EnemyCard("PullOver", EnemyEffect.Damage, damage: 3, copies: 3),
                new EnemyCard("SpeedCamera", EnemyEffect.DamageAfterLongChain, damage: 4, wait: 1)),
            new EnemyDefinition(EnemyId.AngryCustomer, 7, 42,
                new EnemyCard("GetTheManager", EnemyEffect.NextHitStronger, amount: 2),
                new EnemyCard("LostTheReceipt", EnemyEffect.TakeGold, amount: 3),
                new EnemyCard("PostAboutThis", EnemyEffect.BanSkills, amount: 1),
                new EnemyCard("IAmTheCustomer", EnemyEffect.Damage, damage: 6, wait: 2),
                new EnemyCard("BoughtAYearAgo", EnemyEffect.AddCards, amount: 7, wait: 2),
                new EnemyCard("ExchangeThis", EnemyEffect.NewNumbers),
                new EnemyCard("Unbelievable", EnemyEffect.Damage, damage: 3))
        };

        /// <summary>Every card once, in the order of the enemies.</summary>
        public static IReadOnlyList<string> CardIds { get; } = All.SelectMany(enemy => enemy.Deck).Select(card => card.Id).Distinct().ToArray();
    }
}

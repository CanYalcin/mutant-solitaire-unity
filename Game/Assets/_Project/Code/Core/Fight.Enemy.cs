using System;

namespace Game.Core
{
    public sealed partial class Fight
    {
        private void PlayEnemyTurn()
        {
            EnemyCard card = Enemy.Deck[0];
            Add(new FightEvent(FightEventKind.EnemyPlayed, enemyCard: card));
            Hurt(card.Damage);
        }

        private void Hurt(int damage)
        {
            int before = Health;
            Health = Math.Max(0, Health - damage);
            Add(new FightEvent(FightEventKind.Hurt, amount: before - Health, before: before, after: Health));
            if (Health > 0)
                return;
            Outcome = Outcome.Lost;
            Add(new FightEvent(FightEventKind.FightLost));
        }
    }
}

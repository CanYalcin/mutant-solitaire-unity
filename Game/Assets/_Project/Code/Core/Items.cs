namespace Game.Core
{
    /// <summary>Every item works by itself at the start of a fight.</summary>
    public enum ItemId
    {
        BluntBreadKnife,
        BrokenSelfieStick,
        HalfEatenChocolateHeart,
        LadderedStocking,
        LastToiletRoll,
        DoNotDisturbSign
    }

    public sealed partial class Fight
    {
        public const int ItemEnergy = 2;
        public const int ItemArmor = 4;

        private void Use(ItemId item)
        {
            Add(new FightEvent(FightEventKind.ItemUsed, id: (int)item));
            switch (item)
            {
                case ItemId.BluntBreadKnife:
                    GainEnergy(CardType.Sword, ItemEnergy);
                    break;
                case ItemId.BrokenSelfieStick:
                    GainEnergy(CardType.Staff, ItemEnergy);
                    break;
                case ItemId.HalfEatenChocolateHeart:
                    GainEnergy(CardType.Heart, ItemEnergy);
                    break;
                case ItemId.LadderedStocking:
                    GainEnergy(CardType.Mask, ItemEnergy);
                    break;
                case ItemId.LastToiletRoll:
                    GainArmor(ItemArmor);
                    break;
                case ItemId.DoNotDisturbSign:
                    m_SkippedTurns++;
                    break;
            }
        }
    }
}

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
        private const int k_ItemEnergy = 2;
        private const int k_ItemArmor = 4;

        private void Use(ItemId item)
        {
            Add(new FightEvent(FightEventKind.ItemUsed, id: (int)item));
            switch (item)
            {
                case ItemId.BluntBreadKnife:
                    GainEnergy(CardType.Sword, k_ItemEnergy);
                    break;
                case ItemId.BrokenSelfieStick:
                    GainEnergy(CardType.Staff, k_ItemEnergy);
                    break;
                case ItemId.HalfEatenChocolateHeart:
                    GainEnergy(CardType.Heart, k_ItemEnergy);
                    break;
                case ItemId.LadderedStocking:
                    GainEnergy(CardType.Mask, k_ItemEnergy);
                    break;
                case ItemId.LastToiletRoll:
                    GainArmor(k_ItemArmor);
                    break;
                case ItemId.DoNotDisturbSign:
                    m_SkippedTurns++;
                    break;
            }
        }
    }
}

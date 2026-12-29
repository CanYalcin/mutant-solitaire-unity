namespace Game.Runtime
{
    /// <summary>What a bubble says until it has been followed once. The numbers are saved, so they never change.</summary>
    public enum Tip
    {
        /// <summary>Only after a wrong card, in the first fight of the first run.</summary>
        OneHigherOrLower = 0,
        Draw = 1,
        ReadSkill = 2,
        UseSkill = 3
    }
}

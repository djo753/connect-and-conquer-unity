namespace CC.Core
{
    /// <summary>
    /// The six power-ups from engine.js POWERUPS. The string keys map as:
    /// blast→Blast, chain→Reach, freeze→Freeze, multi→Free, healdot→Mend, life→Heart.
    /// Labels/blurbs/glyphs/colors live in the View (Core stays presentation-free).
    /// </summary>
    public enum PowerUpType
    {
        Blast,  // clears threats around the dot
        Reach,  // +2 chain length this gesture (engine key "chain")
        Freeze, // stops threat growth ~4s
        Free,   // spends no activation (engine key "multi")
        Mend,   // refills the weakest dot (engine key "healdot")
        Heart   // restores one life (engine key "life")
    }

    public static class PowerUps
    {
        public static readonly PowerUpType[] All =
        {
            PowerUpType.Blast, PowerUpType.Reach, PowerUpType.Freeze,
            PowerUpType.Free, PowerUpType.Mend, PowerUpType.Heart
        };
    }
}

namespace CC.Core
{
    public enum ThreatPhase
    {
        Grow,  // age < growTime
        Shake, // growTime <= age < growTime + shakeTime
        Pop    // age >= growTime + shakeTime  (explodes -> costs a life)
    }

    /// <summary>
    /// A growing threat. Port of the engine.js threat object (engine.js:141) plus the
    /// threatRadius / threatPhaseName helpers (engine.js:147-155). Radii are in cell units.
    /// </summary>
    public sealed class Threat
    {
        public int Id;
        public float X, Y;     // cell-unit center
        public float Age;      // seconds alive (only advances while not frozen)
        public bool Reward;    // gold threat -> drops a seed when sliced
        public float MinR, MaxR;
        public float Wobble;   // blob wobble seed (View)
        public bool Dead;      // killed/exploded, now playing the pop-out
        public float Popping;  // 1 -> 0 death animation timer

        public float Radius(GameConfig c)
        {
            if (Age < c.GrowTime) return MathK.Lerp(MinR, MaxR, Age / c.GrowTime);
            return MaxR;
        }

        public ThreatPhase PhaseAt(GameConfig c)
        {
            if (Age < c.GrowTime) return ThreatPhase.Grow;
            if (Age < c.GrowTime + c.ShakeTime) return ThreatPhase.Shake;
            return ThreatPhase.Pop;
        }
    }
}

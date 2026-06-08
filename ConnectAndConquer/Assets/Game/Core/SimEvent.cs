namespace CC.Core
{
    /// <summary>
    /// One-shot moments the sim emits for the View to turn into cosmetics
    /// (particles, floating text, toasts, overlays). Persistent state (dots, threats,
    /// lives, shake/flash) is read directly off the Simulation each frame instead.
    /// The sim is colorless and string-free: the View owns all palettes and labels.
    /// </summary>
    public enum SimEventKind
    {
        ThreatKilled,   // sliced by the chain/blast. Flag = was a reward (dropped a seed)
        ThreatBurst,    // a threat reached Pop and exploded on its own
        DotPlanted,     // a seed was planted
        DotArmed,       // a power-up was dropped onto a dot
        DotSpent,       // a dot ran out of activations and was removed
        DotMended,      // Mend refilled a dot
        LifeLost,       // a life was lost (drives the damage flash)
        Healed,         // Heart restored lives. Count = number restored
        ComboCount,     // "+N" kills text at Pos. Count = N, Flag = big
        ComboWord,      // "NICE/HUGE/..." centered. Count = N, Flag = big
        Ring,           // expanding ring at Pos with Radius (Blast)
        FreezeStarted,  // freeze power-up fired
        ChainCapGrew,   // periodic chain cap +Count
        PowerUpGranted, // a free power-up was granted. Pu = which
        ChainResolved,  // a chain fired. Points = the polyline (afterglow)
        GameEnded       // Stats carries the run summary. Flag = won
    }

    public struct RunStats
    {
        public float Elapsed;
        public int Lives;
        public int MaxChain;
    }

    public struct SimEvent
    {
        public SimEventKind Kind;
        public Vec2 Pos;
        public int Count;
        public float Radius;
        public bool Flag;
        public PowerUpType Pu;
        public Vec2[] Points;
        public RunStats Stats;
    }
}

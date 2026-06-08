namespace CC.Core
{
    /// <summary>
    /// A planted "buddy". Port of the engine.js dot object (engine.js:119). Position
    /// is stored in cell units; `Id` is stable so the View can pool/reconcile views
    /// across frames even as dots are added/removed.
    /// </summary>
    public sealed class Dot
    {
        public int Id;
        public int C, R;          // grid cell
        public float X, Y;        // cell-unit center
        public int Act, Max;      // activation pips remaining / total
        public PowerUpType? Pu;   // armed power-up, if any
        public float Phase;       // bob animation seed (View)
        public float Pop;         // 0..1 pop pulse (View)
        public float UsedFx;      // "just spent" flash (View)
        public bool Free;         // transient: this resolve spends no activation
    }
}

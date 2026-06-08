namespace CC.Core
{
    /// <summary>
    /// Injectable randomness so a run is reproducible in tests. Replaces every
    /// Math.random() call in engine.js.
    /// </summary>
    public interface IRandom
    {
        /// <summary>Returns a value in [0, 1).</summary>
        float NextFloat();
    }
}

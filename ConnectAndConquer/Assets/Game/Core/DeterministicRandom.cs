namespace CC.Core
{
    /// <summary>
    /// Seedable xorshift32 PRNG. Deterministic across platforms (no dependency on
    /// UnityEngine.Random or System.Random internals), which lets EditMode tests
    /// assert exact outcomes for a given seed.
    /// </summary>
    public sealed class DeterministicRandom : IRandom
    {
        private uint _s;

        public DeterministicRandom(uint seed)
        {
            _s = seed == 0u ? 0x9E3779B9u : seed;
        }

        public float NextFloat()
        {
            _s ^= _s << 13;
            _s ^= _s >> 17;
            _s ^= _s << 5;
            // top-24-bit mantissa -> [0, 1)
            return (_s & 0xFFFFFFu) / (float)0x1000000;
        }
    }
}

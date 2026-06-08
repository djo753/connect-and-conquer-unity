namespace CC.Core
{
    /// <summary>
    /// Tiny engine-agnostic 2D vector used throughout the simulation. The View
    /// layer converts these (in cell units, y-down like the original canvas) into
    /// Unity world space in exactly one place.
    /// </summary>
    public struct Vec2
    {
        public float X;
        public float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }
    }
}

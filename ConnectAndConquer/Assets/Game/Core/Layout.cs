namespace CC.Core
{
    /// <summary>
    /// Field dimensions in cell units. `Cols` is fixed at 8 like engine.js; `Rows`
    /// and the HUD-reserved margins are computed by the View from the camera aspect
    /// and passed in. Threat spawns and dot planting respect these margins so nothing
    /// lands under the top/bottom HUD.
    /// </summary>
    public sealed class Layout
    {
        public int Cols = 8;
        public int Rows = 16;
        public float TopMargin = 1.6f; // cells reserved at top (~engine topMargin/cell)
        public float BotMargin = 2.2f; // cells reserved at bottom (~engine botMargin/cell)

        public Layout() { }

        public Layout(int cols, int rows, float topMargin, float botMargin)
        {
            Cols = cols;
            Rows = rows;
            TopMargin = topMargin;
            BotMargin = botMargin;
        }
    }
}

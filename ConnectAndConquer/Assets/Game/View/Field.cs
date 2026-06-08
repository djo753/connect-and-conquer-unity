using UnityEngine;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// The one and only place the y-down simulation grid (cell units, like the original
    /// canvas) is mapped to Unity world space (y-up). 1 cell = 1 world unit; the field
    /// is centered on the origin so the ortho camera at (0,0) frames it exactly.
    ///
    /// cols is fixed at 8 (engine.js); rows is derived from the camera aspect so cells
    /// stay square and the 8-wide field fills the screen width:
    ///   orthoSize = rows/2,  rows = round(cols / aspect).
    /// </summary>
    public sealed class Field
    {
        public readonly Layout Layout;
        public int Cols => Layout.Cols;
        public int Rows => Layout.Rows;

        public Field(Layout layout) { Layout = layout; }

        /// <summary>Build a Field + the ortho size for a given screen aspect (w/h).</summary>
        public static Field ForAspect(float aspect, out float orthoSize, int cols = 8,
                                      float topMarginCells = 1.6f, float botMarginCells = 2.2f)
        {
            if (aspect <= 0f) aspect = 0.5f;
            int rows = Mathf.Max(8, Mathf.RoundToInt(cols / aspect));
            orthoSize = rows * 0.5f;
            return new Field(new Layout(cols, rows, topMarginCells, botMarginCells));
        }

        /// <summary>Cell-space point (sim units, y-down) -> Unity world (y-up), centered.</summary>
        public Vector3 CellToWorld(float cx, float cy, float z = 0f)
        {
            return new Vector3(cx - Cols * 0.5f, Rows * 0.5f - cy, z);
        }

        public Vector3 CellToWorld(Vec2 p, float z = 0f) => CellToWorld(p.X, p.Y, z);

        /// <summary>Unity world (y-up) -> cell-space point (sim units, y-down).</summary>
        public Vec2 WorldToCell(Vector3 world)
        {
            return new Vec2(world.x + Cols * 0.5f, Rows * 0.5f - world.y);
        }
    }
}

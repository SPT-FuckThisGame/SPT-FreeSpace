using System;
using System.Collections.Generic;
using SPTFreeSpace.Configuration;

namespace SPTFreeSpace.UI;

// Tile-local coordinates, measured rightward/downward from the top-left.
internal readonly struct OverlayBounds
{
    internal OverlayBounds(float left, float top, float width, float height)
    {
        Left = left;
        Top = top;
        Right = left + width;
        Bottom = top + height;
    }

    internal float Left { get; }
    internal float Top { get; }
    internal float Right { get; }
    internal float Bottom { get; }
    internal float Width => Right - Left;
    internal float Height => Bottom - Top;

    internal bool IsValid =>
        IsFinite(Left) && IsFinite(Top) && IsFinite(Right) && IsFinite(Bottom) &&
        Width > 0f && Height > 0f;

    private static bool IsFinite(float value) =>
        !float.IsNaN(value) && !float.IsInfinity(value);
}

internal static class CounterPlacement
{
    internal const float Inset = 3f;
    internal const float Clearance = 2f;
    internal const float LabelHeight = 16f;

    /// <summary>
    /// Obstacles this thin in either dimension are outline strokes (e.g. EFT's
    /// wishlist border edges), not content; the counter may sit over them.
    /// </summary>
    internal const float HairlineThickness = 3f;

    internal static bool TryPlace(
        float tileWidth,
        float tileHeight,
        float preferredWidth,
        CounterCorner corner,
        IReadOnlyList<OverlayBounds> obstacles,
        out OverlayBounds placement)
    {
        placement = default;
        var tile = new OverlayBounds(0f, 0f, tileWidth, tileHeight);
        float width = Math.Min(preferredWidth, tileWidth - 2f * Inset);
        float left = corner == CounterCorner.TopRight ? tileWidth - Inset - width : Inset;
        float top = Inset;

        if (!tile.IsValid || !new OverlayBounds(left, top, width, LabelHeight).IsValid)
        {
            return false;
        }

        // Each collision moves strictly below an obstacle. Restart the scan so
        // stacked/overlapping elements are handled independently of their order.
        for (int pass = 0; pass <= obstacles.Count; pass++)
        {
            if (top + LabelHeight > tileHeight - Inset)
            {
                return false;
            }

            bool obstructed = false;
            for (int index = 0; index < obstacles.Count; index++)
            {
                OverlayBounds obstacle = obstacles[index];
                if (!obstacle.IsValid ||
                    obstacle.Width <= HairlineThickness ||
                    obstacle.Height <= HairlineThickness ||
                    left >= obstacle.Right + Clearance ||
                    left + width <= obstacle.Left - Clearance ||
                    top >= obstacle.Bottom + Clearance ||
                    top + LabelHeight <= obstacle.Top - Clearance)
                {
                    continue;
                }

                top = obstacle.Bottom + Clearance;
                obstructed = true;
                break;
            }

            if (!obstructed)
            {
                placement = new OverlayBounds(left, top, width, LabelHeight);
                return true;
            }
        }

        return false;
    }
}

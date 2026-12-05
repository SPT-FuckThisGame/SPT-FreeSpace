using NUnit.Framework;
using SPTFreeSpace.Configuration;
using SPTFreeSpace.UI;

namespace SPTFreeSpace.Tests;

internal sealed class CounterPlacementTests
{
    [TestCase(CounterCorner.TopLeft, 3f)]
    [TestCase(CounterCorner.TopRight, 67f)]
    public void EmptyCornerUsesSelectedEdge(CounterCorner corner, float expectedLeft)
    {
        Assert.That(CounterPlacement.TryPlace(
            100f, 60f, 30f, corner, Array.Empty<OverlayBounds>(), out OverlayBounds result), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Left, Is.EqualTo(expectedLeft));
            Assert.That(result.Top, Is.EqualTo(3f));
            Assert.That(result.Width, Is.EqualTo(30f));
            Assert.That(result.Height, Is.EqualTo(16f));
        });
    }

    [TestCase(CounterCorner.TopLeft, 3f)]
    [TestCase(CounterCorner.TopRight, 3f)]
    public void WishlistOutlineEdgesDoNotBlockSmallTile(CounterCorner corner, float expectedTop)
    {
        // 64x64 tile with EFT's four 1 px wishlist border edges inset by 1 px.
        var obstacles = new[]
        {
            new OverlayBounds(1f, 1f, 1f, 62f),
            new OverlayBounds(1f, 1f, 62f, 1f),
            new OverlayBounds(62f, 1f, 1f, 62f),
            new OverlayBounds(1f, 62f, 62f, 1f)
        };

        Assert.That(CounterPlacement.TryPlace(
            64f, 64f, 22f, corner, obstacles, out OverlayBounds result), Is.True);
        Assert.That(result.Top, Is.EqualTo(expectedTop));
    }

    [TestCase(CounterCorner.TopLeft)]
    [TestCase(CounterCorner.TopRight)]
    public void FullWidthTagMovesCounterBelowItsActualBottom(CounterCorner corner)
    {
        var obstacles = new[] { new OverlayBounds(0f, 0f, 100f, 24f) };

        Assert.That(CounterPlacement.TryPlace(
            100f, 60f, 30f, corner, obstacles, out OverlayBounds result), Is.True);
        Assert.That(result.Top, Is.EqualTo(26f));
    }

    [TestCase(CounterCorner.TopLeft, 3f)]
    [TestCase(CounterCorner.TopRight, 16f)]
    public void RightAlignedItemNameOnlyDisplacesRightCounter(CounterCorner corner, float expectedTop)
    {
        var obstacles = new[] { new OverlayBounds(60f, 2f, 37f, 12f) };

        Assert.That(CounterPlacement.TryPlace(
            100f, 60f, 30f, corner, obstacles, out OverlayBounds result), Is.True);
        Assert.That(result.Top, Is.EqualTo(expectedTop));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void StackedNameAndIndicatorsAreAvoidedRegardlessOfOrder(bool reverse)
    {
        var obstacles = new[]
        {
            new OverlayBounds(60f, 0f, 40f, 14f),
            new OverlayBounds(80f, 17f, 17f, 12f),
            new OverlayBounds(60f, 30f, 40f, 9f)
        };
        if (reverse)
        {
            Array.Reverse(obstacles);
        }

        Assert.That(CounterPlacement.TryPlace(
            100f, 80f, 30f, CounterCorner.TopRight, obstacles, out OverlayBounds result), Is.True);
        Assert.That(result.Top, Is.EqualTo(41f));
    }

    [Test]
    public void IndicatorBelowFreeCornerDoesNotPushCounterDown()
    {
        var obstacles = new[] { new OverlayBounds(70f, 40f, 20f, 15f) };

        Assert.That(CounterPlacement.TryPlace(
            100f, 60f, 30f, CounterCorner.TopRight, obstacles, out OverlayBounds result), Is.True);
        Assert.That(result.Top, Is.EqualTo(3f));
    }

    [Test]
    public void UsesFirstAvailableGapInsteadOfMovingBelowAllElements()
    {
        var obstacles = new[]
        {
            new OverlayBounds(0f, 0f, 100f, 12f),
            new OverlayBounds(0f, 35f, 100f, 20f)
        };

        Assert.That(CounterPlacement.TryPlace(
            100f, 60f, 30f, CounterCorner.TopRight, obstacles, out OverlayBounds result), Is.True);
        Assert.That(result.Top, Is.EqualTo(14f));
    }

    [Test]
    public void ReservesClearanceEvenForNearlyAdjacentIndicator()
    {
        var obstacles = new[] { new OverlayBounds(50f, 0f, 16f, 14f) };

        Assert.That(CounterPlacement.TryPlace(
            100f, 60f, 30f, CounterCorner.TopRight, obstacles, out OverlayBounds result), Is.True);
        Assert.That(result.Top, Is.EqualTo(16f));
    }

    [TestCase(CounterCorner.TopLeft)]
    [TestCase(CounterCorner.TopRight)]
    public void NarrowTileConstrainsLabelToTileInterior(CounterCorner corner)
    {
        Assert.That(CounterPlacement.TryPlace(
            40f, 60f, 90f, corner, Array.Empty<OverlayBounds>(), out OverlayBounds result), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Left, Is.EqualTo(3f));
            Assert.That(result.Right, Is.EqualTo(37f));
        });
    }

    [Test]
    public void NoRoomHidesCounterRatherThanClampingItOverNativeText()
    {
        var obstacles = new[] { new OverlayBounds(0f, 0f, 100f, 44f) };

        Assert.That(CounterPlacement.TryPlace(
            100f, 60f, 30f, CounterCorner.TopRight, obstacles, out _), Is.False);
    }

    [Test]
    public void RemovingObstaclesRestoresCornerWithoutRebinding()
    {
        var obstacles = new List<OverlayBounds> { new OverlayBounds(60f, 0f, 40f, 14f) };
        CounterPlacement.TryPlace(100f, 60f, 30f, CounterCorner.TopRight, obstacles, out OverlayBounds blocked);
        obstacles.Clear();
        CounterPlacement.TryPlace(100f, 60f, 30f, CounterCorner.TopRight, obstacles, out OverlayBounds clear);

        Assert.Multiple(() =>
        {
            Assert.That(blocked.Top, Is.EqualTo(16f));
            Assert.That(clear.Top, Is.EqualTo(3f));
        });
    }

    [Test]
    public void InvalidObstacleBoundsAreIgnored()
    {
        var obstacles = new[]
        {
            new OverlayBounds(float.NaN, 0f, 100f, 30f),
            new OverlayBounds(0f, 0f, float.PositiveInfinity, 30f),
            new OverlayBounds(0f, 0f, 100f, -1f)
        };

        Assert.That(CounterPlacement.TryPlace(
            100f, 60f, 30f, CounterCorner.TopRight, obstacles, out OverlayBounds result), Is.True);
        Assert.That(result.Top, Is.EqualTo(3f));
    }

    [TestCase(6f, 60f, 30f)]
    [TestCase(100f, 21f, 30f)]
    [TestCase(float.NaN, 60f, 30f)]
    [TestCase(100f, float.PositiveInfinity, 30f)]
    [TestCase(100f, 60f, float.NaN)]
    [TestCase(100f, 60f, 0f)]
    public void InvalidOrTooSmallDimensionsCannotPlaceCounter(float width, float height, float preferredWidth)
    {
        Assert.That(CounterPlacement.TryPlace(
            width, height, preferredWidth, CounterCorner.TopRight, Array.Empty<OverlayBounds>(), out _), Is.False);
    }
}

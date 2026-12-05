using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using SPTFreeSpace.Capacity;
using SPTFreeSpace.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SPTFreeSpace.UI;

internal sealed class FreeSpaceOverlay : MonoBehaviour
{
    internal const string OverlayObjectName = "SPT-FreeSpace.Overlay";

    private TextMeshProUGUI _label = null!;
    private TextMeshProUGUI? _tagLabel;
    private Image? _tagBackground;
    private readonly Vector3[] _corners = new Vector3[4];
    private readonly List<Graphic> _graphics = new List<Graphic>();
    private readonly List<OverlayBounds> _obstacles = new List<OverlayBounds>();
    private readonly List<Graphic> _obstacleSources = new List<Graphic>();
    private GridItemView? _view;
    private CompoundItem? _container;
    private ItemController? _bindController;
    private IItemOwner? _bindOwner;
    private CapacityResult? _lastResult;
    private CapacityDisplayMode? _lastDisplayMode;
    private bool _bindingStale;
    private bool _placementBlocked;
    private float _lastLoggedTop = float.NaN;

    internal void Initialize(
        TextMeshProUGUI label,
        TextMeshProUGUI? tagLabel,
        Image? tagBackground)
    {
        _label = label;
        _tagLabel = tagLabel;
        _tagBackground = tagBackground;
        HideAndClear();
    }

    internal void Bind(
        GridItemView view,
        CompoundItem container,
        ItemController bindController,
        IItemOwner bindOwner)
    {
        HideAndClear();

        if (!ItemGridAdapter.HasGridCapacity(container) ||
            !PlayerOwnership.IsPlayerOwned(bindController, bindOwner))
        {
            return;
        }

        _view = view;
        _container = container;
        _bindController = bindController;
        _bindOwner = bindOwner;
        _lastResult = null;
        _lastDisplayMode = null;
        _label.enabled = false;
        transform.SetAsLastSibling();
        UpdateLayout();
        Plugin.RefreshService?.Register(this);

        if (DebugEnabled)
        {
            Plugin.Log.LogInfo(
                $"Bind item {container.Id} to view {view.GetInstanceID()} " +
                $"(view active {view.gameObject.activeInHierarchy}).");
        }
    }

    internal void Refresh(
        ContainerCapacityCalculator<CompoundItem> calculator,
        CapacityCalculationContext context)
    {
        try
        {
            if (!IsCurrentBindingLive())
            {
                if (_view == null)
                {
                    HideAndClear();
                    return;
                }

                // A failed check while the tile still exists can be transient (EFT
                // reuses or re-shows tiles around the bind postfix). Dropping the
                // registration here left counters blank until the next rebind, so
                // hide, keep the binding, and re-check on the next refresh.
                if (!_bindingStale)
                {
                    _bindingStale = true;
                    if (DebugEnabled)
                    {
                        Plugin.Log.LogInfo(
                            $"Item {_container?.Id ?? "null"} on view {_view.GetInstanceID()} " +
                            $"is not live: {DescribeBindingFailure()}.");
                    }
                }

                HideLabelAndInvalidate();
                return;
            }

            if (_bindingStale)
            {
                _bindingStale = false;
                if (DebugEnabled)
                {
                    Plugin.Log.LogInfo(
                        $"Item {_container!.Id} on view {_view!.GetInstanceID()} is live again.");
                }
            }

            if (!Plugin.Settings.Enabled.Value)
            {
                HideLabelAndInvalidate();
                return;
            }

            if (ItemGridAdapter.IsFoldedContainer(_container))
            {
                HideLabelAndInvalidate();
                return;
            }

            CapacityResult result = calculator.Calculate(_container!, context);
            CapacityDisplayMode displayMode = Plugin.Settings.DisplayMode.Value;
            if (_lastResult != result || _lastDisplayMode != displayMode)
            {
                string displayText = CapacityDisplayFormatter.Format(result, displayMode);
                _label.SetText(displayText, true);
                _lastResult = result;
                _lastDisplayMode = displayMode;

                if (Plugin.Settings.DebugLogging.Value)
                {
                    Plugin.Log.LogInfo(
                        $"Item {_container!.Id}: {displayText} ({displayMode}; available/total {result})");
                }
            }

            ApplyColor(result);
            _label.enabled = true;
            transform.SetAsLastSibling();
            UpdateLayout();
        }
        catch (Exception exception)
        {
            string containerId = _container?.Id ?? "unknown";
            HideAndClear();
            Plugin.ThrottledLog.Error(
                $"overlay-refresh-{containerId}",
                $"Failed to refresh free-space overlay for item '{containerId}': {exception}");
        }
    }

    internal void HideAndClear()
    {
        Plugin.RefreshService?.Unregister(this);
        _view = null;
        _container = null;
        _bindController = null;
        _bindOwner = null;
        _lastResult = null;
        _lastDisplayMode = null;
        _bindingStale = false;
        _placementBlocked = false;
        _lastLoggedTop = float.NaN;

        _graphics.Clear();
        _obstacles.Clear();
        _obstacleSources.Clear();
        HideLabel();
    }

    private void HideLabelAndInvalidate()
    {
        _lastResult = null;
        _lastDisplayMode = null;
        HideLabel();
    }

    private void HideLabel()
    {
        if (_label == null)
        {
            return;
        }

        _label.text = string.Empty;
        _label.enabled = false;
        _label.color = Color.white;
    }

    private bool IsCurrentBindingLive()
    {
        return _view != null &&
               _view.gameObject.activeInHierarchy &&
               _container != null &&
               ReferenceEquals(_view.Item, _container) &&
               ItemGridAdapter.HasGridCapacity(_container) &&
               PlayerOwnership.IsPlayerOwned(_bindController, _bindOwner);
    }

    private string DescribeBindingFailure()
    {
        if (!_view!.gameObject.activeInHierarchy)
        {
            return "view inactive";
        }

        if (_container == null)
        {
            return "no container";
        }

        if (!ReferenceEquals(_view.Item, _container))
        {
            return $"view shows item {_view.Item?.Id ?? "null"}";
        }

        return ItemGridAdapter.HasGridCapacity(_container)
            ? "ownership changed"
            : "container has no grid capacity";
    }

    private static bool DebugEnabled => Plugin.Settings.DebugLogging.Value;

    private void UpdateLayout()
    {
        if (_view == null)
        {
            return;
        }

        Rect tile = _view.RectTransform.rect;
        CollectObstacles(tile);
        CounterCorner corner = Plugin.Settings.CounterCorner.Value;
        float preferredWidth = _label.GetPreferredValues(_label.text).x + 1f;
        if (!CounterPlacement.TryPlace(
                tile.width, tile.height, preferredWidth, corner, _obstacles,
                out OverlayBounds placement))
        {
            // Never force the counter over native UI when a small tile is full.
            _label.enabled = false;
            if (!_placementBlocked)
            {
                _placementBlocked = true;
                _lastLoggedTop = float.NaN;
                if (DebugEnabled)
                {
                    LogObstacles("no clear space for the counter", tile);
                }
            }

            return;
        }

        _placementBlocked = false;
        if (DebugEnabled && !Mathf.Approximately(placement.Top, _lastLoggedTop))
        {
            _lastLoggedTop = placement.Top;
            LogObstacles($"counter at top {placement.Top:F1}", tile);
        }

        bool right = corner == CounterCorner.TopRight;
        var rectTransform = (RectTransform)transform;
        var anchor = new Vector2(right ? 1f : 0f, 1f);
        rectTransform.anchorMin = anchor;
        rectTransform.anchorMax = anchor;
        rectTransform.pivot = anchor;
        rectTransform.sizeDelta = new Vector2(placement.Width, placement.Height);
        rectTransform.anchoredPosition = new Vector2(
            right ? -CounterPlacement.Inset : CounterPlacement.Inset,
            -placement.Top);
        _label.alignment = right ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
    }

    private void CollectObstacles(Rect tile)
    {
        _obstacles.Clear();
        _obstacleSources.Clear();
        _view!.GetComponentsInChildren(false, _graphics);
        foreach (Graphic graphic in _graphics)
        {
            // TMP fallback-font sub-meshes stretch over their parent text's whole
            // rect; the parent's glyph bounds already include their characters.
            if (graphic == _label || graphic is TMP_SubMeshUI || !IsVisible(graphic))
            {
                continue;
            }

            bool tagBackground = graphic == _tagBackground;
            if (tagBackground &&
                (_tagLabel == null || !IsVisible(_tagLabel) ||
                 string.IsNullOrWhiteSpace(_tagLabel.text)))
            {
                continue;
            }

            OverlayBounds bounds;
            if (graphic is TMP_Text text)
            {
                if (string.IsNullOrWhiteSpace(text.text))
                {
                    continue;
                }

                // Use the rendered glyph bounds, not a potentially tile-sized text
                // rectangle. Text changed since the last canvas rebuild (EFT or other
                // mods rewrite item names) has stale bounds; lay it out now instead of
                // reserving its full-width rect, which pushed counters down a line.
                if (text.havePropertiesChanged)
                {
                    text.ForceMeshUpdate();
                }

                Bounds textBounds = text.textBounds;
                if (textBounds.size.x > 0f && textBounds.size.y > 0f)
                {
                    Vector3 min = textBounds.min;
                    Vector3 max = textBounds.max;
                    _corners[0] = text.transform.TransformPoint(new Vector3(min.x, min.y, 0f));
                    _corners[1] = text.transform.TransformPoint(new Vector3(min.x, max.y, 0f));
                    _corners[2] = text.transform.TransformPoint(new Vector3(max.x, max.y, 0f));
                    _corners[3] = text.transform.TransformPoint(new Vector3(max.x, min.y, 0f));
                }
                else
                {
                    graphic.rectTransform.GetWorldCorners(_corners);
                }

                bounds = GetTileBounds(tile);
            }
            else
            {
                if (graphic is Text legacyText && string.IsNullOrWhiteSpace(legacyText.text))
                {
                    continue;
                }

                graphic.rectTransform.GetWorldCorners(_corners);
                bounds = GetTileBounds(tile);
                // Large graphics are tile backgrounds/item art, not corner
                // indicators. Text and the native tag strip are always reserved.
                if (!tagBackground && graphic is not Text &&
                    bounds.Width > tile.width * 0.5f && bounds.Height > tile.height * 0.5f)
                {
                    continue;
                }
            }

            _obstacles.Add(bounds);
            _obstacleSources.Add(graphic);
        }

        // Do not retain graphics belonging to a previous pooled binding.
        _graphics.Clear();
    }

    /// <summary>
    /// Debug-only: logs the chosen counter position and every obstacle with its
    /// source graphic, so displaced or hidden counters can be traced to native UI.
    /// </summary>
    private void LogObstacles(string outcome, Rect tile)
    {
        var builder = new System.Text.StringBuilder();
        builder.Append($"Item {_container?.Id ?? "null"}: {outcome} ");
        builder.Append($"(tile {tile.width:F0}x{tile.height:F0}); obstacles:");
        for (int index = 0; index < _obstacles.Count; index++)
        {
            OverlayBounds bounds = _obstacles[index];
            Graphic source = _obstacleSources[index];
            builder.Append($" [{(source == null ? "destroyed" : source.name)} ");
            builder.Append($"{bounds.Left:F1},{bounds.Top:F1} {bounds.Width:F1}x{bounds.Height:F1}]");
        }

        Plugin.Log.LogInfo(builder.ToString());
    }

    private OverlayBounds GetTileBounds(Rect tile)
    {
        float left = float.PositiveInfinity;
        float right = float.NegativeInfinity;
        float bottom = float.PositiveInfinity;
        float top = float.NegativeInfinity;
        foreach (Vector3 corner in _corners)
        {
            Vector3 local = _view!.RectTransform.InverseTransformPoint(corner);
            left = Mathf.Min(left, local.x);
            right = Mathf.Max(right, local.x);
            bottom = Mathf.Min(bottom, local.y);
            top = Mathf.Max(top, local.y);
        }

        return new OverlayBounds(left - tile.xMin, tile.yMax - top, right - left, top - bottom);
    }

    private static bool IsVisible(Graphic graphic)
    {
        return graphic.enabled && graphic.gameObject.activeInHierarchy &&
               graphic.color.a > 0f && graphic.canvasRenderer.GetAlpha() > 0f &&
               !graphic.canvasRenderer.cull;
    }

    private void ApplyColor(CapacityResult result)
    {
        if (!Plugin.Settings.FullnessColorScale.Value)
        {
            _label.color = Color.white;
            return;
        }

        CapacityColor color = CapacityFullnessColorScale.GetColor(result);
        _label.color = new Color(color.Red, color.Green, color.Blue, 1f);
    }

    private void OnDisable()
    {
        // Temporary pool deactivation is not an unbind. Hide immediately, but let
        // the central service retain this binding until rebind or destruction.
        HideLabelAndInvalidate();
        if (_container != null && DebugEnabled)
        {
            Plugin.Log.LogInfo($"Overlay for item {_container.Id} disabled.");
        }
    }

    private void OnEnable()
    {
        if (_view != null && _container != null)
        {
            Plugin.RefreshService?.Register(this);
            if (DebugEnabled)
            {
                Plugin.Log.LogInfo(
                    $"Overlay for item {_container.Id} enabled (view item " +
                    $"{_view.Item?.Id ?? "null"}).");
            }
        }
    }

    private void OnDestroy()
    {
        HideAndClear();
    }
}

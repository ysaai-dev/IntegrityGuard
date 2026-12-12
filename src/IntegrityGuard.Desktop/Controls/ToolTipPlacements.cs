using System.Windows;
using System.Windows.Controls.Primitives;

namespace IntegrityGuard.Desktop.Controls;

public static class ToolTipPlacements
{
    public const double GapBelowTarget = 6;

    public const double DefaultPopupWidthEstimate = 280;

    public static readonly CustomPopupPlacementCallback CenterBelowTargetCallback = CenterBelowTarget;

    /// <summary>Toolbar dropdowns: anchor upper-left of popup to lower-left of the button (grow right).</summary>
    public static readonly CustomPopupPlacementCallback AlignLeftBelowTargetCallback = AlignLeftBelowTarget;

    public static CustomPopupPlacement[] AlignLeftBelowTarget(Size popupSize, Size targetSize, Point offset)
    {
        var targetHeight = Math.Max(targetSize.Height, 1);
        var y = targetHeight + GapBelowTarget;
        return [new CustomPopupPlacement(new Point(0, y), PopupPrimaryAxis.Horizontal)];
    }

    public static CustomPopupPlacement[] CenterBelowTarget(Size popupSize, Size targetSize, Point offset)
    {
        var targetWidth = Math.Max(targetSize.Width, 1);
        var targetHeight = Math.Max(targetSize.Height, 1);
        var popupWidth = popupSize.Width > 1 ? popupSize.Width : DefaultPopupWidthEstimate;
        var y = targetHeight + GapBelowTarget;

        var centeredX = (targetWidth - popupWidth) / 2;
        var rightAlignedX = targetWidth - popupWidth;

        // Wide tooltip on a narrow control: prefer anchoring under that control (grow right),
        // not a large negative offset that layout often clamps toward the window edge.
        if (popupWidth > targetWidth * 1.1)
        {
            return
            [
                new CustomPopupPlacement(new Point(0, y), PopupPrimaryAxis.Horizontal),
                new CustomPopupPlacement(new Point(rightAlignedX, y), PopupPrimaryAxis.Horizontal),
                new CustomPopupPlacement(new Point(centeredX, y), PopupPrimaryAxis.Horizontal),
            ];
        }

        return
        [
            new CustomPopupPlacement(new Point(centeredX, y), PopupPrimaryAxis.Horizontal),
            new CustomPopupPlacement(new Point(0, y), PopupPrimaryAxis.Horizontal),
            new CustomPopupPlacement(new Point(rightAlignedX, y), PopupPrimaryAxis.Horizontal),
        ];
    }
}

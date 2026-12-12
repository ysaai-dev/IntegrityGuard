using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace IntegrityGuard.Desktop.Controls;

/// <summary>
/// Ensures each tooltip uses the hovered control as its placement target (not a wide parent).
/// </summary>
public static class ToolTipPlacementBehavior
{
    public static void Register()
    {
        EventManager.RegisterClassHandler(
            typeof(FrameworkElement),
            ToolTipService.ToolTipOpeningEvent,
            new ToolTipEventHandler(OnToolTipOpening),
            handledEventsToo: true);
    }

    private static void OnToolTipOpening(object sender, ToolTipEventArgs e)
    {
        if (sender is not FrameworkElement source)
        {
            return;
        }

        var element = ResolveToolTipOwner(source);
        var placement = ToolTipService.GetPlacement(element);

        if (placement is PlacementMode.Right or PlacementMode.Left or PlacementMode.Top)
        {
            ToolTipService.SetPlacementTarget(element, element);
            return;
        }

        ToolTipService.SetPlacement(element, PlacementMode.Custom);
        ToolTipService.SetPlacementTarget(element, element);
        ToolTipService.SetHorizontalOffset(element, 0);
        ToolTipService.SetVerticalOffset(element, 0);
    }

    private static FrameworkElement ResolveToolTipOwner(FrameworkElement element)
    {
        for (var current = element; current is not null; current = current.Parent as FrameworkElement)
        {
            if (HasToolTipDefined(current))
            {
                return current;
            }
        }

        return element;
    }

    private static bool HasToolTipDefined(FrameworkElement element)
    {
        var serviceTip = ToolTipService.GetToolTip(element);
        if (serviceTip is not null && !ReferenceEquals(serviceTip, DependencyProperty.UnsetValue))
        {
            return true;
        }

        return element.ToolTip is not null;
    }
}

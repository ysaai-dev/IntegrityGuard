using System.Windows;
using System.Windows.Controls;

namespace IntegrityGuard.Desktop.Controls;

public partial class FieldLabelWithHelp : UserControl
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(FieldLabelWithHelp), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty HelpTopicKeyProperty =
        DependencyProperty.Register(nameof(HelpTopicKey), typeof(string), typeof(FieldLabelWithHelp), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty LabelMarginProperty =
        DependencyProperty.Register(nameof(LabelMargin), typeof(Thickness), typeof(FieldLabelWithHelp), new PropertyMetadata(new Thickness(0, 0, 0, 4)));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string HelpTopicKey
    {
        get => (string)GetValue(HelpTopicKeyProperty);
        set => SetValue(HelpTopicKeyProperty, value);
    }

    public Thickness LabelMargin
    {
        get => (Thickness)GetValue(LabelMarginProperty);
        set => SetValue(LabelMarginProperty, value);
    }

    public FieldLabelWithHelp()
    {
        InitializeComponent();
    }
}

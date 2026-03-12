using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace TiMiniEditor;

public partial class ColorPickerWindow : Window
{
    // Paleta de cores comuns para texto em impressão térmica
    private static readonly string[] Cores =
    {
        "#000000", "#333333", "#555555", "#777777", "#999999", "#CCCCCC", "#FFFFFF",
        "#FF0000", "#CC0000", "#990000", "#FF6600", "#FF9900", "#FFCC00", "#FFFF00",
        "#00AA00", "#007700", "#004400", "#00AAAA", "#006699", "#003399", "#0000FF",
        "#6600CC", "#990099", "#CC0066", "#FF66CC", "#FF99CC", "#FFCCCC", "#CCFFCC",
    };

    public ColorPickerWindow(Color inicial)
    {
        InitializeComponent();
        ConstruirPaleta(inicial);
    }

    private void ConstruirPaleta(Color inicial)
    {
        foreach (var hex in Cores)
        {
            var cor     = Color.Parse(hex);
            var brush   = new SolidColorBrush(cor);
            var btn     = new Button
            {
                Width           = 32,
                Height          = 32,
                Margin          = new Avalonia.Thickness(2),
                Background      = brush,
                BorderThickness = new Avalonia.Thickness(cor == inicial ? 3 : 1),
                BorderBrush     = cor == inicial
                    ? new SolidColorBrush(Colors.DodgerBlue)
                    : new SolidColorBrush(Colors.Gray),
                CornerRadius    = new Avalonia.CornerRadius(3),
                Tag             = hex
            };
            btn.Click += BtnCor_Click;
            Paleta.Children.Add(btn);
        }
    }

    private void BtnCor_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string hex)
            Close(Color.Parse(hex));
    }

    private void BtnCancelar_Click(object? sender, RoutedEventArgs e) => Close(null);
}

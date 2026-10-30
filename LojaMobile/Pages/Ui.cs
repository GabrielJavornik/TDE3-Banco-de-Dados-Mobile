using Microsoft.Maui.Controls.Shapes;

namespace LojaMobile.Pages;

internal static class Ui
{
    public static readonly Color Accent = Color.FromArgb("#0D766E");
    public static readonly Color Muted = Color.FromArgb("#475467");

    public static Label Text(string text, double size = 15, bool bold = false) => new()
    {
        Text = text, FontSize = size,
        FontFamily = bold ? "OpenSansSemibold" : "OpenSansRegular",
        TextColor = Color.FromArgb("#182230"), LineBreakMode = LineBreakMode.WordWrap
    };

    public static Label Hint(string text)
    {
        var label = Text(text, 13);
        label.TextColor = Muted;
        return label;
    }

    public static Entry Field(string placeholder, string id, Keyboard? keyboard = null)
    {
        var entry = new Entry { Placeholder = placeholder, AutomationId = id,
            Keyboard = keyboard ?? Keyboard.Default, MaxLength = 100 };
        SemanticProperties.SetDescription(entry, placeholder);
        return entry;
    }

    public static VerticalStackLayout Labeled(string title, View field) => new()
    {
        Spacing = 5, Children = { Hint(title), field }
    };

    public static Border Card(params View[] views)
    {
        var stack = new VerticalStackLayout { Spacing = 12 };
        foreach (var view in views) stack.Children.Add(view);
        return new Border { Content = stack, Padding = 18, BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#E4E7EC"), StrokeShape = new RoundRectangle { CornerRadius = 18 } };
    }

    public static Button Button(string title, EventHandler clicked, bool secondary = false, bool danger = false)
    {
        var button = new Button { Text = title, FontSize = 14, MinimumHeightRequest = 48,
            Padding = new Thickness(14, 10), CornerRadius = 12 };
        if (secondary || danger)
        {
            button.BackgroundColor = danger ? Color.FromArgb("#FEF3F2") : Color.FromArgb("#F2F4F7");
            button.TextColor = danger ? Color.FromArgb("#B42318") : Accent;
        }
        button.Clicked += clicked;
        return button;
    }

    public static Grid Actions(Button first, Button second)
    {
        var grid = new Grid { ColumnSpacing = 10,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
        grid.Add(first, 0);
        grid.Add(second, 1);
        return grid;
    }

    public static Picker Picker(string title, string id) => new()
    {
        Title = title, AutomationId = id, TextColor = Color.FromArgb("#182230"),
        TitleColor = Muted, BackgroundColor = Color.FromArgb("#F2F4F7"),
        MinimumHeightRequest = 52, FontSize = 15
    };
}

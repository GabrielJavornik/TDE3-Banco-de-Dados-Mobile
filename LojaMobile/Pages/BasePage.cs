using System.Diagnostics;
using Loja.Core;

namespace LojaMobile.Pages;

public abstract class BasePage : ContentPage
{
    protected LojaSession Session { get; }
    protected VerticalStackLayout Body { get; } = new() { Spacing = 18, Padding = new Thickness(20, 24), MaximumWidthRequest = 720 };
    private readonly Label _notice = Ui.Hint("");
    private readonly ActivityIndicator _spinner = new() { Color = Ui.Accent, IsVisible = false };
    private bool _busy;

    protected BasePage(LojaSession session, string title, string subtitle)
    {
        Session = session;
        Title = title;
        var heading = Ui.Text(title, 28, true);
        SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level1);
        Body.Children.Add(heading);
        Body.Children.Add(Ui.Hint(subtitle));
        _notice.IsVisible = false;
        Body.Children.Add(_notice);
        var root = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        root.Add(_spinner, 0, 0);
        root.Add(new ScrollView { Content = Body }, 0, 1);
        Content = root;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RunAsync(RefreshAsync);
    }

    protected abstract Task RefreshAsync();

    protected async Task RunAsync(Func<Task> action)
    {
        if (_busy) return;
        _busy = true;
        Body.IsEnabled = false;
        _spinner.IsVisible = _spinner.IsRunning = true;
        try { await action(); }
        catch (RegraNegocioException ex) { await DisplayAlertAsync("Confira os dados", ex.Message, "Entendi"); }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            await DisplayAlertAsync("Não foi possível concluir", "Os dados foram preservados. Tente novamente ou reabra o aplicativo.", "Entendi");
        }
        finally
        {
            Body.IsEnabled = true;
            _spinner.IsVisible = _spinner.IsRunning = false;
            _busy = false;
        }
    }

    protected void Notice(string message)
    {
        _notice.Text = message;
        _notice.TextColor = Ui.Accent;
        _notice.IsVisible = true;
        SemanticScreenReader.Default.Announce(message);
    }

    protected Task<bool> ConfirmAsync(string message) => DisplayAlertAsync("Confirmar exclusão", message, "Excluir", "Cancelar");
}

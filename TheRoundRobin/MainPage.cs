namespace TheRoundRobin;

/// <summary>
/// The whole app is one page holding a web view. The screens, templates and sample data
/// live in Resources/Raw and are loaded from inside the app, not from the network.
/// </summary>
public class MainPage : ContentPage
{
    private readonly WebView _webView;

    public MainPage()
    {
        BackgroundColor = Colors.White;
        _webView = new WebView
        {
            Source = new UrlWebViewSource { Url = "index.html" },
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            BackgroundColor = Colors.White
        };
        Content = _webView;
    }

    /// <summary>The Android back button steps back through the app's screens before leaving it.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (_webView.CanGoBack)
        {
            _webView.GoBack();
            return true;
        }
        return base.OnBackButtonPressed();
    }
}

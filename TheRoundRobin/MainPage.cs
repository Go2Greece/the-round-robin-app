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
        _webView.HandlerChanged += OnWebViewReady;
        Content = _webView;
    }

    /// <summary>
    /// Android emulators can close the app when the web view draws through their graphics driver.
    /// On an emulator only, draw the web view in software instead. Real phones are unaffected.
    /// </summary>
    private void OnWebViewReady(object? sender, EventArgs e)
    {
#if ANDROID
        var isEmulator = Microsoft.Maui.Devices.DeviceInfo.Current.DeviceType == Microsoft.Maui.Devices.DeviceType.Virtual;
        if (isEmulator && _webView.Handler?.PlatformView is Android.Webkit.WebView native)
        {
            native.SetLayerType(Android.Views.LayerType.Software, null);
        }
#endif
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

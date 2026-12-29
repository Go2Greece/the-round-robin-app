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
        _webView.Navigating += OnNavigating;
        Content = _webView;
        Loaded += (_, _) => KeepClearOfSystemBars();
    }

    /// <summary>
    /// A link to the web opens in the phone's browser, not in here.
    ///
    /// The app is one web view showing pages loaded from inside the package, so following a
    /// link to the internet in place would replace the app with a web page and leave no way
    /// back: there is no address bar and no browser chrome, because this is not a browser.
    /// The links used to carry target="_blank" to say so, which Android's web view ignores
    /// unless the app opts into multiple windows and handles onCreateWindow - so the tap
    /// registered, nothing opened, and nothing was logged. They are ordinary links now, and
    /// anything addressed to http or https is cancelled here and handed to the system browser.
    ///
    /// Everything the app itself loads is a file:// address, which is left alone.
    /// </summary>
    private async void OnNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return;

        e.Cancel = true;
        try
        {
            await Microsoft.Maui.ApplicationModel.Browser.Default.OpenAsync(
                uri, Microsoft.Maui.ApplicationModel.BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception)
        {
            // A phone with no browser able to take the link is not a reason to crash the app.
            // The reader taps and nothing happens, which is where they already were.
        }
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

    /// <summary>
    /// Android draws the app behind the status bar and the gesture bar. Pad the page by their
    /// height so the header sits below the clock and the bottom bar sits above the gesture line.
    /// </summary>
    private void KeepClearOfSystemBars()
    {
#if ANDROID
        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        var insets = activity?.Window?.DecorView?.RootWindowInsets;
        if (activity is null || insets is null)
        {
            return;
        }

        var density = activity.Resources?.DisplayMetrics?.Density ?? 1f;
        int top;
        int bottom;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            var bars = insets.GetInsets(
                Android.Views.WindowInsets.Type.SystemBars() | Android.Views.WindowInsets.Type.DisplayCutout());
            top = bars.Top;
            bottom = bars.Bottom;
        }
        else
        {
#pragma warning disable CA1422
            top = insets.SystemWindowInsetTop;
            bottom = insets.SystemWindowInsetBottom;
#pragma warning restore CA1422
        }

        Padding = new Thickness(0, top / density, 0, bottom / density);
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

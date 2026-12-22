using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace WebViewTest;

internal sealed class MainForm : Form
{
    private readonly WebView2 _webView = new() { Dock = DockStyle.Fill };
    private readonly TextBox _address = new()
    {
        Dock = DockStyle.Fill,
        Text = "https://www.microsoft.com"
    };
    private readonly Label _status = new()
    {
        AutoEllipsis = true,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public MainForm()
    {
        Text = ".NET 10 WebView2 Test";
        MinimumSize = new Size(700, 450);
        StartPosition = FormStartPosition.CenterScreen;

        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        var toolbar = new TableLayoutPanel
        {
            ColumnCount = 4,
            Dock = DockStyle.Fill,
            Padding = new Padding(6)
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 75));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 1));

        var goButton = new Button { Dock = DockStyle.Fill, Text = "Go" };
        var sampleButton = new Button { Dock = DockStyle.Fill, Text = "Load local sample" };
        toolbar.Controls.Add(_address, 0, 0);
        toolbar.Controls.Add(goButton, 1, 0);
        toolbar.Controls.Add(sampleButton, 2, 0);

        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(_webView, 0, 1);
        layout.Controls.Add(_status, 0, 2);
        Controls.Add(layout);

        goButton.Click += (_, _) => NavigateToAddress();
        sampleButton.Click += (_, _) => LoadLocalSample();
        _address.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                NavigateToAddress();
            }
        };
        Shown += InitializeWebViewAsync;
    }

    private async void InitializeWebViewAsync(object? sender, EventArgs e)
    {
        Shown -= InitializeWebViewAsync;
        _status.Text = "Initializing WebView2...";

        try
        {
            await _webView.EnsureCoreWebView2Async();
        }
        catch (WebView2RuntimeNotFoundException ex)
        {
            _status.Text = "The Microsoft Edge WebView2 Runtime is not installed.";
            MessageBox.Show(
                this,
                $"Install the Evergreen WebView2 Runtime and restart this app.\n\n{ex.Message}",
                "WebView2 Runtime Required",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        _webView.CoreWebView2.NavigationCompleted += OnNavigationCompleted;
        _status.Text = $"WebView2 ready — browser version {_webView.CoreWebView2.Environment.BrowserVersionString}";
        LoadLocalSample();
    }

    private void NavigateToAddress()
    {
        if (!Uri.TryCreate(_address.Text, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            _status.Text = "Enter a valid http or https address.";
            return;
        }

        _webView.Source = uri;
    }

    private void LoadLocalSample()
    {
        if (_webView.CoreWebView2 is null)
        {
            return;
        }

        _webView.NavigateToString(
            """
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>WebView2 is working</title>
              <style>
                body { font: 16px "Segoe UI", sans-serif; margin: 3rem; color: #242424; }
                code { background: #f0f0f0; padding: .2rem .4rem; }
              </style>
            </head>
            <body>
              <h1>WebView2 is working</h1>
              <p>This HTML was rendered inside a .NET 10 Windows Forms application.</p>
              <p>Use the address bar above to navigate to an HTTPS website.</p>
              <p>Document URL: <code id="url"></code></p>
              <script>document.getElementById("url").textContent = location.href;</script>
            </body>
            </html>
            """);
    }

    private void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (e.IsSuccess)
        {
            _status.Text = $"Loaded: {_webView.Source}";
        }
        else
        {
            _status.Text = $"Navigation failed: {e.WebErrorStatus}";
        }
    }
}

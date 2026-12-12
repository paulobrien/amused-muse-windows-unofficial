// Two-process WebView2 storage test. No web pages, production profiles or sign-in data.
using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

class ProfileCheck
{
    [STAThread]
    static int Main(string[] args)
    {
        Guid run;
        if (args.Length != 2 || !Guid.TryParseExact(args[1], "N", out run) ||
            (args[0] != "write" && args[0] != "read")) return 1;
        bool write = args[0] == "write";
        int result = 2;
        Application.EnableVisualStyles();
        var form = new Form { Text = "WebView2 local storage test" };
        var view = new WebView2 { Dock = DockStyle.Fill };
        form.Controls.Add(view);
        var timer = new Timer { Interval = 18000 };
        timer.Tick += (s,e) => form.Close();
        form.Shown += async (s,e) =>
        {
            timer.Start();
            try
            {
                const string Origin = "https://storage-check.invalid/";
                var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "StorageCheckProfile");
                var env = await CoreWebView2Environment.CreateAsync(null,folder);
                await view.EnsureCoreWebView2Async(env);
                var core = view.CoreWebView2;
                core.Settings.AreHostObjectsAllowed = false;
                core.Settings.IsWebMessageEnabled = false;
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All,
                    CoreWebView2WebResourceRequestSourceKinds.All);
                core.WebResourceRequested += (sender,a) => {
                    a.Response = a.Request.Uri == Origin
                        ? env.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes("<title>Test</title>")),
                            200, "OK", "Content-Type: text/html\r\nContent-Security-Policy: default-src 'none'\r\n")
                        : env.CreateWebResourceResponse(null,403,"Offline","");
                };
                core.NavigationCompleted += async (sender,a) =>
                {
                    try {
                        if (!a.IsSuccess || core.Source != Origin) return;
                        string value = run.ToString("N");
                        if (write) await core.ExecuteScriptAsync("localStorage.setItem('probe','" + value + "')");
                        var ok = await core.ExecuteScriptAsync("localStorage.getItem('probe') === '" + value + "'");
                        if (!write) await core.ExecuteScriptAsync("localStorage.removeItem('probe')");
                        result = ok == "true" ? 0 : 3;
                    } finally { form.Close(); }
                };
                core.Navigate(Origin);
            } catch (Exception) { form.Close(); }
        };
        Application.Run(form);
        timer.Dispose();
        return result;
    }
}

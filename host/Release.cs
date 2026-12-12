using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("Amused")]
[assembly: AssemblyDescription("Amused (Unofficial Muse for Windows)")]
[assembly: AssemblyProduct("Amused")]
[assembly: AssemblyVersion("0.4.1.0")]
[assembly: AssemblyFileVersion("0.4.1.0")]
[assembly: AssemblyInformationalVersion("0.4.1")]

static class Release
{
    public static readonly string Version = typeof(Release).Assembly.GetName().Version.ToString(3);
    public static readonly string Data = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MuseWindowsCompanion");
    public static string Runtime = "Unavailable";
    public const string RuntimeUrl = "https://developer.microsoft.com/microsoft-edge/webview2/#download";
    public static string License
    {
        get
        {
            using (var stream = typeof(Release).Assembly.GetManifestResourceStream("WebView2.LICENSE.txt"))
            using (var reader = new StreamReader(stream)) return reader.ReadToEnd();
        }
    }

    // Keep diagnostics local. Never log URLs, exception text, web content or profile data.
    public static void Report(string stage, Exception error)
    {
        try
        {
            Directory.CreateDirectory(Data);
            string detail = error == null ? "" : " " + error.GetType().Name + " 0x" + error.HResult.ToString("X8");
            File.WriteAllText(Path.Combine(Data,"last-error.txt"),
                DateTime.UtcNow.ToString("o")+" Amused "+Version+" "+stage+detail+Environment.NewLine);
        }
        catch (Exception) { /* A read-only profile must not mask the original error. */ }
    }

#if SINGLE_FILE
    static readonly string[] files = {
        "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll"
    };

    static string Digest(Stream source)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(source)).Replace("-","");
    }

    static bool Matches(string path,string hash)
    {
        if (!File.Exists(path)) return false;
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Unexpected component link.");
        using (var file = File.OpenRead(path)) return Digest(file)==hash;
    }

    internal static string PrepareComponents(string data)
    {
        var app = typeof(Release).Assembly;
        string cache;
        using (var sdk = app.GetManifestResourceStream("WebView2."+files[0]))
            cache = Path.Combine(data,"Components",Digest(sdk).Substring(0,24));
        Directory.CreateDirectory(cache);
        foreach (var name in files)
        using (var source = app.GetManifestResourceStream("WebView2."+name))
        {
            string path=Path.Combine(cache,name);
            string expected=Digest(source);
            if (Matches(path,expected)) continue;
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                source.Position=0;
                using (var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    source.CopyTo(output);
                if (!Matches(temp,expected)) throw new IOException("Incomplete component.");
                if (File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            }
            catch (IOException)
            {
                // Another launch can finish installing the same component first.
                if (!Matches(path,expected)) throw;
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            if (!Matches(path,expected)) throw new IOException("Component validation failed.");
        }
        return cache;
    }

    static Assembly LoadComponent(string folder,string name)
    {
        string path=Path.Combine(folder,name);
        var assembly=Assembly.LoadFrom(path);
        if (!String.Equals(assembly.Location,path,StringComparison.OrdinalIgnoreCase))
            throw new FileLoadException("Unexpected component location.");
        return assembly;
    }

    [STAThread]
    static int Main(string[] args)
    {
        bool check=Array.IndexOf(args,"--check-runtime")>=0 || Array.IndexOf(args,"--smoke")>=0 ||
            Array.IndexOf(args,"--check-policy")>=0;
        string stage="Components";
        try
        {
            string folder=PrepareComponents(Data);
            var core=LoadComponent(folder,files[0]);
            var forms=LoadComponent(folder,files[1]);
            AppDomain.CurrentDomain.AssemblyResolve += (sender,e) =>
                e.Name==core.FullName ? core : e.Name==forms.FullName ? forms : null;
            stage="WebView2";
            if (!CheckRuntime(folder))
            {
                Report("Missing WebView2 Runtime",null);
                if (!check && MessageBox.Show("Amused needs the Microsoft Edge WebView2 Runtime. Open Microsoft's download page?",
                    "Amused",MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes)
                    Process.Start(new ProcessStartInfo(RuntimeUrl) { UseShellExecute=true });
                return 3;
            }
            if (Array.IndexOf(args,"--check-runtime")>=0) return 0;
            stage="Application";
            return Run(args);
        }
        catch (Exception ex)
        {
            Report(stage,ex);
            if (!check)
                MessageBox.Show(stage=="Components" ?
                    "Amused couldn't prepare its files. Check free space and access to your local app data folder, then try again." :
                    "Amused couldn't start. Reopen Amused or check the WebView2 Runtime.\n\nError code 0x"+ex.HResult.ToString("X8"),
                    "Amused",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }

    // JIT these methods only after the SDK assemblies are ready.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool CheckRuntime(string folder)
    {
        CoreWebView2Environment.SetLoaderDllFolderPath(folder);
        try
        {
            Runtime=CoreWebView2Environment.GetAvailableBrowserVersionString();
            return !String.IsNullOrEmpty(Runtime);
        }
        catch (WebView2RuntimeNotFoundException) { return false; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run(string[] args) { return Connected.Main(args); }
#endif
}

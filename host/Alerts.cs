using System;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

// Only foreground actions for this running instance. No message text, deep links,
// protocol handler or background launch command is supplied by the website.
sealed class DesktopAlerts : IDisposable
{
    const string Id="Amused.Unofficial.MuseCompanion";
    ToastNotifier notifier;
    ToastNotification current;
    internal static string Markup(bool update)
    {
        return "<toast launch=\"open\" duration=\"short\"><visual><binding template=\"ToastGeneric\">"+
            "<text>Amused</text><text>"+(update ? "A new version is available." : "You have a new notification.")+
            "</text></binding></visual><actions><action activationType=\"foreground\" arguments=\"open\" content=\""+
            (update ? "View update" : "Open Amused")+"\"/>"+
            (update ? "" : "<action activationType=\"foreground\" arguments=\"quick\" content=\"Quick Chat\"/>")+
            "<action activationType=\"system\" arguments=\"dismiss\" content=\"Dismiss\"/></actions></toast>";
    }

    internal static XmlDocument Document(bool updates)
    {
        var xml=new XmlDocument();
        xml.LoadXml(Markup(updates));
        return xml;
    }

    public void Show(Form owner,bool update,Action open,Action quick,Action dismiss,Action fallback)
    {
        if (current!=null) { if (!update) fallback(); return; }
        try
        {
            if (notifier==null)
            {
                using (var key=Registry.CurrentUser.CreateSubKey(@"Software\Classes\AppUserModelId\"+Id))
                    key.SetValue("DisplayName","Amused");
                notifier=ToastNotificationManager.CreateToastNotifier(Id);
            }
            if (notifier.Setting!=NotificationSetting.Enabled) { dismiss(); return; }
            var toast=new ToastNotification(Document(update));
            toast.ExpirationTime=DateTimeOffset.Now.AddMinutes(2);
            current=toast;
            Action<Action> dispatch=action=>{
                try {
                    owner.BeginInvoke(new Action(()=>{
                        if (owner.IsDisposed || current!=toast) return;
                        current=null;
                        action();
                    }));
                } catch (InvalidOperationException) { }
            };
            toast.Activated+=(s,e)=>{
                var args=e as ToastActivatedEventArgs;
                dispatch(args!=null && args.Arguments=="quick" ? quick : open);
            };
            toast.Dismissed+=(s,e)=>dispatch(dismiss);
            toast.Failed+=(s,e)=>dispatch(fallback);
            notifier.Show(toast);
        }
        catch (Exception) { current=null; fallback(); }
    }
    public void Dispose()
    {
        var toast=current;
        current=null;
        try { if (toast!=null) notifier.Hide(toast); } catch (Exception) { }
        notifier=null;
    }
}

using System.Drawing;
using System.IO;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Cardinal.Windows;

/// <summary>
/// Cardinal's icon in the notification area, while it runs with its window
/// closed, as a messaging app does: open it, start it at login, offer it in
/// Send to, or quit.
/// </summary>
public sealed class Tray : IDisposable
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "Cardinal";
    private readonly Forms.NotifyIcon icon;
    private readonly Forms.ToolStripMenuItem atLogin;
    private readonly Forms.ToolStripMenuItem sendTo;
    private bool reading;

    public Tray(Action open, Action copy, Action quit)
    {
        atLogin = new Forms.ToolStripMenuItem("Open at login") { Checked = OpensAtLogin, CheckOnClick = true };
        atLogin.CheckedChanged += (_, _) =>
        {
            if (!reading)
            {
                SetOpensAtLogin(atLogin.Checked);
            }
        };
        sendTo = new Forms.ToolStripMenuItem("Share from Send to") { Checked = InSendTo, CheckOnClick = true };
        sendTo.CheckedChanged += (_, _) =>
        {
            if (reading)
            {
                return;
            }
            try
            {
                SetInSendTo(sendTo.Checked);
            }
            catch (Exception e)
            {
                Log.Write($"Send to: {e}");
                sendTo.Checked = InSendTo;
            }
        };
        var menu = new Forms.ContextMenuStrip();
        // What is there now, not when Cardinal started: either can be
        // changed outside it (Settings, Explorer).
        menu.Opening += (_, _) =>
        {
            reading = true;
            atLogin.Checked = OpensAtLogin;
            sendTo.Checked = InSendTo;
            reading = false;
        };
        menu.Items.Add("Open Cardinal", null, (_, _) => open());
        menu.Items.Add(atLogin);
        menu.Items.Add(sendTo);
        menu.Items.Add("Copy to your devices", null, (_, _) => copy());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit", null, (_, _) => quit());
        icon = new Forms.NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application,
            Text = "Cardinal",
            ContextMenuStrip = menu,
            Visible = true,
        };
        icon.DoubleClick += (_, _) => open();
    }

    /// <summary>
    /// Where Windows notes that a person turned a program off at login, in
    /// Settings or Task Manager: the program's Run entry stays, and an odd
    /// first byte here says it is not to start.
    /// </summary>
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    /// <summary>Whether Cardinal starts, with no window, when this person signs in.</summary>
    public static bool OpensAtLogin =>
        Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue(RunName) is string
        && !(Registry.CurrentUser.OpenSubKey(ApprovedKey)?.GetValue(RunName) is byte[] { Length: > 0 } b && (b[0] & 1) == 1);

    public static void SetOpensAtLogin(bool on)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on)
        {
            key.SetValue(RunName, $"\"{Environment.ProcessPath}\" --background");
            // Turned off in Settings before: on again, as asked here.
            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, true);
            approved?.DeleteValue(RunName, false);
        }
        else
        {
            key.DeleteValue(RunName, false);
        }
    }

    /// <summary>The shortcut in Explorer's Send to menu: right-click files, Send to, Cardinal.</summary>
    public static string SendToShortcut =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SendTo), "Cardinal.lnk");

    public static bool InSendTo => File.Exists(SendToShortcut);

    /// <summary>
    /// Offers Cardinal in Send to, which hands it the files chosen, or no
    /// longer. Off until chosen: nothing is put in a person's menus unasked.
    /// </summary>
    public static void SetInSendTo(bool on)
    {
        if (!on)
        {
            File.Delete(SendToShortcut);
            return;
        }
        // Windows' own shell object makes shortcuts; nothing else is needed.
        var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic link = ((dynamic)shell).CreateShortcut(SendToShortcut);
        link.TargetPath = Environment.ProcessPath!;
        link.WorkingDirectory = AppContext.BaseDirectory;
        link.Description = "Share with someone in Cardinal";
        link.Save();
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
    }
}

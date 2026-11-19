using System.Drawing;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Cardinal.Windows;

/// <summary>
/// Cardinal's icon in the notification area, while it runs with its window
/// closed, as a messaging app does: open it, start it at login, or quit.
/// </summary>
public sealed class Tray : IDisposable
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "Cardinal";
    private readonly Forms.NotifyIcon icon;
    private readonly Forms.ToolStripMenuItem atLogin;

    public Tray(Action open, Action copy, Action quit)
    {
        atLogin = new Forms.ToolStripMenuItem("Open at login") { Checked = OpensAtLogin, CheckOnClick = true };
        atLogin.CheckedChanged += (_, _) => SetOpensAtLogin(atLogin.Checked);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open Cardinal", null, (_, _) => open());
        menu.Items.Add(atLogin);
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

    /// <summary>Whether Cardinal starts, with no window, when this person signs in.</summary>
    public static bool OpensAtLogin =>
        Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue(RunName) is string;

    public static void SetOpensAtLogin(bool on)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on)
        {
            key.SetValue(RunName, $"\"{Environment.ProcessPath}\" --background");
        }
        else
        {
            key.DeleteValue(RunName, false);
        }
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
    }
}

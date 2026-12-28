using System;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Forms;
using Caliburn.Micro;
using Ninject;
using NvidiaDisplayController.Global;
using NvidiaDisplayController.Global.Controllers;
using NvidiaDisplayController.Global.Extensions;
using Application = System.Windows.Application;
using System.Windows.Interop;

namespace NvidiaDisplayController.Interface.Shell;

public partial class ShellView
{
    private NotifyIcon? _notifyIcon;

    public ShellView()
    {
        InitializeComponent();
        Start();
    }

    [Inject] public DataController DataController { get; set; } = null!;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // add message handler to listen for messages from other instances of the app
        HwndSource source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        source.AddHook(WndProc);
    }

    private void Start()
    {
        IoC.BuildUp(this);

        CreateSystemTrayIcon();

        GlobalEvents.UpdateToolTip += OnUpdateToolTip;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // listen for the custom message and show the window contents
        if (msg == 0x0400 + 1) // WM_SHOWME
        {
            DoShow();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void OnUpdateToolTip()
    {
        BuildToolTip();
    }

    private void CreateSystemTrayIcon()
    {
        _notifyIcon = new NotifyIcon();
        _notifyIcon.Icon = new Icon("Resources/desktop.ico");
        _notifyIcon.Visible = true;

        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                DoShow();
        };

        // WinForms raises MouseDoubleClick on tray double-click and does not raise MouseClick for the second click
        _notifyIcon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                DoShow();
        };

        _notifyIcon.ContextMenuStrip = new ContextMenuStrip();
        _notifyIcon.ContextMenuStrip.Items.Add("Show", null, OpenEvent);
        _notifyIcon.ContextMenuStrip.Items.Add(new ToolStripSeparator());
        _notifyIcon.ContextMenuStrip.Items.Add("Exit", null, ExitEvent);

        BuildToolTip();
    }

    private void BuildToolTip()
    {
        DataController.Load()
            .IfSuccess(data =>
            {
                var stringBuilder = new StringBuilder();
                stringBuilder.AppendLine("Nvidia Display Controller");
                foreach (var monitor in data!.Monitors)
                {
                    var activeProfile = monitor.Profiles.Single(p => p.IsActive);
                    stringBuilder.AppendLine($"{monitor.Name} - {activeProfile.Name}");
                }

                _notifyIcon!.Text = stringBuilder.ToString();
            });
    }

    private void ExitEvent(object? sender, EventArgs args)
    {
        ExitApplication();
    }

    private void OpenEvent(object? sender, EventArgs args)
    {
        DoShow();
    }

    public void DoShow()
    {
        Show();
        WindowState = WindowState.Normal;

        // ensure to focus the window so that it brings it to the front
        Activate();
        Focus();

        // toggle topmost to bring it to the front above all other windows
        // then disable so it behaves normally
        Topmost = true;
        Topmost = false;
    }

    public void MoveToTray()
    {
        Hide();
    }

    public void MinimizeToTaskbar()
    {
        WindowState = WindowState.Minimized;
    }

    public void ExitApplication()
    {
        DisposeNotifyIcon();
        Application.Current.Shutdown();
    }

    private void DisposeNotifyIcon()
    {
        if (_notifyIcon == null)
            return;

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _notifyIcon = null;
    }

    private void MoveToTray_Click(object sender, RoutedEventArgs e)
    {
        MoveToTray();
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e)
    {
        MinimizeToTaskbar();
    }

    private void ExitApplication_Click(object sender, RoutedEventArgs e)
    {
        ExitApplication();
    }

    protected override void OnClosed(EventArgs e)
    {
        GlobalEvents.UpdateToolTip -= OnUpdateToolTip;
        DisposeNotifyIcon();
        base.OnClosed(e);
    }
}
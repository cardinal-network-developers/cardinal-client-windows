using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Cardinal.Core;
using CorePage = Cardinal.Core.Page;

namespace Cardinal.Windows;

/// <summary>
/// Layout A: people on the left, a conversation beside them. This file only
/// passes what the person did to the model, which is tested without a window.
/// </summary>
public partial class MainWindow : Window
{
    private readonly ServiceLink service = ServiceLink.At(App.PipePath);
    private readonly AppModel model;
    private readonly CancellationTokenSource closing = new();
    private Sound? sound;
    private readonly DispatcherTimer listening = new() { Interval = TimeSpan.FromSeconds(1) };

    public MainWindow()
    {
        InitializeComponent();
        model = new AppModel(service);
        DataContext = model;
        model.CallLive += OnCallLive;
        listening.Tick += (_, _) => CallTrouble.Text = sound?.Trouble ?? "";
        ((INotifyCollectionChanged)model.Messages).CollectionChanged += (_, _) => Scroller.ScrollToBottom();
        Activated += (_, _) =>
        {
            model.Looking = true;
            _ = model.RefreshAsync();
        };
        Deactivated += (_, _) => model.Looking = false;
        Closed += (_, _) => closing.Cancel();
        Loaded += async (_, _) =>
        {
            try
            {
                await model.RunAsync(closing.Token);
            }
            catch (OperationCanceledException)
            {
            }
        };
    }

    private async void OnCallLive(bool live)
    {
        if (live)
        {
            try
            {
                sound = await Sound.StartAsync(service);
                listening.Start();
            }
            catch (IOException)
            {
                // The service went; the window says so on its own.
            }
            return;
        }
        listening.Stop();
        CallTrouble.Text = "";
        Mute.IsChecked = false;
        if (sound != null)
        {
            await sound.DisposeAsync();
            sound = null;
        }
    }

    private void OnSearch(object sender, TextChangedEventArgs e)
    {
        var words = Search.Text.Trim();
        PeopleList.Items.Filter = o =>
            o is Person p && p.Name.Contains(words, StringComparison.CurrentCultureIgnoreCase);
    }

    private void OnPerson(object sender, SelectionChangedEventArgs e)
    {
        if (PeopleList.SelectedItem is Person p && model.Current?.Id != p.Id)
        {
            Places.UnselectAll();
            About.IsChecked = false;
            model.Show(CorePage.Chat, p);
            Draft.Focus();
        }
    }

    private void OnPlace(object sender, SelectionChangedEventArgs e)
    {
        if (Places.SelectedItem is ListBoxItem { Tag: string tag })
        {
            PeopleList.UnselectAll();
            model.Show(Enum.Parse<CorePage>(tag));
        }
    }

    private async void Send()
    {
        var text = Draft.Text;
        Draft.Clear();
        await model.SendAsync(text);
    }

    private void OnSend(object sender, RoutedEventArgs e) => Send();

    private static Message? MessageOf(object sender) => (sender as FrameworkElement)?.DataContext as Message;

    private async void OnReactMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m && sender is MenuItem { Header: string text })
        {
            await model.ReactAsync(m.Id, text);
        }
    }

    private void OnReplyMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m)
        {
            model.StartReply(m);
            Draft.Focus();
        }
    }

    private void OnCopyMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m)
        {
            Clipboard.SetText(m.Text);
        }
    }

    private void OnEditMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m)
        {
            model.StartEdit(m);
            Draft.Text = m.Text;
            Draft.CaretIndex = Draft.Text.Length;
            Draft.Focus();
        }
    }

    private async void OnTakeBackMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m)
        {
            await model.TakeBackAsync(m.Id);
        }
    }

    /// <summary>Taking one's own reaction back, or giving the same.</summary>
    private async void OnReactionChip(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is Reactions r)
        {
            await model.ReactAsync(r.MessageId, r.Mine ? "" : r.Text);
        }
    }

    private void OnAttach(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Attach a file" };
        if (dialog.ShowDialog(this) == true)
        {
            model.AddFile(dialog.FileName);
            Draft.Focus();
        }
    }

    private void OnSendNoFiles(object sender, RoutedEventArgs e) => model.SendNoFiles();

    private async void OnSaveFile(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Attached file)
        {
            return;
        }
        var dialog = new Microsoft.Win32.SaveFileDialog { FileName = file.Name };
        if (dialog.ShowDialog(this) == true)
        {
            await model.SaveFileAsync(file, dialog.FileName);
        }
    }

    private void OnStopDoing(object sender, RoutedEventArgs e)
    {
        if (model.Editing != null)
        {
            Draft.Clear();
        }
        model.StopDoing();
    }

    private void OnDraftKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            Send();
        }
    }

    private async void OnCall(object sender, RoutedEventArgs e) => await model.CallAsync();

    private async void OnAnswer(object sender, RoutedEventArgs e) => await model.AnswerAsync();

    private async void OnEndCall(object sender, RoutedEventArgs e) => await model.EndCallAsync();

    private void OnMute(object sender, RoutedEventArgs e)
    {
        if (sound != null)
        {
            sound.Muted = Mute.IsChecked == true;
        }
        Mute.Content = Mute.IsChecked == true ? "Unmute" : "Mute";
    }

    private async void OnRename(object sender, RoutedEventArgs e) => await model.RenameAsync();

    private async void OnNamingKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await model.RenameAsync();
        }
    }

    private async void OnDirect(object sender, RoutedEventArgs e) => await model.RegardAsync("trust");

    private async void OnHostsOnly(object sender, RoutedEventArgs e) => await model.RegardAsync("hosts-only");

    private void OnAskRefuse(object sender, RoutedEventArgs e) => model.AskToRefuse();

    private void OnCancelRefuse(object sender, RoutedEventArgs e) => model.CancelRefuse();

    private async void OnRefuse(object sender, RoutedEventArgs e) => await model.RefuseAsync();

    private void OnFile(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBox { SelectedItem: FileEntry f })
        {
            model.OpenFolder(f);
        }
    }

    private void OnUp(object sender, RoutedEventArgs e) => model.UpFolder();

    private async void OnAddDevice(object sender, RoutedEventArgs e)
    {
        await model.AddDeviceAsync(DeviceCode.Text);
        DeviceCode.Clear();
    }

    private async void OnInvite(object sender, RoutedEventArgs e) =>
        await model.MakeInvitationAsync(HostsOnly.IsChecked == true, Address.Text);

    private void OnCopy(object sender, RoutedEventArgs e) => Clipboard.SetText(model.Invitation);

    private void OnShowQr(object sender, RoutedEventArgs e)
    {
        model.ToggleQr();
        if (model.ShowingQr)
        {
            // It has no place on the page until the next layout.
            Dispatcher.BeginInvoke(() => InvitationQr.BringIntoView(), DispatcherPriority.Loaded);
        }
    }

    private async void OnAccept(object sender, RoutedEventArgs e)
    {
        await model.UseInvitationAsync(AcceptCode.Text);
        AcceptCode.Clear();
    }

    private async void OnFirstDevice(object sender, RoutedEventArgs e) => await model.BeginSetupAsync();

    private void OnWritten(object sender, RoutedEventArgs e) => model.WordsWritten();

    private async void OnFinish(object sender, RoutedEventArgs e) =>
        await model.FinishSetupAsync(PersonName.Text, FirstWord.Text, SecondWord.Text);

    private async void OnJoin(object sender, RoutedEventArgs e) => await model.JoinDevicesAsync();
}

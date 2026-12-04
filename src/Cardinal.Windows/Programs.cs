using System.Windows;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>
/// Programs (D105): what one asks is put to the person in a dialog over the
/// window, one question at a time, oldest first; Settings › Programs lists
/// what each may see, with Revoke.
/// </summary>
public partial class MainWindow
{
    /// <summary>The question on show, if any.</summary>
    private AppQuestionWindow? asking;

    /// <summary>Shows the oldest question waiting, or closes the one shown where its program stopped asking.</summary>
    private async void AskPrograms()
    {
        if (asking != null)
        {
            if (!model.AppQuestions.Contains(asking.Question))
            {
                asking.Withdraw();
                asking = null;
            }
            else
            {
                return;
            }
        }
        if (model.AppQuestions.FirstOrDefault() is not { } q)
        {
            return;
        }
        var contacts = q.AsksShare ? await model.SharableAsync() : [];
        if (asking != null || !model.AppQuestions.Contains(q))
        {
            return;
        }
        var shown = new AppQuestionWindow(q, contacts) { Owner = IsVisible ? this : null };
        asking = shown;
        shown.Closed += async (_, _) =>
        {
            if (asking == shown)
            {
                asking = null;
            }
            if (shown.Said is { } yes)
            {
                await model.AnswerAppAsync(q, yes, shown.Space, shown.People, shown.Role);
            }
            AskPrograms();
        };
        shown.Show();
        shown.Activate();
    }

    private async void OnRevoke(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Approval a)
        {
            await model.RevokeAsync(a);
        }
    }
}

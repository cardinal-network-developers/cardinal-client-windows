using System.Collections.ObjectModel;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// The simplified specification at interface 4: what programs ask of the
/// person (`app-questions`, `app-answer`, D105), the approvals they gave
/// (`approvals`, `approval-revoke`), and invitations meant for someone
/// (D110). The words are in <see cref="Simplified"/>.
/// </summary>
public sealed partial class AppModel
{
    /// <summary>Whether the service speaks interface 4: programs, and whom an invitation is meant for, only then.</summary>
    public bool SimplifiedHere => Api >= Simplified.Api;

    /// <summary>What programs ask of the person, oldest first, each until it is answered or the program goes.</summary>
    public ObservableCollection<AppQuestion> AppQuestions { get; } = [];

    /// <summary>Settings › Programs: the approvals by the space each covers.</summary>
    public ObservableCollection<ApprovedSpace> Approvals { get; } = [];

    /// <summary>Settings › Programs, in words, where there is nothing to list or the service cannot say.</summary>
    public string ApprovalsLine { get => approvalsLine; private set => Set(ref approvalsLine, value); }
    private string approvalsLine = "";

    /// <summary>Under Invite someone, once it is made: for whom, where the person said (D110).</summary>
    public string InvitationReadyLine { get => invitationReadyLine; private set => Set(ref invitationReadyLine, value); }
    private string invitationReadyLine = Simplified.InvitationReady(null);

    /// <summary>Invite someone opened again: the invitation made before is not shown, and a new one is made for whom it is for.</summary>
    public void ForgetInvitation()
    {
        Invitation = "";
        InvitationQr = null;
        ShowingQr = false;
        InvitationReadyLine = Simplified.InvitationReady(null);
    }

    /// <summary>What programs ask, as the service lists them now; none from a service before interface 4.</summary>
    private async Task LoadAppQuestionsAsync()
    {
        if (!SimplifiedHere)
        {
            AppQuestions.Clear();
            return;
        }
        try
        {
            var reply = await LookAskAsync(new Asks.AppQuestions());
            Replace(AppQuestions, reply.Questions.Select(AppQuestion.From).ToList());
        }
        catch (ServiceError)
        {
            AppQuestions.Clear();
        }
    }

    /// <summary>The approvals in the account, on every device, by the space each covers.</summary>
    private async Task LoadApprovalsAsync()
    {
        if (!SimplifiedHere)
        {
            Approvals.Clear();
            ApprovalsLine = Simplified.ApprovalsUnknown;
            return;
        }
        try
        {
            var reply = await LookAskAsync(new Asks.Approvals());
            var by = ApprovedSpace.By(reply.Approvals.Select(Approval.From));
            Replace(Approvals, by);
            ApprovalsLine = by.Count == 0 ? Simplified.ApprovalsNone : Simplified.ApprovalsWhy;
        }
        catch (ServiceError)
        {
            Approvals.Clear();
            ApprovalsLine = Simplified.ApprovalsUnknown;
        }
    }

    /// <summary>The person's answer to a program's question; it goes from the list once the service has it.</summary>
    public async Task AnswerAppAsync(AppQuestion q, bool yes, Id? space = null, IReadOnlyList<Id>? people = null,
        string? role = null)
    {
        if (await Do(() => service.AskAsync(q.Answer(yes, space, people, role))))
        {
            AppQuestions.Remove(q);
        }
        await RefreshAsync();
    }

    /// <summary>Revokes an approval, on every device: the program sees nothing more there.</summary>
    public async Task RevokeAsync(Approval a)
    {
        await Do(() => service.AskAsync(new Asks.ApprovalRevoke(id: a.Id.Ref)));
        await RefreshAsync();
    }
}

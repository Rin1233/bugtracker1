using BugTracker.Api.Data.Entities;
using BugTracker.Api.Services;

namespace BugTracker.Tests;

public class TicketWorkflowTests
{
    [Theory]
    [InlineData(TicketStatus.New)]
    [InlineData(TicketStatus.InProgress)]
    public void Take_Allowed_FromNewOrInProgress(TicketStatus from) =>
        Assert.Equal(TicketStatus.InProgress, TicketWorkflow.Take(from));

    [Theory]
    [InlineData(TicketStatus.InReview)]
    [InlineData(TicketStatus.Closed)]
    public void Take_Rejected_FromReviewOrClosed(TicketStatus from) =>
        Assert.Equal(400, Assert.Throws<ApiException>(() => TicketWorkflow.Take(from)).Status);

    [Theory]
    [InlineData(TicketStatus.New)]          // тикет назначен админом, статус ещё «новый»
    [InlineData(TicketStatus.InProgress)]
    public void AttachCommit_MovesToReview(TicketStatus from) =>
        Assert.Equal(TicketStatus.InReview, TicketWorkflow.AttachCommit(from));

    [Theory]
    [InlineData(TicketStatus.InReview)]
    [InlineData(TicketStatus.Closed)]
    public void AttachCommit_Rejected_FromOtherStatuses(TicketStatus from) =>
        Assert.Throws<ApiException>(() => TicketWorkflow.AttachCommit(from));

    [Fact]
    public void Accept_MovesReviewToClosed() =>
        Assert.Equal(TicketStatus.Closed, TicketWorkflow.Accept(TicketStatus.InReview));

    [Theory]
    [InlineData(TicketStatus.New)]
    [InlineData(TicketStatus.InProgress)]
    [InlineData(TicketStatus.Closed)]
    public void Accept_Rejected_FromOtherStatuses(TicketStatus from) =>
        Assert.Throws<ApiException>(() => TicketWorkflow.Accept(from));

    [Fact]
    public void Reject_MovesReviewBackToInProgress() =>
        Assert.Equal(TicketStatus.InProgress, TicketWorkflow.Reject(TicketStatus.InReview));

    [Theory]
    [InlineData(TicketStatus.New)]
    [InlineData(TicketStatus.InProgress)]
    [InlineData(TicketStatus.Closed)]
    public void Reject_Rejected_FromOtherStatuses(TicketStatus from) =>
        Assert.Throws<ApiException>(() => TicketWorkflow.Reject(from));

    [Fact]
    public void FullCycle_NewToClosed()
    {
        var s = TicketStatus.New;
        s = TicketWorkflow.Take(s);
        s = TicketWorkflow.AttachCommit(s);
        s = TicketWorkflow.Reject(s);      // тестировщик вернул
        s = TicketWorkflow.AttachCommit(s); // разработчик исправил снова
        s = TicketWorkflow.Accept(s);
        Assert.Equal(TicketStatus.Closed, s);
    }
}

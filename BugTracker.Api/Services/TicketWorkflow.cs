using BugTracker.Api.Data.Entities;

namespace BugTracker.Api.Services;

/// <summary>Допустимые переходы статусов тикета. Единственное место, где они описаны.</summary>
public static class TicketWorkflow
{
    // Разработчик берёт тикет: Новый или В процессе -> В процессе.
    public static TicketStatus Take(TicketStatus s) =>
        s is TicketStatus.New or TicketStatus.InProgress
            ? TicketStatus.InProgress
            : throw new ApiException(400, "Этот тикет нельзя взять в работу.");

    // Разработчик прикрепил коммит: В процессе -> На проверке.
    public static TicketStatus AttachCommit(TicketStatus s) =>
        s == TicketStatus.InProgress
            ? TicketStatus.InReview
            : throw new ApiException(400, "Коммит можно прикрепить, когда тикет в процессе. Сначала возьмите его в работу.");

    // Тестировщик подтвердил исправление: На проверке -> Закрыт.
    public static TicketStatus Accept(TicketStatus s) =>
        s == TicketStatus.InReview
            ? TicketStatus.Closed
            : throw new ApiException(400, "Подтвердить можно только тикет, который находится на проверке.");

    // Тестировщик вернул в разработку: На проверке -> В процессе.
    public static TicketStatus Reject(TicketStatus s) =>
        s == TicketStatus.InReview
            ? TicketStatus.InProgress
            : throw new ApiException(400, "Вернуть в разработку можно только тикет, который находится на проверке.");
}

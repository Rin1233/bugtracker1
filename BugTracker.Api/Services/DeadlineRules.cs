namespace BugTracker.Api.Services;

public static class DeadlineRules
{
    /// <summary>Новый дедлайн нельзя поставить в прошлом. Уже сохранённую дату (даже старую) можно оставить как есть.</summary>
    public static void Validate(DateOnly? requested, DateOnly? current, DateOnly today)
    {
        if (requested is { } date && date != current && date < today)
            throw new ApiException(400, "Дедлайн не может быть в прошлом. Выберите сегодняшнюю или более позднюю дату.");
    }
}

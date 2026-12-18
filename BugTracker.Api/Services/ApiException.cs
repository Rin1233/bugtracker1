using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BugTracker.Api.Services;

/// <summary>Ошибка с понятным текстом для пользователя. Превращается в ответ { "error": "..." }.</summary>
public class ApiException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is ApiException e)
        {
            context.Result = new ObjectResult(new { error = e.Message }) { StatusCode = e.Status };
            context.ExceptionHandled = true;
        }
    }
}

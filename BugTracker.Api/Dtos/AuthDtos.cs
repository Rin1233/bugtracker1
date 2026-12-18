using System.ComponentModel.DataAnnotations;
using BugTracker.Api.Data.Entities;

namespace BugTracker.Api.Dtos;

public record RegisterRequest(
    [Required(ErrorMessage = "Введите имя."), MaxLength(100, ErrorMessage = "Имя не длиннее 100 символов.")] string Name,
    [Required(ErrorMessage = "Введите почту."), EmailAddress(ErrorMessage = "Некорректная почта."), MaxLength(254)] string Email,
    [Required(ErrorMessage = "Введите пароль."), MinLength(8, ErrorMessage = "Пароль не короче 8 символов."), MaxLength(128)] string Password);

public record LoginRequest(
    [Required(ErrorMessage = "Введите почту.")] string Email,
    [Required(ErrorMessage = "Введите пароль.")] string Password);

public record UpdateProfileRequest(
    [Required(ErrorMessage = "Введите имя."), MaxLength(100, ErrorMessage = "Имя не длиннее 100 символов.")] string Name,
    [Required(ErrorMessage = "Введите почту."), EmailAddress(ErrorMessage = "Некорректная почта."), MaxLength(254)] string Email,
    [MinLength(8, ErrorMessage = "Пароль не короче 8 символов."), MaxLength(128)] string? NewPassword);

public record UserDto(Guid Id, string Email, string Name)
{
    public static UserDto From(User u) => new(u.Id, u.Email, u.Name);
}

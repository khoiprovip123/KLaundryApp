using System.ComponentModel.DataAnnotations;

namespace Application.Auth.Commands;

public class RefreshTokenCommand
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

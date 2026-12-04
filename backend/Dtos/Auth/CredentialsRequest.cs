using System.ComponentModel.DataAnnotations;

namespace WpfwApi.Dtos.Auth;

public sealed class CredentialsRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128)]
    public string Password { get; init; } = string.Empty;
}

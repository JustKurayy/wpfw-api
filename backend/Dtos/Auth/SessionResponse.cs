namespace WpfwApi.Dtos.Auth;

public sealed record SessionResponse(string Email, IList<string> Roles);

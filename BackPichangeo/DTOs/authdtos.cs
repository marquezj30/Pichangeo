namespace BackPichangeo.DTOs
{
    // Usamos 'record' que es una forma moderna y limpia de manejar datos en .NET
    public record LoginDto(string Email, string Password);

    public record RegisterDto(string Username, string Name, string Email, string Password, string? Phone);

    public record TokenDto(string AccessToken, string RefreshToken);
}
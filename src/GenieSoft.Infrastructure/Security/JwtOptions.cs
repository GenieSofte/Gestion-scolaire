namespace GenieSoft.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    public string CleSecrete { get; set; } = string.Empty;
    public string Emetteur { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int DureeValiditeHeures { get; set; } = 8;
}

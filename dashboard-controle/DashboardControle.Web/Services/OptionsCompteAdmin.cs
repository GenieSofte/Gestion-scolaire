namespace DashboardControle.Web.Services;

public sealed class OptionsCompteAdmin
{
    public const string Section = "CompteAdmin";

    public string NomUtilisateur { get; set; } = string.Empty;
    public string MotDePasseHache { get; set; } = string.Empty;
}

namespace DashboardControle.Web.Services;

public sealed class OptionsCompteAdmin
{
    public const string Section = "CompteAdmin";

    public string NomUtilisateur { get; set; } = string.Empty;
    public string MotDePasseHache { get; set; } = string.Empty;

    /// <summary>Secret de double authentification (Base32), obtenu sur la page d'activation puis posé dans la configuration du service
    /// (variable d'environnement <c>CompteAdmin__SecretDoubleAuthentification</c>). Vide : le dashboard reste fermé tant qu'il n'est pas configuré.</summary>
    public string SecretDoubleAuthentification { get; set; } = string.Empty;

    public bool DoubleAuthentificationConfiguree => !string.IsNullOrWhiteSpace(SecretDoubleAuthentification);
}

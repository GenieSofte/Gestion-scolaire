namespace GenieSoft.Infrastructure.Security;

/// <summary>Noms des revendications propres au jeton GénieSchool, partagés par l'émission (JwtTokenGenerator) et la validation (Api).</summary>
public static class RevendicationsJeton
{
    /// <summary>Copie d'Utilisateur.TamponSecurite au moment de l'émission : un jeton dont le tampon ne correspond plus est refusé.</summary>
    public const string TamponSecurite = "tampon_securite";
}

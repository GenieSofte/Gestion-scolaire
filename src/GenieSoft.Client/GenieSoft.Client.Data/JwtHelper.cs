using System.Text;
using System.Text.Json;

namespace GenieSoft.Client.Data;

/// <summary>Décode la partie payload (non signée, non chiffrée) d'un jeton
/// JWT pour en extraire la date d'expiration — ne vérifie AUCUNE signature :
/// ce n'est pas son rôle, le serveur a déjà signé et validé ce jeton avant de
/// le renvoyer au client, qui ne fait que le mettre en cache pour le
/// réutiliser tel quel.</summary>
public static class JwtHelper
{
    public static DateTime ExtraireExpiration(string jeton)
    {
        var segments = jeton.Split('.');
        if (segments.Length < 2)
            throw new ArgumentException("Jeton JWT invalide : format inattendu.", nameof(jeton));

        var payloadBase64 = segments[1].Replace('-', '+').Replace('_', '/');
        payloadBase64 = payloadBase64.PadRight(payloadBase64.Length + (4 - payloadBase64.Length % 4) % 4, '=');

        var payloadJson = Encoding.UTF8.GetString(Convert.FromBase64String(payloadBase64));
        using var document = JsonDocument.Parse(payloadJson);
        var exp = document.RootElement.GetProperty("exp").GetInt64();
        return DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime;
    }
}

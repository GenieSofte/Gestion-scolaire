using System.Security.Cryptography;

namespace GenieSoft.Domain.Common;

/// <summary>Identifiant tiré d'une clé métier (Finances, Travail 1) : deux postes hors ligne qui enregistrent la même chose fabriquent
/// la même ligne, que la synchronisation fusionne au lieu d'en refuser une. UUID version 8 (défini par l'application).</summary>
public static class IdentifiantDeterministe
{
    public static Guid Pour(params Guid[] cle)
    {
        var octets = new byte[cle.Length * 16];
        for (var i = 0; i < cle.Length; i++) cle[i].ToByteArray().CopyTo(octets, i * 16);
        var empreinte = SHA256.HashData(octets).AsSpan(0, 16).ToArray();
        empreinte[7] = (byte)((empreinte[7] & 0x0F) | 0x80); // version 8
        empreinte[8] = (byte)((empreinte[8] & 0x3F) | 0x80); // variante RFC 4122
        return new Guid(empreinte);
    }
}

using System;
using GenieSoft.Domain.Common;
using QRCoder;

namespace GenieSoft.Client.Utilitaires;

/// <summary>Le QR de vérification de la carte scolaire (RAPPORT.md §127.7, lot 6), en PNG noir sur blanc avec sa marge blanche de 4 modules (sans elle,
/// une douchette lit mal un QR collé au texte). Correction d'erreurs M : une carte rayée ou salie se lit encore.</summary>
public static class QrCarteScolaire
{
    /// <summary>Pixels par module : 12 donne une image nette à 300 ppp sur 11,8 mm, sans flou à l'agrandissement (interpolation désactivée).</summary>
    private const int PixelsParModule = 12;

    /// <summary>« data:image/png;base64,… » du QR de la carte, ou null sans clé de l'école.</summary>
    public static string? DataUri(string? cle, string numero)
    {
        if (string.IsNullOrEmpty(cle) || string.IsNullOrWhiteSpace(numero)) return null;

        using var generateur = new QRCodeGenerator();
        using var donnees = generateur.CreateQrCode(CodeVerificationCarte.ContenuQr(cle, numero), QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(donnees).GetGraphic(PixelsParModule, [0, 0, 0], [255, 255, 255], drawQuietZones: true);
        return $"data:image/png;base64,{Convert.ToBase64String(png)}";
    }
}

using System;
using System.Collections.Generic;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Domain.Entities;
using SkiaSharp;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Les élèves inventés de l'aperçu de Paramètres › Carte scolaire (RAPPORT.md §230) : un élève type, un nom très long, un élève sans photo, avec un
/// matricule de la même longueur que ceux de l'école (« WZF-2026-0001 »), et un élève sans matricule, dont le numéro est le code court (§231).
/// </summary>
public static class ElevesApercuCarte
{
    public const string Type = "Élève type";
    public const string NomLong = "Nom très long";
    public const string SansPhoto = "Sans photo";
    public const string SansMatricule = "Sans matricule";

    /// <summary>Le code court des cartes inventées (§231) : le QR de l'aperçu porte le vrai lien de l'école avec ce code.</summary>
    public const string CodeExemple = "K7M2QX9P";

    public static IReadOnlyList<string> Tous { get; } = [Type, NomLong, SansPhoto, SansMatricule];

    /// <summary>De quoi écrire la carte de l'élève choisi pour l'établissement tel qu'il est saisi, même pas encore enregistré.</summary>
    public static EntreeCarteScolaire Entree(string choix, EtablissementApiDto etablissement, VisuelsCarte? visuels)
    {
        var debut = DateTime.Today.Month >= 9 ? DateTime.Today.Year : DateTime.Today.Year - 1;
        var annee = new AnneeScolaireApiDto(Guid.Empty, $"{debut}-{debut + 1}", new DateTime(debut, 9, 1), new DateTime(debut + 1, 7, 1));
        var nomLong = choix == NomLong;
        var matricule = choix == SansMatricule ? null : $"EXE-{debut}-000{(nomLong ? 2 : 1)}";
        var eleve = new EleveApiDto(Guid.Empty, matricule, nomLong ? "Fatima Zahra" : "Aïchatou",
            nomLong ? "Abdourahamane Mahamadou Ibrahim Boubacar" : "Hamani", Guid.Empty, true, "F", new DateTime(debut - 13, 3, 14),
            nomLong ? "Guidan Roumdji" : "Maradi");
        var classe = new ClasseApiDto(Guid.Empty, nomLong ? "Terminale D" : "4e B", Guid.Empty, null, Guid.Empty, null, CycleApi.College,
            TypeEnseignementApi.General, null);
        return new EntreeCarteScolaire(eleve, classe, annee, etablissement,
            matricule is null ? CodeExemple : CarteScolaire.ComposerNumero(matricule, debut, 1), choix == SansPhoto ? null : Portrait.Value, visuels,
            CodeExemple);
    }

    /// <summary>Un portrait dessiné (fond bleu de studio, visage, chemise blanche), PNG 3:4 : la photo d'aucun élève réel, qui se distingue
    /// pourtant du cadre vide d'une carte sans photo.</summary>
    private static readonly Lazy<string> Portrait = new(() =>
    {
        using var surface = SKSurface.Create(new SKImageInfo(300, 400));
        var toile = surface.Canvas;
        using var fond = new SKPaint();
        fond.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, 400),
            [new SKColor(0xC9, 0xDD, 0xEE), new SKColor(0x8F, 0xB4, 0xD3)], null, SKShaderTileMode.Clamp);
        toile.DrawRect(0, 0, 300, 400, fond);

        using var peinture = new SKPaint { IsAntialias = true, Color = new SKColor(0xF2, 0xF2, 0xF0) };
        toile.DrawOval(new SKRect(30, 300, 270, 520), peinture);
        peinture.Color = new SKColor(0x7A, 0x4E, 0x2D);
        toile.DrawRect(128, 230, 44, 80, peinture);
        toile.DrawOval(new SKRect(95, 110, 205, 250), peinture);
        peinture.Color = new SKColor(0x22, 0x1A, 0x16);
        toile.DrawArc(new SKRect(92, 100, 208, 215), 180, 180, true, peinture);

        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return "data:image/png;base64," + Convert.ToBase64String(png.ToArray());
    });
}

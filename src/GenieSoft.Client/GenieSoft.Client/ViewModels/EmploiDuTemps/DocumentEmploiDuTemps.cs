using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>L'école en tête des exports : nom, logo (data URI de Paramètres décodé), signature et cachet (PNG, si déposés).</summary>
public sealed record IdentiteEcoleEdt(string Nom, byte[]? Logo = null, byte[]? Signature = null, byte[]? Cachet = null, string? Signataire = null)
{
    /// <summary>« data:image/png;base64,… » → octets ; null si absent ou illisible (l'export se fait alors sans logo).</summary>
    public static byte[]? DecoderDataUri(string? dataUri)
    {
        var virgule = dataUri?.IndexOf(',') ?? -1;
        if (virgule < 0) return null;
        try { return Convert.FromBase64String(dataUri![(virgule + 1)..]); }
        catch (FormatException) { return null; }
    }
}

/// <summary>Une rangée de la grille d'export : <see cref="DocumentEmploiDuTemps.PasMinutes"/> minutes à partir de Debut.</summary>
public sealed record PlageEdt(TimeSpan Debut, TimeSpan Fin)
{
    public bool DebutHeure => Debut.Minutes == 0;
    public string Libelle => $"{Debut.Hours}h{(Debut.Minutes == 0 ? "" : Debut.Minutes.ToString("00"))}";
}

/// <summary>Un cours placé : colonne du jour (0 = première colonne), rangée de début et nombre de rangées (fusion).
/// Voie/NombreVoies : deux cours qui se chevauchent (conflit) se partagent la largeur de la colonne.</summary>
public sealed record BlocEdt(
    int Colonne, TimeSpan Debut, TimeSpan Fin, string Matiere, string Intervenant, string? Salle, CouleurMatiere Couleurs,
    int LigneDebut, int NombreLignes, int Voie = 0, int NombreVoies = 1)
{
    public string Horaire => $"{Debut:hh\\hmm} – {Fin:hh\\hmm}";
    public string Details => string.IsNullOrWhiteSpace(Salle) ? Horaire : $"{Salle} · {Horaire}";
}

public sealed record LigneLegendeDocumentEdt(string Matiere, string Intervenants, double HeuresParSemaine, CouleurMatiere Couleurs)
{
    public string HeuresAffichees => $"{HeuresParSemaine:0.##} h";
}

/// <summary>Modèle commun des exports PDF, Excel et Word de l'emploi du temps : tout est déjà calculé (rangées, fusions,
/// couleurs claires de PaletteMatieres, légende), les générateurs ne font que dessiner.</summary>
public sealed record DocumentEmploiDuTemps(
    IdentiteEcoleEdt Ecole, string Titre, string Sujet, string? AnneeScolaire, string? Periode,
    IReadOnlyList<string> Jours, IReadOnlyList<PlageEdt> Plages, int PasMinutes,
    IReadOnlyList<BlocEdt> Blocs, IReadOnlyList<LigneLegendeDocumentEdt> Legende, DateTime EditeLe, bool ModeClasse)
{
    private static readonly string[] LibellesJours = ["Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi", "Dimanche"];
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public double TotalHeures => Legende.Sum(l => l.HeuresParSemaine);
    public string EditeLeAffiche => $"Édité le {EditeLe.ToString("d MMMM yyyy", Fr)}";
    public string LibelleIntervenant => ModeClasse ? "Enseignant" : "Classe";

    /// <summary>Construit le document d'un sujet (une classe, ou un enseignant si <paramref name="modeClasse"/> est faux) à
    /// partir des cours tels que l'écran les montre. Lundi→Samedi toujours, Dimanche seulement s'il porte un cours ; 8h–18h
    /// élargi comme l'écran ; rangées d'une heure, de 30 ou de 15 minutes selon les horaires réels.</summary>
    public static DocumentEmploiDuTemps Construire(
        string sujet, bool modeClasse, IEnumerable<CreneauEdtApiDto> creneaux,
        IReadOnlyDictionary<Guid, string> nomsMatieres, IReadOnlyDictionary<Guid, string> nomsIntervenants,
        IdentiteEcoleEdt ecole, AnneeScolaireApiDto? annee, DateTime editeLe)
    {
        var liste = creneaux.OrderBy(c => c.JourSemaine).ThenBy(c => c.HeureDebut).ThenBy(c => c.HeureFin).ToList();
        Func<CreneauEdtApiDto, Guid> intervenant = modeClasse ? c => c.EnseignantId : c => c.ClasseId;

        var heureMin = TimeSpan.FromHours(8);
        var heureMax = TimeSpan.FromHours(18);
        foreach (var c in liste)
        {
            if (TimeSpan.FromHours(Math.Floor(c.HeureDebut.TotalHours)) is var d && d < heureMin) heureMin = d;
            if (TimeSpan.FromHours(Math.Ceiling(c.HeureFin.TotalHours)) is var f && f > heureMax) heureMax = f;
        }

        var pas = liste.All(c => c.HeureDebut.Minutes == 0 && c.HeureFin.Minutes == 0) ? 60
            : liste.All(c => c.HeureDebut.Minutes % 30 == 0 && c.HeureFin.Minutes % 30 == 0) ? 30 : 15;
        var plages = new List<PlageEdt>();
        for (var t = heureMin; t < heureMax; t += TimeSpan.FromMinutes(pas)) plages.Add(new PlageEdt(t, t + TimeSpan.FromMinutes(pas)));

        var nbJours = liste.Any(c => c.JourSemaine == 7) ? 7 : 6;
        var couleurs = PaletteMatieres.PourGrille(liste.Select(c => c.MatiereId));

        var blocs = new List<BlocEdt>();
        foreach (var jour in liste.Where(c => c.JourSemaine is >= 1 and <= 7).GroupBy(c => c.JourSemaine))
        {
            var duJour = jour.Select(c =>
            {
                // Arrondi au pas (un horaire hors grille de 15 min reste dans sa rangée la plus proche, jamais vide).
                var ligne = (int)Math.Floor((c.HeureDebut - heureMin).TotalMinutes / pas);
                var fin = (int)Math.Ceiling((c.HeureFin - heureMin).TotalMinutes / pas);
                return new BlocEdt(jour.Key - 1, c.HeureDebut, c.HeureFin,
                    nomsMatieres.GetValueOrDefault(c.MatiereId, "—"), nomsIntervenants.GetValueOrDefault(intervenant(c), "—"),
                    c.Salle, couleurs[c.MatiereId], ligne, Math.Max(1, fin - ligne));
            }).ToList();
            blocs.AddRange(RepartirVoies(duJour));
        }

        var legende = EmploiDuTempsViewModel.CalculerLegende(liste, nomsMatieres, nomsIntervenants, intervenant, sombre: false)
            .Select(l => new LigneLegendeDocumentEdt(l.Matiere, l.Intervenants, l.HeuresParSemaine,
                PaletteMatieres.Couleurs.First(c => c.Accent == l.Accent)))
            .ToList();

        return new DocumentEmploiDuTemps(
            ecole, $"Emploi du temps — {sujet}", sujet,
            annee is null ? null : $"Année scolaire {annee.Libelle}",
            annee is null ? null : $"Valable du {annee.DateDebut.ToString("d MMMM yyyy", Fr)} au {annee.DateFin.ToString("d MMMM yyyy", Fr)}",
            LibellesJours[..nbJours], plages, pas, blocs, legende, editeLe, modeClasse);
    }

    /// <summary>Cours d'un même jour qui se chevauchent : chacun prend la première voie libre, le groupe partage la largeur.</summary>
    private static IEnumerable<BlocEdt> RepartirVoies(List<BlocEdt> duJour)
    {
        var resultat = new List<BlocEdt>();
        var groupe = new List<BlocEdt>();
        var finGroupe = -1;
        foreach (var bloc in duJour.OrderBy(b => b.LigneDebut).ThenBy(b => b.Debut))
        {
            if (groupe.Count > 0 && bloc.LigneDebut >= finGroupe) Vider();
            var voie = 0;
            while (groupe.Any(g => g.Voie == voie && g.LigneDebut + g.NombreLignes > bloc.LigneDebut)) voie++;
            groupe.Add(bloc with { Voie = voie });
            finGroupe = Math.Max(finGroupe, bloc.LigneDebut + bloc.NombreLignes);
        }

        Vider();
        return resultat;

        void Vider()
        {
            var voies = groupe.Count == 0 ? 1 : groupe.Max(g => g.Voie) + 1;
            resultat.AddRange(groupe.Select(g => g with { NombreVoies = voies }));
            groupe.Clear();
        }
    }

    /// <summary>« emploi-du-temps-6e-a-2026-11-14 » (sans extension).</summary>
    public string NomFichier(string extension)
    {
        var slug = new string(Sujet.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        slug = slug.Trim('-');
        return $"emploi-du-temps-{(slug.Length > 0 ? slug : "export")}-{EditeLe:yyyy-MM-dd}.{extension}";
    }
}

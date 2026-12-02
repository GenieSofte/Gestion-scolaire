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
/// <summary>Pause : longue plage sans aucun cours de la semaine (≥ 2 h, ex. 12h–14h), réduite à une bande fine.</summary>
public sealed record PlageEdt(TimeSpan Debut, TimeSpan Fin, bool Pause = false)
{
    public bool DebutHeure => Debut.Minutes == 0;
    public string Libelle => Pause ? "Pause" : $"{Debut.Hours}h{(Debut.Minutes == 0 ? "" : Debut.Minutes.ToString("00"))}";
    public string LibellePause => $"Pause · {Debut.Hours}h – {Fin.Hours}h";
}

/// <summary>Abréviations courantes, utilisées seulement quand le nom complet ne tient pas (le nom complet reste dans la légende).</summary>
public static class AbreviationsEdt
{
    private static readonly Dictionary<string, string> Matieres = new()
    {
        ["sciences de la vie et de la terre"] = "SVT", ["education physique et sportive"] = "EPS",
        ["histoire geographie"] = "Hist-Géo", ["histoire geo"] = "Hist-Géo", ["physique chimie"] = "PC",
        ["mathematiques"] = "Maths", ["philosophie"] = "Philo", ["education civique et morale"] = "ECM",
        ["education civique"] = "ECM", ["technologie"] = "Techno", ["arts plastiques"] = "Arts pla.",
        ["education musicale"] = "Musique", ["sciences physiques"] = "Sc. phys.", ["informatique"] = "Info",
        ["sciences economiques et sociales"] = "SES",
    };

    private static readonly HashSet<string> Titres = new(StringComparer.OrdinalIgnoreCase) { "M", "M.", "Mme", "Mlle", "Mr", "Mrs", "Dr", "Pr" };

    public static string Matiere(string nom) => Matieres.GetValueOrDefault(Cle(nom), nom);

    /// <summary>« Abdoulaye Boubacar » → « A. Boubacar » ; « Mme Traoré » reste tel quel.</summary>
    public static string Personne(string nom)
    {
        var mots = nom.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return mots.Length < 2 || Titres.Contains(mots[0]) ? nom : $"{mots[0][0]}. {string.Join(' ', mots[1..])}";
    }

    private static string Cle(string nom)
    {
        var sans = new string(nom.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsLetter(c) ? c : ' ').ToArray());
        return string.Join(' ', sans.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}

/// <summary>Un cours placé : colonne du jour (0 = première colonne), rangée de début et nombre de rangées (fusion).
/// Voie/NombreVoies : deux cours qui se chevauchent (conflit) se partagent la largeur de la colonne.</summary>
public sealed record BlocEdt(
    int Colonne, TimeSpan Debut, TimeSpan Fin, string Matiere, string Intervenant, string? Salle, CouleurMatiere Couleurs,
    int LigneDebut, int NombreLignes, int Voie = 0, int NombreVoies = 1)
{
    public string Horaire => $"{Debut:hh\\hmm} – {Fin:hh\\hmm}";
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
    /// de la première à la dernière heure de cours, longues plages vides en « Pause » ; rangées d'une heure, de 30 ou de 15 minutes selon les horaires réels.</summary>
    public static DocumentEmploiDuTemps Construire(
        string sujet, bool modeClasse, IEnumerable<CreneauEdtApiDto> creneaux,
        IReadOnlyDictionary<Guid, string> nomsMatieres, IReadOnlyDictionary<Guid, string> nomsIntervenants,
        IdentiteEcoleEdt ecole, AnneeScolaireApiDto? annee, DateTime editeLe, PeriodeEdtApiDto? periode = null)
    {
        var liste = creneaux.OrderBy(c => c.JourSemaine).ThenBy(c => c.HeureDebut).ThenBy(c => c.HeureFin).ToList();
        Func<CreneauEdtApiDto, Guid> intervenant = modeClasse ? c => c.EnseignantId : c => c.ClasseId;

        // De la première heure de cours à la dernière (arrondies à l'heure) ; 8h–18h si la semaine est vide.
        var heureMin = liste.Count == 0 ? TimeSpan.FromHours(8) : TimeSpan.FromHours(liste.Min(c => Math.Floor(c.HeureDebut.TotalHours)));
        var heureMax = liste.Count == 0 ? TimeSpan.FromHours(18) : TimeSpan.FromHours(liste.Max(c => Math.Ceiling(c.HeureFin.TotalHours)));

        // Heures pleines sans aucun cours de la semaine ; une suite d'au moins 2 devient une seule bande « Pause ».
        var heuresPause = new HashSet<TimeSpan>();
        var vides = new List<TimeSpan>();
        for (var h = heureMin; h <= heureMax; h += TimeSpan.FromHours(1))
        {
            var fin = h + TimeSpan.FromHours(1);
            if (h < heureMax && !liste.Any(c => c.HeureDebut < fin && c.HeureFin > h)) { vides.Add(h); continue; }
            if (vides.Count >= 2) heuresPause.UnionWith(vides);
            vides.Clear();
        }

        var pas = liste.All(c => c.HeureDebut.Minutes == 0 && c.HeureFin.Minutes == 0) ? 60
            : liste.All(c => c.HeureDebut.Minutes % 30 == 0 && c.HeureFin.Minutes % 30 == 0) ? 30 : 15;
        var plages = new List<PlageEdt>();
        for (var t = heureMin; t < heureMax; t += TimeSpan.FromMinutes(pas))
        {
            var fin = t + TimeSpan.FromMinutes(pas);
            if (!heuresPause.Contains(TimeSpan.FromHours(Math.Floor(t.TotalHours)))) plages.Add(new PlageEdt(t, fin));
            else if (plages.Count > 0 && plages[^1].Pause) plages[^1] = plages[^1] with { Fin = fin };
            else plages.Add(new PlageEdt(t, fin, Pause: true));
        }

        var nbJours = liste.Any(c => c.JourSemaine == 7) ? 7 : 6;
        // Toutes les matières de l'école, pas seulement celles de la grille : une matière garde la même couleur partout (RAPPORT.md §163).
        var couleurs = PaletteMatieres.PourGrille(nomsMatieres.Keys.Concat(liste.Select(c => c.MatiereId)));

        var blocs = new List<BlocEdt>();
        foreach (var jour in liste.Where(c => c.JourSemaine is >= 1 and <= 7).GroupBy(c => c.JourSemaine))
        {
            var duJour = jour.Select(c =>
            {
                // Arrondi au pas (un horaire hors grille de 15 min reste dans sa rangée la plus proche, jamais vide).
                var ligne = Math.Max(0, plages.FindLastIndex(p => p.Debut <= c.HeureDebut));
                var fin = plages.FindIndex(p => p.Fin >= c.HeureFin) is var f and >= 0 ? f + 1 : plages.Count;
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

        var courte = periode is not null && EstCourte(periode.DateDebut, periode.DateFin);
        var lundi = periode is null ? default : Lundi(periode.DateDebut);
        return new DocumentEmploiDuTemps(
            ecole, $"Emploi du temps — {sujet}", sujet,
            annee is null ? null : $"Année scolaire {annee.Libelle}",
            courte ? LibelleSemaine(periode!.DateDebut, periode.DateFin)
            : periode is not null ? $"Valable du {periode.DateDebut.ToString("d MMMM yyyy", Fr)} au {periode.DateFin.ToString("d MMMM yyyy", Fr)}"
            : annee is null ? null : $"Valable du {annee.DateDebut.ToString("d MMMM yyyy", Fr)} au {annee.DateFin.ToString("d MMMM yyyy", Fr)}",
            LibellesJours[..nbJours].Select((j, i) => courte ? $"{j} {lundi.AddDays(i):dd/MM}" : j).ToList(), plages, pas, blocs, legende, editeLe, modeClasse);
    }

    /// <summary>Période d'au plus 31 jours (une semaine, une quinzaine) : jours datés, en-tête « Semaine du … ».</summary>
    public static bool EstCourte(DateTime debut, DateTime fin) => GenieSoft.Domain.Entities.PeriodeEdt.EstCourte(debut, fin);

    public static DateTime Lundi(DateTime jour) => jour.Date.AddDays(-(((int)jour.DayOfWeek + 6) % 7));

    /// <summary>« Semaine du 17 au 22 novembre 2026 », « Semaine du 30 novembre au 5 décembre 2026 », années différentes en entier.</summary>
    public static string LibelleSemaine(DateTime debut, DateTime fin) =>
        debut.Year != fin.Year ? $"Semaine du {debut.ToString("d MMMM yyyy", Fr)} au {fin.ToString("d MMMM yyyy", Fr)}"
        : debut.Month != fin.Month ? $"Semaine du {debut.ToString("d MMMM", Fr)} au {fin.ToString("d MMMM yyyy", Fr)}"
        : $"Semaine du {debut.Day} au {fin.ToString("d MMMM yyyy", Fr)}";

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

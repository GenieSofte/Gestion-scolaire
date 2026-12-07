using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Travail 17b : les périodes proposées dans l'onglet Encaissements (choix rapides d'abord, saisie libre en dernier).</summary>
public enum PeriodeEncaissements { Aujourdhui, Semaine, Mois, MoisPrecis, Annee, Dates }

/// <summary>Un reçu de l'onglet Encaissements : ce que la famille a en main. Un reçu annulé reste visible, barré, hors total.</summary>
public sealed record LigneEncaissement(Guid RecuId, DateTime Date, string Numero, string Eleve, string Classe, string Mode, decimal Montant, bool Annule)
{
    /// <summary>Vide pour un reçu saisi sans heure : on n'affiche pas un « 00:00 » trompeur.</summary>
    public string TexteHeure => Date.TimeOfDay == TimeSpan.Zero ? string.Empty : Date.ToString("HH:mm", CultureInfo.InvariantCulture);
    public string TexteJour => Date.ToString("dd/MM", CultureInfo.InvariantCulture);
    public string TexteDate => Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    public string TexteMontant => JournalEncaissements.Fcfa(Montant);
    public string NomAccessible => $"Reçu {Numero}, {Eleve}, {Mode}, {TexteMontant}{(Annule ? ", annulé" : "")}";
}

/// <summary>Un jour (ou un mois au-delà de la semaine), avec son sous-total des reçus valides.</summary>
public sealed record GroupeEncaissements(string Titre, decimal SousTotal, IReadOnlyList<LigneEncaissement> Lignes)
{
    public string TexteSousTotal => JournalEncaissements.Fcfa(SousTotal);
}

/// <summary>Travail 17b : calculs purs de l'onglet Encaissements (bornes de période, filtres, regroupement), testés sans interface.</summary>
public static class JournalEncaissements
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Reçus → lignes : le mode vient des paiements du reçu (« Plusieurs modes » s'ils diffèrent).</summary>
    public static List<LigneEncaissement> Construire(
        IEnumerable<RecuApiDto> recus, IReadOnlyCollection<PaiementApiDto> paiements, IReadOnlyDictionary<Guid, string> modes,
        Func<Guid, (string Nom, string Classe)> eleve)
    {
        var parRecu = paiements.Where(p => p.RecuId is not null).ToLookup(p => p.RecuId!.Value);
        var parId = paiements.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
        return recus.Select(r =>
        {
            var modesRecu = parRecu[r.Id].Select(p => p.ModePaiementId).ToList();
            if (modesRecu.Count == 0 && r.PaiementId is { } pid && parId.TryGetValue(pid, out var p)) modesRecu.Add(p.ModePaiementId);
            var distincts = modesRecu.Distinct().ToList();
            var mode = distincts.Count switch
            {
                0 => "—",
                1 => modes.GetValueOrDefault(distincts[0], "—"),
                _ => "Plusieurs modes",
            };
            var (nom, classe) = eleve(r.EleveId);
            return new LigneEncaissement(r.Id, Local(r.DateEmission), r.NumeroRecu, nom, classe, mode, r.Montant, r.Annule);
        }).ToList();
    }

    /// <summary>Bornes incluses [début, fin] de la période, en jours entiers. La semaine commence le lundi.</summary>
    public static (DateTime Debut, DateTime Fin) Bornes(PeriodeEncaissements periode, DateTime aujourdHui, DateTime moisPrecis,
        DateTime debutAnnee, DateTime finAnnee, DateTime? debutLibre, DateTime? finLibre)
    {
        var jour = aujourdHui.Date;
        var premierDuMois = new DateTime(moisPrecis.Year, moisPrecis.Month, 1);
        return periode switch
        {
            PeriodeEncaissements.Aujourdhui => (jour, jour),
            PeriodeEncaissements.Semaine => (jour.AddDays(-(((int)jour.DayOfWeek + 6) % 7)), jour),
            PeriodeEncaissements.Mois => (new DateTime(jour.Year, jour.Month, 1), jour),
            PeriodeEncaissements.MoisPrecis => (premierDuMois, premierDuMois.AddMonths(1).AddDays(-1)),
            PeriodeEncaissements.Dates => ((debutLibre ?? debutAnnee).Date, (finLibre ?? finAnnee).Date),
            _ => (debutAnnee.Date, finAnnee.Date),
        };
    }

    /// <summary>Message clair si les dates choisies ne conviennent pas, sinon null.</summary>
    public static string? VerifierDates(DateTime? debut, DateTime? fin, DateTime debutAnnee, DateTime finAnnee)
    {
        if (debut is null || fin is null) return "Choisissez une date de début et une date de fin.";
        if (debut.Value.Date > fin.Value.Date) return "La date de début doit être avant la date de fin.";
        if (debut.Value.Date < debutAnnee.Date || fin.Value.Date > finAnnee.Date)
            return $"Choisissez des dates dans l'année scolaire (du {debutAnnee:dd/MM/yyyy} au {finAnnee:dd/MM/yyyy}).";
        return null;
    }

    public static IEnumerable<LigneEncaissement> Filtrer(IEnumerable<LigneEncaissement> lignes, DateTime debut, DateTime fin, string? mode, string? recherche)
    {
        var terme = recherche?.Trim();
        return lignes.Where(l => l.Date.Date >= debut.Date && l.Date.Date <= fin.Date
            && (string.IsNullOrEmpty(mode) || l.Mode == mode)
            && (string.IsNullOrEmpty(terme)
                || l.Eleve.Contains(terme, StringComparison.OrdinalIgnoreCase)
                || l.Numero.Contains(terme, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>Total des reçus valides : un reçu annulé n'est jamais compté.</summary>
    public static decimal Total(IEnumerable<LigneEncaissement> lignes) => lignes.Where(l => !l.Annule).Sum(l => l.Montant);

    /// <summary>Aujourd'hui, Hier, puis un groupe par jour sur la semaine écoulée, puis un groupe par mois.</summary>
    public static List<GroupeEncaissements> Grouper(IEnumerable<LigneEncaissement> lignes, DateTime aujourdHui, bool recentEnHaut)
    {
        var jour = aujourdHui.Date;
        var triees = recentEnHaut ? lignes.OrderByDescending(l => l.Date) : lignes.OrderBy(l => l.Date);
        return triees
            .GroupBy(l => Titre(l.Date.Date, jour))
            .Select(g => new GroupeEncaissements(g.Key, Total(g), g.ToList()))
            .ToList();
    }

    private static string Titre(DateTime date, DateTime jour)
    {
        if (date == jour) return "Aujourd'hui";
        if (date == jour.AddDays(-1)) return "Hier";
        if (date > jour.AddDays(-7) && date < jour) return Majuscule(date.ToString("dddd d MMMM", Fr));
        return Majuscule(date.ToString("MMMM yyyy", Fr));
    }

    private static string Majuscule(string texte) => texte.Length == 0 ? texte : char.ToUpper(texte[0], Fr) + texte[1..];

    private static DateTime Local(DateTime date) => date.Kind == DateTimeKind.Utc ? date.ToLocalTime() : date;

    public static string Fcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + " FCFA";
}

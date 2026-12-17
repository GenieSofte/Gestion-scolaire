using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Regles;

/// <summary>Travail 24d : ce que permet le statut d'une année, la même règle sur le serveur (synchronisation) et sur le poste (avant
/// d'écrire). Clôturée : rien ne change, sauf l'encaissement du reste dû (Travail 12a). En préparation : on prépare (classes, tarifs,
/// emploi du temps, préinscriptions), mais on ne crée ni paiement, ni évaluation, ni note, ni présence. Une ligne déjà là est tolérée.</summary>
/// <summary>Une année telle que le calcul du statut la connaît (dates + réouverture exceptionnelle).</summary>
public sealed record AnneeDatee(Guid Id, DateTime DateDebut, DateTime DateFin, bool Rouverte = false);

public static class ReglesStatutAnnee
{
    public const string MessageEnPreparation =
        "Cette année est en préparation : les paiements, les notes et les présences ouvriront quand elle sera en cours.";

    /// <summary>Travail 12a : encaisser le reste dû d'une année passée reste possible.</summary>
    public static readonly IReadOnlySet<string> TablesHorsVerrouCloture =
        new HashSet<string> { "paiement", "recu", "remboursement", "echeancier", "crediteleve" };

    public static readonly IReadOnlySet<string> TablesFermeesEnPreparation =
        new HashSet<string> { "paiement", "evaluation", "note", "presence" };

    /// <summary>Lien vers l'année, direct ou par la ligne parente : propriété → table de la ligne parente (null = l'année elle-même).</summary>
    public static readonly (string Propriete, string? TableParente)[] LiensAnnee =
    [
        ("AnneeScolaireId", null), ("ClasseId", "classe"), ("PeriodeId", "periodenotation"),
        ("InscriptionId", "inscription"), ("EvaluationId", "evaluation"), ("EcheancierId", "echeancier"),
    ];

    /// <summary>Le statut d'une année se CALCULE à partir des dates (RAPPORT §218) ; il n'est plus choisi à la main.
    /// L'année en cours est la plus ancienne qui n'est pas encore finie : le lendemain de la fin d'une année, la suivante
    /// devient donc en cours, même pendant les vacances. Si toutes sont finies, la plus récente reste en cours (il y a toujours
    /// une année en cours). Avant elle : clôturées (sauf réouverture exceptionnelle). Après elle : en préparation.</summary>
    /// <param name="aujourdHui">Jour UTC (DateTime.UtcNow), le même sur le poste et le serveur pour basculer le même jour.</param>
    public static StatutAnneeScolaire Calculer(Guid id, IReadOnlyCollection<AnneeDatee> annees, DateTime aujourdHui)
    {
        var jour = aujourdHui.Date;
        var triees = annees.OrderBy(a => DatesCalendaires.Normaliser(a.DateDebut)).ToList();
        var annee = triees.FirstOrDefault(a => a.Id == id);
        if (annee is null) return StatutAnneeScolaire.EnCours;
        var courante = triees.FirstOrDefault(a => DatesCalendaires.Normaliser(a.DateFin) >= jour) ?? triees[^1];
        if (annee.Id == courante.Id) return StatutAnneeScolaire.EnCours;
        if (DatesCalendaires.Normaliser(annee.DateDebut) > DatesCalendaires.Normaliser(courante.DateDebut)) return StatutAnneeScolaire.EnPreparation;
        return annee.Rouverte ? StatutAnneeScolaire.EnCours : StatutAnneeScolaire.Cloturee;
    }

    /// <summary>Le statut calculé d'une année parmi celles de son école (archivées ignorées).</summary>
    public static StatutAnneeScolaire Calculer(AnneeScolaire annee, IEnumerable<AnneeScolaire> annees, DateTime aujourdHui) =>
        Calculer(annee.Id, Datees(annees.Where(a => a.EtablissementId == annee.EtablissementId).Append(annee)), aujourdHui);

    public static List<AnneeDatee> Datees(IEnumerable<AnneeScolaire> annees) =>
        annees.Where(a => !a.EstSupprime).DistinctBy(a => a.Id).Select(a => new AnneeDatee(a.Id, a.DateDebut, a.DateFin, a.RouverteLe is not null)).ToList();

    /// <summary>Le refus d'écriture selon le statut CALCULÉ ; même appel sur le poste (avant d'écrire) et sur le serveur (synchronisation).
    /// Une année en préparation a toujours une année en cours avant elle : la règle « autre année en cours » est donc acquise.</summary>
    public static string? RefusPour(AnneeScolaire annee, IEnumerable<AnneeScolaire> anneesEcole, string nomTable, bool creation, DateTime aujourdHui) =>
        Refus(Calculer(annee, anneesEcole, aujourdHui), nomTable, creation);

    /// <param name="autreAnneeEnCours">Une autre année de l'école est en cours. Sans elle, l'année « en préparation » est la seule de
    /// l'école (école neuve, année jamais ouverte) : on ne bloque pas, sinon une école neuve ne pourrait rien saisir hors ligne.</param>
    /// <returns>Le message du refus, ou null si l'écriture est permise.</returns>
    public static string? Refus(StatutAnneeScolaire statut, string nomTable, bool creation, bool autreAnneeEnCours = true) => statut switch
    {
        // Créer une année passée (pour l'historique) reste permis : c'est son contenu et ses modifications qui sont verrouillés.
        StatutAnneeScolaire.Cloturee when !(creation && nomTable == "anneescolaire") && !TablesHorsVerrouCloture.Contains(nomTable)
            => AnneeScolaire.MessageAnneeCloturee,
        StatutAnneeScolaire.EnPreparation when creation && autreAnneeEnCours && TablesFermeesEnPreparation.Contains(nomTable) => MessageEnPreparation,
        _ => null,
    };
}

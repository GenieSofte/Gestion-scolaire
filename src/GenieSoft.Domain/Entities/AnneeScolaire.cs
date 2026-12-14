using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class AnneeScolaire : EntiteEtablissement
{
    public string Libelle { get; private set; } = null!;
    public DateTime DateDebut { get; private set; }
    public DateTime DateFin { get; private set; }

    /// <summary>Ancien statut enregistré (Travail 12a), gardé pour les postes pas encore mis à jour. Le vrai statut se CALCULE à partir
    /// des dates : <see cref="Regles.ReglesStatutAnnee.Calculer(AnneeScolaire, IEnumerable{AnneeScolaire}, DateTime)"/> (RAPPORT §218).</summary>
    public StatutAnneeScolaire Statut { get; private set; }

    /// <summary>Réouverture exceptionnelle d'une année clôturée (motif et mot de passe exigés, journalisée) ; null = le statut suit les dates.
    /// Posé par le serveur seul, jamais par la synchronisation.</summary>
    public DateTime? RouverteLe { get; private set; }

    public const string MessageAnneeCloturee =
        "Cette année scolaire est clôturée : elle se consulte mais ne se modifie plus. Demandez à la direction de la rouvrir si une correction est nécessaire.";

    private AnneeScolaire()
    {
    }

    /// <summary>Année active d'une école : celle qui couvre <paramref name="aujourdHui"/>, à défaut la plus récente (même choix que le
    /// tableau de bord). Les années archivées sont ignorées.</summary>
    public static AnneeScolaire? Active(IEnumerable<AnneeScolaire> annees, DateTime aujourdHui)
    {
        var actives = annees.Where(a => !a.EstSupprime).ToList();
        var jour = aujourdHui.Date;
        return actives.FirstOrDefault(a => a.DateDebut.Date <= jour && jour <= a.DateFin.Date)
               ?? actives.OrderByDescending(a => a.DateDebut).FirstOrDefault();
    }

    /// <summary>Identifiant tiré de l'école et des deux années civiles (« 2026-2027 » → 2026 et 2027) : deux postes hors ligne qui créent la
    /// même année fabriquent la MÊME ligne, que la synchronisation fusionne au lieu d'en faire un doublon.</summary>
    public static Guid IdentifiantPour(Guid etablissementId, DateTime dateDebut, DateTime dateFin)
        => IdentifiantDeterministe.Pour(etablissementId, Annee(dateDebut), Annee(dateFin));

    private static Guid Annee(DateTime jour) => new(Regles.DatesCalendaires.Normaliser(jour).Year, 0, 0, new byte[8]);

    /// <summary>L'identifiant d'une nouvelle année : celui de sa clé, sauf si une ligne (archivée comprise) le porte déjà, alors un neuf.</summary>
    public static Guid IdentifiantLibre(Guid etablissementId, DateTime dateDebut, DateTime dateFin, Func<Guid, bool> dejaPris)
    {
        var id = IdentifiantPour(etablissementId, dateDebut, dateFin);
        return dejaPris(id) ? Guid.NewGuid() : id;
    }

    public AnneeScolaire(Guid etablissementId, string libelle, DateTime dateDebut, DateTime dateFin, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé de l'année scolaire est obligatoire.");
        Garde.Longueur(libelle, 50, "Le libellé de l'année scolaire");
        if (dateFin <= dateDebut)
            throw new DomainException("La date de fin doit être postérieure à la date de début.");

        Id = id ?? Guid.NewGuid();
        EtablissementId = etablissementId;
        Libelle = libelle;
        DateDebut = DateTime.SpecifyKind(dateDebut, DateTimeKind.Utc);
        DateFin = DateTime.SpecifyKind(dateFin, DateTimeKind.Utc);
        DateCreation = DateTime.UtcNow;
        Statut = StatutAnneeScolaire.EnPreparation;
    }

    /// <summary>Réouverture exceptionnelle, motivée (le motif est journalisé par l'appelant).</summary>
    /// <param name="statutCalcule">Le statut calculé à partir des dates : seule une année clôturée se rouvre.</param>
    public void Rouvrir(string motif, StatutAnneeScolaire statutCalcule, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(motif) || motif.Trim().Length < 5)
            throw new DomainException("Indiquez le motif de la réouverture (au moins 5 caractères).");
        Garde.Longueur(motif, 500, "Le motif de réouverture");
        if (statutCalcule != StatutAnneeScolaire.Cloturee)
            throw new DomainException("Cette année n'est pas clôturée : il n'y a rien à rouvrir.");
        RouverteLe = maintenant;
        Statut = StatutAnneeScolaire.EnCours;
        MarquerModifie(maintenant);
    }

    /// <summary>Referme une année rouverte : elle reprend le statut de ses dates (clôturée).</summary>
    public void Refermer(DateTime maintenant)
    {
        if (RouverteLe is null)
            throw new DomainException("Cette année n'a pas été rouverte : son statut suit déjà ses dates.");
        RouverteLe = null;
        Statut = StatutAnneeScolaire.Cloturee;
        MarquerModifie(maintenant);
    }

    /// <param name="statutCalcule">Le statut calculé à partir des dates : une année clôturée ne se modifie plus.</param>
    public void Modifier(string libelle, DateTime dateDebut, DateTime dateFin, DateTime maintenant, StatutAnneeScolaire statutCalcule)
    {
        if (statutCalcule == StatutAnneeScolaire.Cloturee) throw new DomainException(MessageAnneeCloturee);
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé de l'année scolaire est obligatoire.");
        if (dateFin <= dateDebut)
            throw new DomainException("La date de fin doit être postérieure à la date de début.");

        Libelle = libelle;
        DateDebut = DateTime.SpecifyKind(dateDebut, DateTimeKind.Utc);
        DateFin = DateTime.SpecifyKind(dateFin, DateTimeKind.Utc);
        MarquerModifie(maintenant);
    }
}

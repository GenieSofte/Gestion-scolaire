using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class AnneeScolaire : EntiteEtablissement
{
    public string Libelle { get; private set; } = null!;
    public DateTime DateDebut { get; private set; }
    public DateTime DateFin { get; private set; }

    /// <summary>Travail 12a : posé par le serveur seul (Ouvrir, Cloturer, Rouvrir), jamais par la synchronisation.</summary>
    public StatutAnneeScolaire Statut { get; private set; }

    public const string MessageAnneeCloturee =
        "Cette année scolaire est clôturée : elle se consulte mais ne se modifie plus. Demandez à la direction de la rouvrir si une correction est nécessaire.";

    public bool EstCloturee => Statut == StatutAnneeScolaire.Cloturee;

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

    public AnneeScolaire(Guid etablissementId, string libelle, DateTime dateDebut, DateTime dateFin)
    {
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé de l'année scolaire est obligatoire.");
        Garde.Longueur(libelle, 50, "Le libellé de l'année scolaire");
        if (dateFin <= dateDebut)
            throw new DomainException("La date de fin doit être postérieure à la date de début.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Libelle = libelle;
        DateDebut = DateTime.SpecifyKind(dateDebut, DateTimeKind.Utc);
        DateFin = DateTime.SpecifyKind(dateFin, DateTimeKind.Utc);
        DateCreation = DateTime.UtcNow;
        Statut = StatutAnneeScolaire.EnPreparation;
    }

    /// <summary>Passe l'année « en cours ». <paramref name="autreEnCours"/> : une autre année de l'école déjà en cours (une seule à la fois).</summary>
    public void Ouvrir(bool autreEnCours, DateTime maintenant)
    {
        if (Statut == StatutAnneeScolaire.EnCours) return;
        if (Statut == StatutAnneeScolaire.Cloturee)
            throw new DomainException("Cette année est clôturée : utilisez « Rouvrir » si une correction est nécessaire.");
        if (autreEnCours)
            throw new DomainException("Une autre année est déjà en cours. Clôturez-la avant d'ouvrir celle-ci.");
        Statut = StatutAnneeScolaire.EnCours;
        MarquerModifie(maintenant);
    }

    /// <summary>Fige l'année : plus aucune modification de ses données n'est acceptée.</summary>
    public void Cloturer(DateTime maintenant)
    {
        if (Statut == StatutAnneeScolaire.Cloturee) return;
        if (Statut == StatutAnneeScolaire.EnPreparation)
            throw new DomainException("Cette année n'a jamais été ouverte : elle ne peut pas être clôturée.");
        Statut = StatutAnneeScolaire.Cloturee;
        MarquerModifie(maintenant);
    }

    /// <summary>Réouverture exceptionnelle, motivée (le motif est journalisé par l'appelant).</summary>
    public void Rouvrir(string motif, bool autreEnCours, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(motif) || motif.Trim().Length < 5)
            throw new DomainException("Indiquez le motif de la réouverture (au moins 5 caractères).");
        Garde.Longueur(motif, 500, "Le motif de réouverture");
        if (Statut != StatutAnneeScolaire.Cloturee)
            throw new DomainException("Cette année n'est pas clôturée.");
        if (autreEnCours)
            throw new DomainException("Une autre année est déjà en cours. Clôturez-la avant de rouvrir celle-ci.");
        Statut = StatutAnneeScolaire.EnCours;
        MarquerModifie(maintenant);
    }

    public void Modifier(string libelle, DateTime dateDebut, DateTime dateFin, DateTime maintenant)
    {
        if (EstCloturee) throw new DomainException(MessageAnneeCloturee);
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

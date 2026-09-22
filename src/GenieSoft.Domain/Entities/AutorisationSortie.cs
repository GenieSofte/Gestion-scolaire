using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class AutorisationSortie : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public DateTime Date { get; private set; }
    public TimeSpan? HeureDebut { get; private set; }
    public TimeSpan? HeureFin { get; private set; }
    public string? Motif { get; private set; }
    public string NomPersonneAutorisee { get; private set; } = null!;
    public string? TelephonePersonneAutorisee { get; private set; }
    public bool ConsentementParentPapier { get; private set; }
    public StatutAutorisationSortie Statut { get; private set; }
    public Guid? EnregistrePar { get; private set; }

    private AutorisationSortie()
    {
    }

    public AutorisationSortie(
        Guid etablissementId,
        Guid eleveId,
        DateTime date,
        string nomPersonneAutorisee,
        TimeSpan? heureDebut = null,
        TimeSpan? heureFin = null,
        string? motif = null,
        string? telephonePersonneAutorisee = null,
        bool consentementParentPapier = false,
        Guid? enregistrePar = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (string.IsNullOrWhiteSpace(nomPersonneAutorisee))
            throw new DomainException("Le nom de la personne autorisée est obligatoire.");
        Garde.Longueur(motif, 500, "Le motif");
        Garde.Longueur(nomPersonneAutorisee, 150, "Le nom de la personne autorisée");
        Garde.Longueur(telephonePersonneAutorisee, 30, "Le téléphone de la personne autorisée");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        Date = DateTime.SpecifyKind(date, DateTimeKind.Utc);
        HeureDebut = heureDebut;
        HeureFin = heureFin;
        Motif = motif;
        NomPersonneAutorisee = nomPersonneAutorisee;
        TelephonePersonneAutorisee = telephonePersonneAutorisee;
        ConsentementParentPapier = consentementParentPapier;
        Statut = StatutAutorisationSortie.EnAttente;
        EnregistrePar = enregistrePar;
        DateCreation = DateTime.UtcNow;
    }

    public void ChangerStatut(StatutAutorisationSortie nouveauStatut, DateTime maintenant)
    {
        Statut = nouveauStatut;
        MarquerModifie(maintenant);
    }
}

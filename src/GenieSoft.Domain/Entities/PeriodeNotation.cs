using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class PeriodeNotation : EntiteEtablissement
{
    public Guid AnneeScolaireId { get; private set; }
    public string Nom { get; private set; } = null!;
    public DateTime DateDebut { get; private set; }
    public DateTime DateFin { get; private set; }
    public bool Cloturee { get; private set; }
    public bool EnCours { get; private set; }

    private PeriodeNotation()
    {
    }

    public PeriodeNotation(Guid etablissementId, Guid anneeScolaireId, string nom, DateTime dateDebut, DateTime dateFin)
    {
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la période de notation est obligatoire.");
        if (dateFin <= dateDebut)
            throw new DomainException("La date de fin doit être postérieure à la date de début.");
        Garde.Longueur(nom, 50, "Le nom de la période de notation");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        AnneeScolaireId = anneeScolaireId;
        Nom = nom;
        DateDebut = DateTime.SpecifyKind(dateDebut, DateTimeKind.Utc);
        DateFin = DateTime.SpecifyKind(dateFin, DateTimeKind.Utc);
        Cloturee = false;
        EnCours = false;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Vrai si la période est en cours le <paramref name="jour"/> donné : ses dates le contiennent et elle n'est pas clôturée.
    /// CALCULÉ d'après les dates (RAPPORT.md §96, Phase 1) : le drapeau <see cref="EnCours"/> n'a jamais pu être positionné par
    /// aucun code, si bien que « Aucune période active » s'affichait en permanence sur le tableau de bord.</summary>
    public bool EstEnCoursLe(DateTime jour)
    {
        if (Cloturee)
            return false;

        var j = jour.Date;
        return Regles.DatesCalendaires.Normaliser(DateDebut) <= j && j <= Regles.DatesCalendaires.Normaliser(DateFin);
    }

    public void Modifier(string nom, DateTime dateDebut, DateTime dateFin, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la période de notation est obligatoire.");
        if (dateFin <= dateDebut)
            throw new DomainException("La date de fin doit être postérieure à la date de début.");

        Nom = nom;
        DateDebut = DateTime.SpecifyKind(dateDebut, DateTimeKind.Utc);
        DateFin = DateTime.SpecifyKind(dateFin, DateTimeKind.Utc);
        MarquerModifie(maintenant);
    }
}

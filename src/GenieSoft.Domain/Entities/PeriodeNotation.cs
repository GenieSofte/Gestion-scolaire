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

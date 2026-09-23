using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class AnneeScolaire : EntiteEtablissement
{
    public string Libelle { get; private set; } = null!;
    public DateTime DateDebut { get; private set; }
    public DateTime DateFin { get; private set; }

    private AnneeScolaire()
    {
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
    }

    public void Modifier(string libelle, DateTime dateDebut, DateTime dateFin, DateTime maintenant)
    {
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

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

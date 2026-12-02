using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Date limite d'un type de frais pour une période et une année (Finances, Travail 1d). Elle est COPIÉE sur le frais de l'élève
/// au moment où il lui est appliqué : la changer ensuite ne touche pas ce qui est déjà facturé. Une ligne par type × période × année,
/// avec un identifiant tiré de cette clé pour que deux postes convergent.</summary>
public sealed class EcheanceFrais : EntiteEtablissement
{
    public Guid TypeFraisId { get; private set; }
    public Guid PeriodeFraisId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public DateTime DateLimite { get; private set; }

    private EcheanceFrais()
    {
    }

    public EcheanceFrais(Guid etablissementId, Guid typeFraisId, Guid periodeFraisId, AnneeScolaire annee, DateTime dateLimite)
    {
        if (typeFraisId == Guid.Empty)
            throw new DomainException("Le type de frais est obligatoire.");
        if (periodeFraisId == Guid.Empty)
            throw new DomainException("La période de frais est obligatoire.");
        Id = IdentifiantPour(etablissementId, typeFraisId, periodeFraisId, annee.Id);
        EtablissementId = etablissementId;
        TypeFraisId = typeFraisId;
        PeriodeFraisId = periodeFraisId;
        AnneeScolaireId = annee.Id;
        DefinirDate(dateLimite, annee);
        DateCreation = DateTime.UtcNow;
    }

    public static Guid IdentifiantPour(Guid etablissementId, Guid typeFraisId, Guid periodeFraisId, Guid anneeScolaireId) =>
        IdentifiantDeterministe.Pour(etablissementId, typeFraisId, periodeFraisId, anneeScolaireId);

    public void Modifier(DateTime dateLimite, AnneeScolaire annee, DateTime maintenant)
    {
        if (annee.Id != AnneeScolaireId)
            throw new DomainException("La date limite appartient à une autre année scolaire.");
        DefinirDate(dateLimite, annee);
        MarquerModifie(maintenant);
    }

    private void DefinirDate(DateTime dateLimite, AnneeScolaire annee)
    {
        VerifierDansAnnee(dateLimite, annee);
        DateLimite = DateTime.SpecifyKind(dateLimite.Date, DateTimeKind.Utc);
    }

    public static void VerifierDansAnnee(DateTime dateLimite, AnneeScolaire annee)
    {
        if (dateLimite.Date < annee.DateDebut.Date || dateLimite.Date > annee.DateFin.Date)
            throw new DomainException($"La date limite doit tomber dans l'année scolaire {annee.Libelle}.");
    }
}

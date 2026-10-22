using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class PeriodeFrais : EntiteBase, IEntiteHybrideEtablissement
{
    public string Code { get; private set; } = null!;
    public string Libelle { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private PeriodeFrais()
    {
    }

    public PeriodeFrais(string code, string libelle, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code de la période de frais est obligatoire.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé de la période de frais est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Une période de frais système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Une période de frais personnalisée doit appartenir à un établissement.");
        Garde.Longueur(code, 50, "Le code");
        Garde.Longueur(libelle, 150, "Le libellé");

        Id = Guid.NewGuid();
        Code = code;
        Libelle = libelle;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Corrige le libellé (RAPPORT.md §100, Phase 1). Le CODE ne change jamais : il identifie la période. Une période fournie par GénieSchool ne se
    /// renomme pas.</summary>
    public void Renommer(string libelle, DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException($"« {Libelle} » est une période de frais fournie par GénieSchool et ne peut pas être renommée.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé de la période de frais est obligatoire.");
        Garde.Longueur(libelle, 150, "Le libellé");

        Libelle = libelle;
        MarquerModifie(maintenant);
    }
}

using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Classe qui ne reçoit pas un type de frais alors que son niveau a un montant (Finances, Travail 1d) : les classes concernées
/// découlent des montants par niveau, et seule l'exception s'enregistre. Retirer l'exclusion l'archive ; la remettre la restaure,
/// sur la même ligne (identifiant tiré de type × classe).</summary>
public sealed class ClasseExclueFrais : EntiteEtablissement
{
    public Guid TypeFraisId { get; private set; }
    public Guid ClasseId { get; private set; }

    private ClasseExclueFrais()
    {
    }

    public ClasseExclueFrais(Guid etablissementId, Guid typeFraisId, Guid classeId)
    {
        if (typeFraisId == Guid.Empty)
            throw new DomainException("Le type de frais est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        Id = IdentifiantPour(etablissementId, typeFraisId, classeId);
        EtablissementId = etablissementId;
        TypeFraisId = typeFraisId;
        ClasseId = classeId;
        DateCreation = DateTime.UtcNow;
    }

    public static Guid IdentifiantPour(Guid etablissementId, Guid typeFraisId, Guid classeId) =>
        IdentifiantDeterministe.Pour(etablissementId, typeFraisId, classeId);
}

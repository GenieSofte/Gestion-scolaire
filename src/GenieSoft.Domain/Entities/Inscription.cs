using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Inscription : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public Guid ClasseId { get; private set; }
    public TypeInscription TypeInscription { get; private set; }
    public StatutInscription StatutInscription { get; private set; }
    public DateTime? DateValidation { get; private set; }
    public Guid? ValidePar { get; private set; }

    private Inscription()
    {
    }

    public Inscription(
        Guid etablissementId,
        Guid eleveId,
        Guid anneeScolaireId,
        Guid classeId,
        TypeInscription typeInscription,
        DateTime? dateValidation = null,
        Guid? validePar = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        AnneeScolaireId = anneeScolaireId;
        ClasseId = classeId;
        TypeInscription = typeInscription;
        StatutInscription = StatutInscription.Provisoire;
        DateValidation = dateValidation.HasValue ? DateTime.SpecifyKind(dateValidation.Value, DateTimeKind.Utc) : null;
        ValidePar = validePar;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Changement de classe en cours d'année (RAPPORT.md §223) : la même inscription change de classe, jamais supprimée ni recréée,
    /// pour que paiements, documents et historique restent attachés. La classe cible (même année, pas archivée) est vérifiée par l'appelant.</summary>
    public void ChangerClasse(Guid classeId, DateTime maintenant)
    {
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        if (classeId == ClasseId)
            throw new DomainException("L'élève est déjà dans cette classe : choisissez une autre classe.");
        ClasseId = classeId;
        MarquerModifie(maintenant);
    }
}

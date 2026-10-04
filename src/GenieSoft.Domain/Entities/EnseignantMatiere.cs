using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Matière qu'un enseignant est qualifié/affecté à enseigner, de
/// façon générale — profil de l'enseignant, indépendant de toute classe ou
/// année scolaire (contrairement à <see cref="AffectationEnseignant"/>, qui
/// lie Enseignant+Classe+Matière+AnnéeScolaire pour une affectation
/// d'emploi du temps précise).</summary>
public sealed class EnseignantMatiere : EntiteEtablissement
{
    public Guid EnseignantId { get; private set; }
    public Guid MatiereId { get; private set; }

    private EnseignantMatiere()
    {
    }

    public EnseignantMatiere(Guid etablissementId, Guid enseignantId, Guid matiereId)
    {
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant est obligatoire.");
        if (matiereId == Guid.Empty)
            throw new DomainException("La matière est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EnseignantId = enseignantId;
        MatiereId = matiereId;
        DateCreation = DateTime.UtcNow;
    }
}

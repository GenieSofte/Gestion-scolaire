using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class CoefficientMatiere : EntiteEtablissement
{
    public Guid MatiereId { get; private set; }
    public Guid NiveauClasseId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public decimal Coefficient { get; private set; }

    private CoefficientMatiere()
    {
    }

    public CoefficientMatiere(Guid etablissementId, Guid matiereId, Guid niveauClasseId, Guid anneeScolaireId, decimal coefficient)
    {
        if (matiereId == Guid.Empty)
            throw new DomainException("La matière est obligatoire.");
        if (niveauClasseId == Guid.Empty)
            throw new DomainException("Le niveau de classe est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (coefficient <= 0)
            throw new DomainException("Le coefficient doit être strictement positif.");
        Garde.Montant(coefficient, 5, 2, "Le coefficient");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        MatiereId = matiereId;
        NiveauClasseId = niveauClasseId;
        AnneeScolaireId = anneeScolaireId;
        Coefficient = coefficient;
        DateCreation = DateTime.UtcNow;
    }
}

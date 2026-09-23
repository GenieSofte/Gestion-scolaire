using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class AffectationEnseignant : EntiteEtablissement
{
    public Guid EnseignantId { get; private set; }
    public Guid ClasseId { get; private set; }
    public Guid MatiereId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public decimal? Coefficient { get; private set; }
    public decimal? HeuresParSemaine { get; private set; }
    public bool ProfesseurPrincipal { get; private set; }

    private AffectationEnseignant()
    {
    }

    public AffectationEnseignant(
        Guid etablissementId,
        Guid enseignantId,
        Guid classeId,
        Guid matiereId,
        Guid anneeScolaireId,
        decimal? coefficient = null,
        decimal? heuresParSemaine = null,
        bool professeurPrincipal = false)
    {
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        if (matiereId == Guid.Empty)
            throw new DomainException("La matière est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (coefficient.HasValue)
            Garde.Montant(coefficient.Value, 5, 2, "Le coefficient");
        if (heuresParSemaine.HasValue)
            Garde.Montant(heuresParSemaine.Value, 5, 2, "Les heures par semaine");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EnseignantId = enseignantId;
        ClasseId = classeId;
        MatiereId = matiereId;
        AnneeScolaireId = anneeScolaireId;
        Coefficient = coefficient;
        HeuresParSemaine = heuresParSemaine;
        ProfesseurPrincipal = professeurPrincipal;
        DateCreation = DateTime.UtcNow;
    }
}

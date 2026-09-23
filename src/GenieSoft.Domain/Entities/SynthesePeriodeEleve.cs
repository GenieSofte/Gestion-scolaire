using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class SynthesePeriodeEleve : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid PeriodeId { get; private set; }
    public Guid ClasseId { get; private set; }
    public string? MoyennesMatieres { get; private set; }
    public decimal? MoyenneGenerale { get; private set; }
    public int? Rang { get; private set; }
    public int? EffectifClasse { get; private set; }
    public bool Validee { get; private set; }

    private SynthesePeriodeEleve()
    {
    }

    public SynthesePeriodeEleve(
        Guid etablissementId,
        Guid eleveId,
        Guid periodeId,
        Guid classeId,
        string? moyennesMatieres,
        decimal? moyenneGenerale,
        int? rang,
        int? effectifClasse)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (periodeId == Guid.Empty)
            throw new DomainException("La période de notation est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        if (moyenneGenerale.HasValue)
            Garde.Montant(moyenneGenerale.Value, 5, 2, "La moyenne générale");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        PeriodeId = periodeId;
        ClasseId = classeId;
        MoyennesMatieres = moyennesMatieres;
        MoyenneGenerale = moyenneGenerale;
        Rang = rang;
        EffectifClasse = effectifClasse;
        Validee = false;
        DateCreation = DateTime.UtcNow;
    }
}

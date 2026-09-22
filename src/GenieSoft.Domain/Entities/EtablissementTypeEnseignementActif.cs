using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Entities;

public sealed class EtablissementTypeEnseignementActif : EntiteEtablissement
{
    public TypeEnseignement TypeEnseignement { get; private set; }
    public DateTime? DateActivation { get; private set; }

    private EtablissementTypeEnseignementActif()
    {
    }

    public EtablissementTypeEnseignementActif(Guid etablissementId, TypeEnseignement typeEnseignement, DateTime? dateActivation = null)
    {
        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        TypeEnseignement = typeEnseignement;
        DateActivation = dateActivation;
        DateCreation = DateTime.UtcNow;
    }
}

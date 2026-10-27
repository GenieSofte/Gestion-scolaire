using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

/// <summary>Le code de rattachement des postes d'une école (voir <see cref="ReglesCodeRattachement"/>). Propre au serveur : jamais synchronisé,
/// n'hérite donc pas d'EntiteBase — aucun poste ne peut le lire ni le changer par la synchronisation. Un seul par école.</summary>
public sealed class CodeRattachementEtablissement
{
    public Guid EtablissementId { get; private set; }
    public string Code { get; private set; } = null!;
    public DateTime CreeLe { get; private set; }

    private CodeRattachementEtablissement()
    {
    }

    public CodeRattachementEtablissement(Guid etablissementId, DateTime maintenant)
    {
        if (etablissementId == Guid.Empty)
            throw new DomainException("L'établissement est obligatoire.");

        EtablissementId = etablissementId;
        Code = ReglesCodeRattachement.Nouveau();
        CreeLe = maintenant;
    }
}

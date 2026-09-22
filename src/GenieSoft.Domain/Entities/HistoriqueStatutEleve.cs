using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class HistoriqueStatutEleve : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public string AncienStatut { get; private set; } = null!;
    public string NouveauStatut { get; private set; } = null!;
    public Guid? ChangePar { get; private set; }

    private HistoriqueStatutEleve()
    {
    }

    public HistoriqueStatutEleve(
        Guid etablissementId,
        Guid eleveId,
        string ancienStatut,
        string nouveauStatut,
        DateTime dateChangement,
        Guid? changePar = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (string.IsNullOrWhiteSpace(ancienStatut))
            throw new DomainException("L'ancien statut est obligatoire.");
        if (string.IsNullOrWhiteSpace(nouveauStatut))
            throw new DomainException("Le nouveau statut est obligatoire.");
        Garde.Longueur(ancienStatut, 50, "L'ancien statut");
        Garde.Longueur(nouveauStatut, 50, "Le nouveau statut");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        AncienStatut = ancienStatut;
        NouveauStatut = nouveauStatut;
        ChangePar = changePar;
        DateCreation = dateChangement;
    }
}

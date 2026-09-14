using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class SyntheseFinanciereEleve : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public decimal TotalDu { get; private set; }
    public decimal TotalPaye { get; private set; }
    public decimal SoldeRestant { get; private set; }
    public StatutPaiementEleve StatutPaiement { get; private set; }

    private SyntheseFinanciereEleve()
    {
    }

    public SyntheseFinanciereEleve(Guid etablissementId, Guid eleveId, decimal totalDu, decimal totalPaye, decimal soldeRestant, StatutPaiementEleve statutPaiement)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        TotalDu = totalDu;
        TotalPaye = totalPaye;
        SoldeRestant = soldeRestant;
        StatutPaiement = statutPaiement;
        DateCreation = DateTime.UtcNow;
    }

    public void Recalculer(decimal totalDu, decimal totalPaye, decimal soldeRestant, StatutPaiementEleve statutPaiement, DateTime maintenant)
    {
        TotalDu = totalDu;
        TotalPaye = totalPaye;
        SoldeRestant = soldeRestant;
        StatutPaiement = statutPaiement;
        MarquerModifie(maintenant);
    }
}

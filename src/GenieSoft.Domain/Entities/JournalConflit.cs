using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class JournalConflit : EntiteEtablissement
{
    public string NomTable { get; private set; } = null!;
    public Guid EnregistrementId { get; private set; }
    public Guid? AppareilSource1Id { get; private set; }
    public Guid? AppareilSource2Id { get; private set; }
    public string? DonneesConflit { get; private set; }
    public StatutConflit Statut { get; private set; }
    public DateTime DetecteLe { get; private set; }
    public DateTime? ResoluLe { get; private set; }
    public Guid? ResoluParId { get; private set; }
    public Guid? JournalAuditId { get; private set; }

    private JournalConflit()
    {
    }

    public JournalConflit(
        Guid etablissementId, string nomTable, Guid enregistrementId, Guid? appareilSource1Id,
        Guid? appareilSource2Id, string? donneesConflit, DateTime detecteLe)
    {
        if (string.IsNullOrWhiteSpace(nomTable))
            throw new DomainException("Le nom de la table est obligatoire.");
        if (enregistrementId == Guid.Empty)
            throw new DomainException("L'identifiant de l'enregistrement en conflit est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NomTable = nomTable;
        EnregistrementId = enregistrementId;
        AppareilSource1Id = appareilSource1Id;
        AppareilSource2Id = appareilSource2Id;
        DonneesConflit = donneesConflit;
        Statut = StatutConflit.Detecte;
        DetecteLe = detecteLe;
        DateCreation = DateTime.UtcNow;
    }

    public void ChangerStatut(StatutConflit nouveauStatut, Guid? resoluPar, DateTime maintenant)
    {
        Statut = nouveauStatut;
        if (nouveauStatut is StatutConflit.Resolu or StatutConflit.Ignore)
        {
            ResoluLe = maintenant;
            ResoluParId = resoluPar;
        }
        MarquerModifie(maintenant);
    }
}

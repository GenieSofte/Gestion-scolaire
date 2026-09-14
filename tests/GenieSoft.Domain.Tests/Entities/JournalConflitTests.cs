using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class JournalConflitTests
{
    [Fact]
    public void Constructeur_cree_un_conflit_detecte()
    {
        var appareil1 = Guid.NewGuid();
        var appareil2 = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var detecteLe = DateTime.UtcNow;

        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", enregistrementId, appareil1, appareil2, "{\"champ\":\"nom\"}", detecteLe);

        Assert.NotEqual(Guid.Empty, conflit.Id);
        Assert.Equal("eleve", conflit.NomTable);
        Assert.Equal(enregistrementId, conflit.EnregistrementId);
        Assert.Equal(appareil1, conflit.AppareilSource1Id);
        Assert.Equal(appareil2, conflit.AppareilSource2Id);
        Assert.Equal(StatutConflit.Detecte, conflit.Statut);
        Assert.Equal(detecteLe, conflit.DetecteLe);
        Assert.Null(conflit.ResoluLe);
        Assert.Null(conflit.ResoluParId);
        Assert.Null(conflit.JournalAuditId);
    }

    [Fact]
    public void Constructeur_accepte_appareils_sources_nuls()
    {
        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);

        Assert.Null(conflit.AppareilSource1Id);
        Assert.Null(conflit.AppareilSource2Id);
    }

    [Fact]
    public void Constructeur_refuse_nom_table_vide()
    {
        Assert.Throws<DomainException>(() => new JournalConflit(Guid.NewGuid(), "", Guid.NewGuid(), null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_refuse_enregistrement_id_vide()
    {
        Assert.Throws<DomainException>(() => new JournalConflit(Guid.NewGuid(), "eleve", Guid.Empty, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void ChangerStatut_vers_EnAnalyse_ne_renseigne_pas_resolu()
    {
        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);

        conflit.ChangerStatut(StatutConflit.EnAnalyse, null, DateTime.UtcNow);

        Assert.Equal(StatutConflit.EnAnalyse, conflit.Statut);
        Assert.Null(conflit.ResoluLe);
        Assert.Null(conflit.ResoluParId);
    }

    [Fact]
    public void ChangerStatut_vers_Resolu_renseigne_resolu_le_et_resolu_par()
    {
        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);
        var resoluPar = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        conflit.ChangerStatut(StatutConflit.Resolu, resoluPar, maintenant);

        Assert.Equal(StatutConflit.Resolu, conflit.Statut);
        Assert.Equal(maintenant, conflit.ResoluLe);
        Assert.Equal(resoluPar, conflit.ResoluParId);
    }

    [Fact]
    public void ChangerStatut_vers_Ignore_renseigne_aussi_resolu_le()
    {
        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);
        var maintenant = DateTime.UtcNow;

        conflit.ChangerStatut(StatutConflit.Ignore, null, maintenant);

        Assert.Equal(StatutConflit.Ignore, conflit.Statut);
        Assert.Equal(maintenant, conflit.ResoluLe);
    }
}

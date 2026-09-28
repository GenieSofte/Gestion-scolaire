using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class EntiteEtablissementHelperTests
{
    [Fact]
    public void ObtenirEtablissementId_retourne_l_etablissement_d_une_EntiteEtablissement()
    {
        var etablissementId = Guid.NewGuid();
        var entite = new EntiteEtablissementDeTest(etablissementId);

        Assert.Equal(etablissementId, EntiteEtablissementHelper.ObtenirEtablissementId(entite));
    }

    [Fact]
    public void ObtenirEtablissementId_retourne_l_etablissement_d_une_ligne_hybride_personnalisee()
    {
        var etablissementId = Guid.NewGuid();
        var entite = new EntiteHybrideDeTest(etablissementId);

        Assert.Equal(etablissementId, EntiteEtablissementHelper.ObtenirEtablissementId(entite));
    }

    [Fact]
    public void ObtenirEtablissementId_retourne_null_pour_une_ligne_hybride_systeme()
    {
        var entite = new EntiteHybrideDeTest(null);

        Assert.Null(EntiteEtablissementHelper.ObtenirEtablissementId(entite));
    }

    [Fact]
    public void ObtenirEtablissementId_retourne_null_pour_une_entite_hors_des_deux_familles()
    {
        var entite = new EntiteDeTest("Nom", 1);

        Assert.Null(EntiteEtablissementHelper.ObtenirEtablissementId(entite));
    }

    /// <summary>Cas particulier (Tâche 7) : Etablissement n'est ni EntiteEtablissement
    /// ni IEntiteHybrideEtablissement — c'est l'établissement lui-même, son propre Id
    /// EST l'EtablissementId partout ailleurs dans le système. Sans ce cas explicite,
    /// JournalisationServeurInterceptor (Infrastructure) ne journalise jamais sa
    /// création/modification dans ChangementServeur, et aucun appareil ne le reçoit
    /// jamais par synchronisation.</summary>
    [Fact]
    public void ObtenirEtablissementId_retourne_son_propre_Id_pour_un_Etablissement()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Public);

        Assert.Equal(etablissement.Id, EntiteEtablissementHelper.ObtenirEtablissementId(etablissement));
    }
}

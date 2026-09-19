using GenieSoft.Domain.Common;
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
}

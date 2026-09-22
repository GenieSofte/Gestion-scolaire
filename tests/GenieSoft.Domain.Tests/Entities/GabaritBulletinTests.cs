using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class GabaritBulletinTests
{
    [Fact]
    public void Constructeur_cree_un_gabarit_systeme_valide()
    {
        var gabarit = new GabaritBulletin("Gabarit standard", "<header/>", "<footer/>", null, parDefaut: true, systeme: true, etablissementId: null, validationAvantPublication: false);

        Assert.NotEqual(Guid.Empty, gabarit.Id);
        Assert.Equal("Gabarit standard", gabarit.Nom);
        Assert.True(gabarit.ParDefaut);
        Assert.True(gabarit.Systeme);
        Assert.Null(gabarit.EtablissementId);
        Assert.False(gabarit.ValidationAvantPublication);
    }

    [Fact]
    public void Constructeur_cree_un_gabarit_etablissement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var gabarit = new GabaritBulletin("Gabarit du lycée X", null, null, null, false, systeme: false, etablissementId, validationAvantPublication: true);

        Assert.False(gabarit.Systeme);
        Assert.Equal(etablissementId, gabarit.EtablissementId);
        Assert.True(gabarit.ValidationAvantPublication);
    }

    [Fact]
    public void Constructeur_refuse_nom_vide()
    {
        Assert.Throws<DomainException>(() => new GabaritBulletin("", null, null, null, false, true, null, false));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new GabaritBulletin("Test", null, null, null, false, systeme: true, etablissementId: Guid.NewGuid(), false));
    }

    [Fact]
    public void Constructeur_refuse_non_systeme_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new GabaritBulletin("Test", null, null, null, false, systeme: false, etablissementId: null, false));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_150_caracteres()
    {
        var nom = new string('a', 150);
        var gabarit = new GabaritBulletin(nom, null, null, null, false, true, null, false);
        Assert.Equal(nom, gabarit.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_151_caracteres()
    {
        var nom = new string('a', 151);
        Assert.Throws<DomainException>(() => new GabaritBulletin(nom, null, null, null, false, true, null, false));
    }
}

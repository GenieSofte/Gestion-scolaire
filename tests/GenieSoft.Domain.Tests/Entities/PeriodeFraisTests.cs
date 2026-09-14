using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class PeriodeFraisTests
{
    [Fact]
    public void Constructeur_cree_une_periode_systeme_valide()
    {
        var periode = new PeriodeFrais("ANNUEL", "Annuel", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, periode.Id);
        Assert.Equal("ANNUEL", periode.Code);
        Assert.Equal("Annuel", periode.Libelle);
        Assert.True(periode.Systeme);
        Assert.Null(periode.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_une_periode_etablissement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var periode = new PeriodeFrais("TRIM1", "Trimestre 1", systeme: false, etablissementId: etablissementId);

        Assert.False(periode.Systeme);
        Assert.Equal(etablissementId, periode.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_code_vide()
    {
        Assert.Throws<DomainException>(() => new PeriodeFrais("", "Libelle", true, null));
    }

    [Fact]
    public void Constructeur_refuse_libelle_vide()
    {
        Assert.Throws<DomainException>(() => new PeriodeFrais("CODE", "", true, null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new PeriodeFrais("CODE", "Libelle", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_non_systeme_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new PeriodeFrais("CODE", "Libelle", systeme: false, etablissementId: null));
    }
}

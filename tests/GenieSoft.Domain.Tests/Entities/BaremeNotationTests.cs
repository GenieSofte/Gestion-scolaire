using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class BaremeNotationTests
{
    [Fact]
    public void Constructeur_cree_un_bareme_systeme_sans_etablissement()
    {
        var bareme = new BaremeNotation(20, systeme: true, etablissementId: null, regleArrondi: "0.5");

        Assert.NotEqual(Guid.Empty, bareme.Id);
        Assert.Equal(20, bareme.NoteMaximale);
        Assert.Equal("0.5", bareme.RegleArrondi);
        Assert.True(bareme.Systeme);
        Assert.Null(bareme.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_un_bareme_systeme_avec_un_etablissement()
    {
        Assert.Throws<DomainException>(() => new BaremeNotation(20, systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_bareme_personnalise_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new BaremeNotation(20, systeme: false, etablissementId: null));
    }

    [Fact]
    public void Constructeur_refuse_une_note_maximale_negative_ou_nulle()
    {
        Assert.Throws<DomainException>(() => new BaremeNotation(0, systeme: true, etablissementId: null));
        Assert.Throws<DomainException>(() => new BaremeNotation(-1, systeme: true, etablissementId: null));
    }
}

using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class ModePaiementTests
{
    [Fact]
    public void Constructeur_cree_un_mode_paiement_systeme_valide()
    {
        var mode = new ModePaiement("ESPECES", "Espèces", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, mode.Id);
        Assert.Equal("ESPECES", mode.Code);
        Assert.Equal("Espèces", mode.Libelle);
        Assert.True(mode.Systeme);
        Assert.Null(mode.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_un_mode_paiement_etablissement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var mode = new ModePaiement("MOBILE_MONEY", "Mobile Money", systeme: false, etablissementId: etablissementId);

        Assert.False(mode.Systeme);
        Assert.Equal(etablissementId, mode.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_code_vide()
    {
        Assert.Throws<DomainException>(() => new ModePaiement("", "Libelle", true, null));
    }

    [Fact]
    public void Constructeur_refuse_libelle_vide()
    {
        Assert.Throws<DomainException>(() => new ModePaiement("CODE", "", true, null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new ModePaiement("CODE", "Libelle", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_non_systeme_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new ModePaiement("CODE", "Libelle", systeme: false, etablissementId: null));
    }
}

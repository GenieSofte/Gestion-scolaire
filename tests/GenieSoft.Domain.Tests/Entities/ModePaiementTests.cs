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

    [Fact]
    public void Constructeur_refuse_un_code_trop_long()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new ModePaiement(code, "Libelle", true, null));
    }

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var mode = new ModePaiement(code, "Libelle", true, null);
        Assert.Equal(code, mode.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_trop_long()
    {
        var libelle = new string('a', 151);
        Assert.Throws<DomainException>(() => new ModePaiement("CODE", libelle, true, null));
    }

    [Fact]
    public void Constructeur_accepte_un_libelle_de_exactement_150_caracteres()
    {
        var libelle = new string('a', 150);
        var mode = new ModePaiement("CODE", libelle, true, null);
        Assert.Equal(libelle, mode.Libelle);
    }
}

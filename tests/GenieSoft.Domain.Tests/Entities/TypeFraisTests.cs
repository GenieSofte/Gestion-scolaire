using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class TypeFraisTests
{
    [Fact]
    public void Constructeur_cree_un_type_frais_systeme_valide()
    {
        var type = new TypeFrais("Frais de scolarité", "SCOLARITE", obligatoire: true, recurrent: true, montantDefaut: 50000m, systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, type.Id);
        Assert.Equal("Frais de scolarité", type.Nom);
        Assert.Equal("SCOLARITE", type.Code);
        Assert.True(type.Obligatoire);
        Assert.True(type.Recurrent);
        Assert.Equal(50000m, type.MontantDefaut);
        Assert.True(type.Systeme);
        Assert.Null(type.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_un_type_frais_etablissement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var type = new TypeFrais("Frais de cantine", null, obligatoire: false, recurrent: false, montantDefaut: null, systeme: false, etablissementId: etablissementId);

        Assert.False(type.Systeme);
        Assert.Equal(etablissementId, type.EtablissementId);
        Assert.Null(type.Code);
        Assert.Null(type.MontantDefaut);
    }

    [Fact]
    public void Constructeur_refuse_nom_vide()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("", null, false, false, null, true, null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("Test", null, false, false, null, systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_non_systeme_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("Test", null, false, false, null, systeme: false, etablissementId: null));
    }

    [Fact]
    public void Constructeur_refuse_montant_defaut_negatif_ou_nul()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("Test", null, false, false, 0m, true, null));
        Assert.Throws<DomainException>(() => new TypeFrais("Test", null, false, false, -10m, true, null));
    }
}

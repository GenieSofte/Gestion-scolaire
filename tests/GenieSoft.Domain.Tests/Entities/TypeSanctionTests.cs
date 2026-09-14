using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class TypeSanctionTests
{
    [Fact]
    public void Constructeur_cree_un_type_systeme_valide()
    {
        var type = new TypeSanction("AVERTISSEMENT", "Avertissement", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, type.Id);
        Assert.True(type.Systeme);
        Assert.Null(type.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_un_type_personnalise_valide()
    {
        var etablissementId = Guid.NewGuid();
        var type = new TypeSanction("RETENUE", "Retenue", systeme: false, etablissementId: etablissementId);

        Assert.False(type.Systeme);
        Assert.Equal(etablissementId, type.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_libelle_vide()
    {
        Assert.Throws<DomainException>(() => new TypeSanction("AVERTISSEMENT", "", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeSanction("AVERTISSEMENT", "Avertissement", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_personnalise_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeSanction("AVERTISSEMENT", "Avertissement", systeme: false, etablissementId: null));
    }
}

using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class AppareilTests
{
    [Fact]
    public void Constructeur_cree_un_appareil_valide()
    {
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(etablissementId, "Tablette Direction", "android");

        Assert.NotEqual(Guid.Empty, appareil.Id);
        Assert.Equal("Tablette Direction", appareil.NomAppareil);
        Assert.Equal("android", appareil.TypeAppareil);
        Assert.Null(appareil.DerniereSync);
    }

    [Fact]
    public void Constructeur_refuse_nom_vide()
    {
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), "", "android"));
    }

    [Fact]
    public void Constructeur_refuse_type_vide()
    {
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), "Tablette", ""));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_appareil_de_exactement_150_caracteres()
    {
        var nom = new string('a', 150);
        var appareil = new Appareil(Guid.NewGuid(), nom, "android");
        Assert.Equal(nom, appareil.NomAppareil);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_appareil_de_151_caracteres()
    {
        var nom = new string('a', 151);
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), nom, "android"));
    }

    [Fact]
    public void Constructeur_accepte_un_type_appareil_de_exactement_50_caracteres()
    {
        var type = new string('a', 50);
        var appareil = new Appareil(Guid.NewGuid(), "Tablette", type);
        Assert.Equal(type, appareil.TypeAppareil);
    }

    [Fact]
    public void Constructeur_refuse_un_type_appareil_de_51_caracteres()
    {
        var type = new string('a', 51);
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), "Tablette", type));
    }

    [Fact]
    public void MarquerSynchronise_met_a_jour_derniere_sync()
    {
        var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
        var dateSync = DateTime.UtcNow;

        appareil.MarquerSynchronise(dateSync, dateSync);

        Assert.Equal(dateSync, appareil.DerniereSync);
        Assert.NotNull(appareil.DateModification);
    }
}

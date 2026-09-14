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
    public void MarquerSynchronise_met_a_jour_derniere_sync()
    {
        var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
        var dateSync = DateTime.UtcNow;

        appareil.MarquerSynchronise(dateSync, dateSync);

        Assert.Equal(dateSync, appareil.DerniereSync);
        Assert.NotNull(appareil.DateModification);
    }
}

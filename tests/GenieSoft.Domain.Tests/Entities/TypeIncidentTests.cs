using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class TypeIncidentTests
{
    [Fact]
    public void Constructeur_cree_un_type_systeme_valide()
    {
        var type = new TypeIncident("BAGARRE", "Bagarre", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, type.Id);
        Assert.True(type.Systeme);
        Assert.Null(type.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_un_type_personnalise_valide()
    {
        var etablissementId = Guid.NewGuid();
        var type = new TypeIncident("RETARD_REPETE", "Retards répétés", systeme: false, etablissementId: etablissementId);

        Assert.False(type.Systeme);
        Assert.Equal(etablissementId, type.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_code_vide()
    {
        Assert.Throws<DomainException>(() => new TypeIncident("", "Bagarre", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeIncident("BAGARRE", "Bagarre", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_personnalise_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeIncident("BAGARRE", "Bagarre", systeme: false, etablissementId: null));
    }
}

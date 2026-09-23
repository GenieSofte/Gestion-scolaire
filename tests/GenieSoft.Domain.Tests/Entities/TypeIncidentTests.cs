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

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var type = new TypeIncident(code, "Libelle", systeme: true, etablissementId: null);
        Assert.Equal(code, type.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_code_de_51_caracteres()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new TypeIncident(code, "Libelle", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_libelle_de_exactement_150_caracteres()
    {
        var libelle = new string('a', 150);
        var type = new TypeIncident("CODE", libelle, systeme: true, etablissementId: null);
        Assert.Equal(libelle, type.Libelle);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_de_151_caracteres()
    {
        var libelle = new string('a', 151);
        Assert.Throws<DomainException>(() => new TypeIncident("CODE", libelle, systeme: true, etablissementId: null));
    }
}

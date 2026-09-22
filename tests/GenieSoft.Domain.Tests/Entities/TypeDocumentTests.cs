using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class TypeDocumentTests
{
    [Fact]
    public void Constructeur_cree_un_type_document_systeme_sans_etablissement()
    {
        var type = new TypeDocument("Acte de naissance", obligatoire: true, systeme: true, etablissementId: null);

        Assert.Equal("Acte de naissance", type.Nom);
        Assert.True(type.Obligatoire);
        Assert.True(type.Systeme);
        Assert.Null(type.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_un_type_document_personnalise_avec_etablissement()
    {
        var etablissementId = Guid.NewGuid();

        var type = new TypeDocument("Certificat de scolarité précédente", obligatoire: false, systeme: false, etablissementId: etablissementId);

        Assert.False(type.Systeme);
        Assert.Equal(etablissementId, type.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        Assert.Throws<DomainException>(() => new TypeDocument("", true, true, null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeDocument("Test", true, true, Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_non_systeme_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeDocument("Test", true, false, null));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_100_caracteres()
    {
        var nom = new string('a', 100);
        var type = new TypeDocument(nom, true, true, null);
        Assert.Equal(nom, type.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_101_caracteres()
    {
        var nom = new string('a', 101);
        Assert.Throws<DomainException>(() => new TypeDocument(nom, true, true, null));
    }
}

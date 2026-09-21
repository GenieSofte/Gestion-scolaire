using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class DocumentGenereTests
{
    [Fact]
    public void Constructeur_cree_un_document_genere_valide()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var generePar = Guid.NewGuid();

        var document = new DocumentGenere(etablissementId, eleveId, "certificat_scolarite", generePar);

        Assert.NotEqual(Guid.Empty, document.Id);
        Assert.Equal(etablissementId, document.EtablissementId);
        Assert.Equal(eleveId, document.EleveId);
        Assert.Equal("certificat_scolarite", document.TypeDocument);
        Assert.Null(document.CheminFichier);
        Assert.Equal(generePar, document.GenerePar);
        Assert.NotEqual(default, document.GenereLe);
        Assert.Equal(document.DateCreation, document.GenereLe);
    }

    [Fact]
    public void Constructeur_accepte_un_generePar_nul()
    {
        var document = new DocumentGenere(Guid.NewGuid(), Guid.NewGuid(), "attestation_reussite");

        Assert.Null(document.GenerePar);
    }

    [Fact]
    public void Constructeur_refuse_un_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new DocumentGenere(Guid.NewGuid(), Guid.Empty, "certificat_scolarite"));
    }

    [Fact]
    public void Constructeur_refuse_un_type_document_vide()
    {
        Assert.Throws<DomainException>(() => new DocumentGenere(Guid.NewGuid(), Guid.NewGuid(), ""));
    }

    [Fact]
    public void Constructeur_refuse_un_type_document_null()
    {
        Assert.Throws<DomainException>(() => new DocumentGenere(Guid.NewGuid(), Guid.NewGuid(), null!));
    }

    [Fact]
    public void Constructeur_refuse_un_type_document_de_plus_de_100_caracteres()
    {
        var typeDocumentTrop_Long = new string('a', 101);
        Assert.Throws<DomainException>(() => new DocumentGenere(Guid.NewGuid(), Guid.NewGuid(), typeDocumentTrop_Long));
    }

    [Fact]
    public void Constructeur_accepte_un_type_document_de_exactement_100_caracteres()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var typeDocumentExact_100 = new string('a', 100);

        var document = new DocumentGenere(etablissementId, eleveId, typeDocumentExact_100);

        Assert.Equal(typeDocumentExact_100, document.TypeDocument);
    }
}

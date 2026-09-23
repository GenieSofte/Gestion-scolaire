using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class DocumentEleveTests
{
    [Fact]
    public void Constructeur_cree_un_document_avec_les_valeurs_fournies()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var typeDocumentId = Guid.NewGuid();

        var document = new DocumentEleve(etablissementId, eleveId, typeDocumentId, fourni: true, cheminFichier: "/documents/acte-naissance.pdf");

        Assert.Equal(etablissementId, document.EtablissementId);
        Assert.Equal(eleveId, document.EleveId);
        Assert.Equal(typeDocumentId, document.TypeDocumentId);
        Assert.True(document.Fourni);
        Assert.Equal("/documents/acte-naissance.pdf", document.CheminFichier);
    }

    [Fact]
    public void Constructeur_accepte_fourni_vrai_sans_chemin_fichier()
    {
        var document = new DocumentEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), fourni: true);

        Assert.True(document.Fourni);
        Assert.Null(document.CheminFichier);
    }

    [Fact]
    public void Constructeur_refuse_un_eleveId_vide()
    {
        Assert.Throws<DomainException>(() => new DocumentEleve(Guid.NewGuid(), Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_typeDocumentId_vide()
    {
        Assert.Throws<DomainException>(() => new DocumentEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void Constructeur_accepte_un_chemin_fichier_de_exactement_500_caracteres()
    {
        var chemin = new string('a', 500);
        var document = new DocumentEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), cheminFichier: chemin);
        Assert.Equal(chemin, document.CheminFichier);
    }

    [Fact]
    public void Constructeur_refuse_un_chemin_fichier_de_501_caracteres()
    {
        var chemin = new string('a', 501);
        Assert.Throws<DomainException>(() => new DocumentEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), cheminFichier: chemin));
    }
}

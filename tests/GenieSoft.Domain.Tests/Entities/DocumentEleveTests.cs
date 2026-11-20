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

    [Fact]
    public void Marquer_fourni_puis_retirer_garde_qui_et_quand_puis_les_efface()
    {
        var document = new DocumentEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var le = new DateTime(2026, 9, 12, 8, 0, 0, DateTimeKind.Utc);

        document.MarquerFourni(le, "  Aïcha Moussa ");
        Assert.True(document.Fourni);
        Assert.Equal(le, document.DateFourniture);
        Assert.Equal("Aïcha Moussa", document.FourniPar);

        document.RetirerFourniture(le.AddHours(1));
        Assert.False(document.Fourni);
        Assert.Null(document.DateFourniture);
        Assert.Null(document.FourniPar);
    }

    [Fact]
    public void Une_piece_systeme_ne_se_modifie_pas()
    {
        var systeme = new TypeDocument(TypeDocument.NomCertificatNationalite, true, true, null);
        Assert.Throws<DomainException>(() => systeme.Modifier("Autre", false, DateTime.UtcNow));

        var propre = new TypeDocument("Acte", true, false, Guid.NewGuid());
        propre.Modifier("  Acte de naissance ", false, DateTime.UtcNow);
        Assert.Equal("Acte de naissance", propre.Nom);
        Assert.False(propre.Obligatoire);
    }
}

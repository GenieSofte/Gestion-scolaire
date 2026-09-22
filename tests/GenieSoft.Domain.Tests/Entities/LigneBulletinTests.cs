using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class LigneBulletinTests
{
    [Fact]
    public void Constructeur_cree_une_ligne_valide()
    {
        var etablissementId = Guid.NewGuid();
        var bulletinId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();

        var ligne = new LigneBulletin(etablissementId, bulletinId, matiereId, "Mathématiques", 2m, "Amadou Ibrahim", 15.50m, 12.75m, 1);

        Assert.NotEqual(Guid.Empty, ligne.Id);
        Assert.Equal("Mathématiques", ligne.NomMatiere);
        Assert.Equal(2m, ligne.Coefficient);
        Assert.Equal("Amadou Ibrahim", ligne.NomEnseignant);
        Assert.Equal(15.50m, ligne.MoyenneEleve);
        Assert.Equal(12.75m, ligne.MoyenneClasse);
        Assert.Equal(1, ligne.RangMatiere);
        Assert.Null(ligne.Appreciation);
    }

    [Fact]
    public void Constructeur_accepte_une_appreciation()
    {
        var ligne = new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Mathématiques", 2m, "Amadou Ibrahim", 15.50m, 12.75m, 1, "Encouragements");

        Assert.Equal("Encouragements", ligne.Appreciation);
    }

    [Fact]
    public void Constructeur_accepte_matiere_id_et_enseignant_nuls()
    {
        var ligne = new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Matière archivée", null, null, null, null, null);

        Assert.Null(ligne.MatiereId);
        Assert.Null(ligne.NomEnseignant);
        Assert.Null(ligne.Coefficient);
    }

    [Fact]
    public void Constructeur_refuse_bulletin_vide()
    {
        Assert.Throws<DomainException>(() => new LigneBulletin(Guid.NewGuid(), Guid.Empty, null, "Test", null, null, null, null, null));
    }

    [Fact]
    public void Constructeur_refuse_nom_matiere_vide()
    {
        Assert.Throws<DomainException>(() => new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "", null, null, null, null, null));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_matiere_de_exactement_150_caracteres()
    {
        var nom = new string('a', 150);
        var ligne = new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, nom, null, null, null, null, null);
        Assert.Equal(nom, ligne.NomMatiere);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_matiere_de_151_caracteres()
    {
        var nom = new string('a', 151);
        Assert.Throws<DomainException>(() => new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, nom, null, null, null, null, null));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_enseignant_de_exactement_200_caracteres()
    {
        var nom = new string('a', 200);
        var ligne = new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Test", null, nom, null, null, null);
        Assert.Equal(nom, ligne.NomEnseignant);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_enseignant_de_201_caracteres()
    {
        var nom = new string('a', 201);
        Assert.Throws<DomainException>(() => new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Test", null, nom, null, null, null));
    }

    [Fact]
    public void Constructeur_accepte_un_coefficient_de_exactement_999_99()
    {
        var ligne = new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Test", 999.99m, null, null, null, null);
        Assert.Equal(999.99m, ligne.Coefficient);
    }

    [Fact]
    public void Constructeur_refuse_un_coefficient_de_1000()
    {
        Assert.Throws<DomainException>(() => new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Test", 1000m, null, null, null, null));
    }

    [Fact]
    public void Constructeur_accepte_une_moyenne_eleve_de_exactement_999_99()
    {
        var ligne = new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Test", null, null, 999.99m, null, null);
        Assert.Equal(999.99m, ligne.MoyenneEleve);
    }

    [Fact]
    public void Constructeur_refuse_une_moyenne_eleve_de_1000()
    {
        Assert.Throws<DomainException>(() => new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Test", null, null, 1000m, null, null));
    }

    [Fact]
    public void Constructeur_accepte_une_moyenne_classe_de_exactement_999_99()
    {
        var ligne = new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Test", null, null, null, 999.99m, null);
        Assert.Equal(999.99m, ligne.MoyenneClasse);
    }

    [Fact]
    public void Constructeur_refuse_une_moyenne_classe_de_1000()
    {
        Assert.Throws<DomainException>(() => new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), null, "Test", null, null, null, 1000m, null));
    }
}

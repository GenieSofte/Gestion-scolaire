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
}

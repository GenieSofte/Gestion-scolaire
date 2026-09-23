using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class SyntheseBulletinTests
{
    [Fact]
    public void Constructeur_cree_une_synthese_valide()
    {
        var bulletinId = Guid.NewGuid();
        var synthese = new SyntheseBulletin(Guid.NewGuid(), bulletinId, 14.25m, 11.80m, 2, 25);

        Assert.NotEqual(Guid.Empty, synthese.Id);
        Assert.Equal(bulletinId, synthese.BulletinId);
        Assert.Equal(14.25m, synthese.MoyenneGenerale);
        Assert.Equal(11.80m, synthese.MoyenneClasse);
        Assert.Equal(2, synthese.Rang);
        Assert.Equal(25, synthese.EffectifClasse);
        Assert.Null(synthese.CommentaireDirection);
        Assert.Null(synthese.Decision);
    }

    [Fact]
    public void Constructeur_refuse_bulletin_vide()
    {
        Assert.Throws<DomainException>(() => new SyntheseBulletin(Guid.NewGuid(), Guid.Empty, null, null, null, null));
    }

    [Fact]
    public void RenseignerDecision_met_a_jour_commentaire_et_decision()
    {
        var synthese = new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), 12m, 10m, 5, 30);

        synthese.RenseignerDecision("Bon trimestre.", "Admis en classe supérieure", DateTime.UtcNow);

        Assert.Equal("Bon trimestre.", synthese.CommentaireDirection);
        Assert.Equal("Admis en classe supérieure", synthese.Decision);
        Assert.NotNull(synthese.DateModification);
    }

    [Fact]
    public void Constructeur_accepte_une_moyenne_generale_de_exactement_999_99()
    {
        var synthese = new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), 999.99m, null, null, null);
        Assert.Equal(999.99m, synthese.MoyenneGenerale);
    }

    [Fact]
    public void Constructeur_refuse_une_moyenne_generale_de_1000()
    {
        Assert.Throws<DomainException>(() => new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), 1000m, null, null, null));
    }

    [Fact]
    public void Constructeur_accepte_une_moyenne_classe_de_exactement_999_99()
    {
        var synthese = new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), null, 999.99m, null, null);
        Assert.Equal(999.99m, synthese.MoyenneClasse);
    }

    [Fact]
    public void Constructeur_refuse_une_moyenne_classe_de_1000()
    {
        Assert.Throws<DomainException>(() => new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), null, 1000m, null, null));
    }

    [Fact]
    public void RenseignerDecision_accepte_un_commentaire_direction_de_exactement_1000_caracteres()
    {
        var synthese = new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), null, null, null, null);
        var commentaire = new string('a', 1000);

        synthese.RenseignerDecision(commentaire, null, DateTime.UtcNow);

        Assert.Equal(commentaire, synthese.CommentaireDirection);
    }

    [Fact]
    public void RenseignerDecision_refuse_un_commentaire_direction_de_1001_caracteres()
    {
        var synthese = new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), null, null, null, null);
        var commentaire = new string('a', 1001);

        Assert.Throws<DomainException>(() => synthese.RenseignerDecision(commentaire, null, DateTime.UtcNow));
    }

    [Fact]
    public void RenseignerDecision_accepte_une_decision_de_exactement_500_caracteres()
    {
        var synthese = new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), null, null, null, null);
        var decision = new string('a', 500);

        synthese.RenseignerDecision(null, decision, DateTime.UtcNow);

        Assert.Equal(decision, synthese.Decision);
    }

    [Fact]
    public void RenseignerDecision_refuse_une_decision_de_501_caracteres()
    {
        var synthese = new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), null, null, null, null);
        var decision = new string('a', 501);

        Assert.Throws<DomainException>(() => synthese.RenseignerDecision(null, decision, DateTime.UtcNow));
    }
}

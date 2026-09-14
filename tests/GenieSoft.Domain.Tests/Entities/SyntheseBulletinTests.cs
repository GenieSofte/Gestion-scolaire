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
}

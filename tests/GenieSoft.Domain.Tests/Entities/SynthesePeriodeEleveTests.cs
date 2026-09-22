using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class SynthesePeriodeEleveTests
{
    [Fact]
    public void Constructeur_cree_une_synthese_valide_avec_donnees_completes()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var periodeId = Guid.NewGuid();
        var classeId = Guid.NewGuid();

        var synthese = new SynthesePeriodeEleve(etablissementId, eleveId, periodeId, classeId,
            "{\"matiere-1\":14.5}", 14.5m, 3, 28);

        Assert.NotEqual(Guid.Empty, synthese.Id);
        Assert.Equal(eleveId, synthese.EleveId);
        Assert.Equal(periodeId, synthese.PeriodeId);
        Assert.Equal(classeId, synthese.ClasseId);
        Assert.Equal("{\"matiere-1\":14.5}", synthese.MoyennesMatieres);
        Assert.Equal(14.5m, synthese.MoyenneGenerale);
        Assert.Equal(3, synthese.Rang);
        Assert.Equal(28, synthese.EffectifClasse);
        Assert.False(synthese.Validee);
    }

    [Fact]
    public void Constructeur_accepte_moyenne_et_rang_nuls_pour_eleve_sans_note()
    {
        var synthese = new SynthesePeriodeEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "{}", null, null, 28);

        Assert.Null(synthese.MoyenneGenerale);
        Assert.Null(synthese.Rang);
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() =>
            new SynthesePeriodeEleve(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), "{}", null, null, null));
    }

    [Fact]
    public void Constructeur_refuse_periode_vide()
    {
        Assert.Throws<DomainException>(() =>
            new SynthesePeriodeEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), "{}", null, null, null));
    }

    [Fact]
    public void Constructeur_refuse_classe_vide()
    {
        Assert.Throws<DomainException>(() =>
            new SynthesePeriodeEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, "{}", null, null, null));
    }

    [Fact]
    public void Constructeur_accepte_une_moyenne_generale_de_exactement_999_99()
    {
        var synthese = new SynthesePeriodeEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "{}", 999.99m, null, null);
        Assert.Equal(999.99m, synthese.MoyenneGenerale);
    }

    [Fact]
    public void Constructeur_refuse_une_moyenne_generale_de_1000()
    {
        Assert.Throws<DomainException>(() =>
            new SynthesePeriodeEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "{}", 1000m, null, null));
    }
}

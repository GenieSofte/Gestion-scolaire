using GenieSoft.Application.Classes.Commands.ModifierClasse;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Classes;

/// <summary>La classe est dans le cycle de son niveau : on ne l'en sort pas, mais une ancienne classe mal rangée reste modifiable
/// et se corrige en choisissant le cycle de son niveau.</summary>
public class ModifierClasseHandlerTests
{
    private readonly Guid _etab = Guid.NewGuid();
    private readonly NiveauClasse _troisieme;

    public ModifierClasseHandlerTests() => _troisieme = new NiveauClasse(_etab, "3e", Cycle.College);

    private ModifierClasseHandler Handler(Classe classe, params Classe[] autres)
    {
        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(classe.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(classe);
        classes.Setup(r => r.ObtenirToutesAsync(_etab, It.IsAny<CancellationToken>())).ReturnsAsync([classe, .. autres]);
        var niveaux = new Mock<INiveauClasseRepository>();
        niveaux.Setup(r => r.ObtenirParIdAsync(_troisieme.Id, _etab, It.IsAny<CancellationToken>())).ReturnsAsync(_troisieme);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        return new ModifierClasseHandler(classes.Object, niveaux.Object, horloge.Object, new Mock<IUnitOfWork>().Object);
    }

    [Fact]
    public async Task Une_classe_ne_passe_pas_dans_un_autre_cycle_que_son_niveau()
    {
        var classe = new Classe(_etab, "3e A", _troisieme.Id, Guid.NewGuid(), Cycle.College, TypeEnseignement.General);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() =>
            Handler(classe).Handle(new ModifierClasseCommand(_etab, classe.Id, "3e A", Cycle.Primaire, 40, null), CancellationToken.None));

        Assert.Contains("Le niveau « 3e » appartient au cycle Collège", Assert.Single(ex.Erreurs));
        Assert.Equal(Cycle.College, classe.Cycle);
    }

    [Fact]
    public async Task Une_ancienne_classe_mal_rangee_reste_modifiable_et_se_corrige()
    {
        var classe = new Classe(_etab, "3e B", _troisieme.Id, Guid.NewGuid(), Cycle.Primaire, TypeEnseignement.General);
        var handler = Handler(classe);

        await handler.Handle(new ModifierClasseCommand(_etab, classe.Id, "3e B bis", Cycle.Primaire, 40, null), CancellationToken.None);
        await handler.Handle(new ModifierClasseCommand(_etab, classe.Id, "3e B", Cycle.College, 40, null), CancellationToken.None);

        Assert.Equal(Cycle.College, classe.Cycle);
    }

    [Fact]
    public async Task Un_renommage_vers_un_nom_deja_pris_dans_l_annee_est_refuse()
    {
        var annee = Guid.NewGuid();
        var existante = new Classe(_etab, "3ème A", _troisieme.Id, annee, Cycle.College, TypeEnseignement.General);
        var classe = new Classe(_etab, "3ème C", _troisieme.Id, annee, Cycle.College, TypeEnseignement.General);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() =>
            Handler(classe, existante).Handle(new ModifierClasseCommand(_etab, classe.Id, "3 ème A", Cycle.College, 40, null), CancellationToken.None));

        // Seul l'espace diffère : même écriture, d'où le message simple (« écrit autrement » est réservé à 3e/3ème/Troisième…).
        Assert.Equal("Une classe « 3ème A » existe déjà dans cette année scolaire : deux classes ne peuvent pas porter le même nom.", Assert.Single(ex.Erreurs));
        Assert.Equal("3ème C", classe.Nom);
    }

    [Fact]
    public async Task Deux_anciennes_classes_en_double_restent_modifiables_et_l_une_se_renomme()
    {
        var annee = Guid.NewGuid();
        var premiere = new Classe(_etab, "3ème A", _troisieme.Id, annee, Cycle.College, TypeEnseignement.General);
        var seconde = new Classe(_etab, "3ème A", _troisieme.Id, annee, Cycle.College, TypeEnseignement.General);
        var handler = Handler(seconde, premiere);

        await handler.Handle(new ModifierClasseCommand(_etab, seconde.Id, "3ème A", Cycle.College, 45, null), CancellationToken.None);
        await handler.Handle(new ModifierClasseCommand(_etab, seconde.Id, "3ème C", Cycle.College, 45, null), CancellationToken.None);

        Assert.Equal("3ème C", seconde.Nom);
        Assert.Equal(45, seconde.Capacite);
    }
}

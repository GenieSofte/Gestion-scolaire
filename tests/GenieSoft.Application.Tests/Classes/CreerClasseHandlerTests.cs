using GenieSoft.Application.Classes.Commands.CreerClasse;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Classes;

public class CreerClasseHandlerTests
{
    private static (CreerClasseHandler handler, Mock<IClasseRepository> classes, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid niveauClasseId, Guid anneeScolaireId, Guid? filiereId,
        bool niveauClasseTrouve = true, bool anneeScolaireTrouvee = true, bool filiereTrouvee = true, Classe[]? existantes = null)
    {
        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(existantes ?? []);

        var niveauxClasses = new Mock<INiveauClasseRepository>();
        niveauxClasses.Setup(r => r.ObtenirParIdAsync(niveauClasseId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(niveauClasseTrouve ? new NiveauClasse(etablissementId, "6ème", Cycle.College) : null);

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee
                ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9))
                : null);

        var filieres = new Mock<IFiliereRepository>();
        if (filiereId.HasValue)
        {
            filieres.Setup(r => r.ObtenirParIdAsync(filiereId.Value, etablissementId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(filiereTrouvee ? new Filiere(etablissementId, "Série C", Guid.NewGuid()) : null);
        }

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerClasseHandler(classes.Object, niveauxClasses.Object, anneesScolaires.Object, filieres.Object, uow.Object);

        return (handler, classes, uow);
    }

    [Fact]
    public async Task Handle_cree_une_classe_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, classes, uow) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null);

        var id = await handler.Handle(
            new CreerClasseCommand(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_niveau_de_classe_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, classes, _) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null, niveauClasseTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerClasseCommand(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null),
            CancellationToken.None));

        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, classes, _) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null, anneeScolaireTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerClasseCommand(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null),
            CancellationToken.None));

        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_filiere_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var filiereId = Guid.NewGuid();
        var (handler, classes, _) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId, filiereTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerClasseCommand(etablissementId, "Terminale C", niveauClasseId, anneeScolaireId, Cycle.Lycee, TypeEnseignement.General, filiereId, null, null),
            CancellationToken.None));

        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_une_classe_dans_un_autre_cycle_que_son_niveau()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, classes, _) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(
            new CreerClasseCommand(etablissementId, "6ème B", niveauClasseId, anneeScolaireId, Cycle.Primaire, TypeEnseignement.General, null, null, null),
            CancellationToken.None));

        Assert.Equal("Le niveau « 6ème » appartient au cycle Collège : la classe doit être dans ce cycle, pas dans le cycle Primaire.", Assert.Single(ex.Erreurs));
        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_une_classe_dont_le_nom_existe_deja_dans_l_annee_meme_ecrit_autrement()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var existante = new Classe(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General);
        var (handler, classes, uow) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null, existantes: [existante]);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(
            new CreerClasseCommand(etablissementId, "6e A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null),
            CancellationToken.None));

        Assert.Equal("Une classe « 6ème A » existe déjà dans cette année scolaire : « 6e A » est le même nom écrit autrement, et deux classes ne peuvent pas porter le même nom.", Assert.Single(ex.Erreurs));
        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_accepte_un_nom_pris_dans_une_autre_annee_ou_par_une_classe_archivee()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var autreAnnee = new Classe(etablissementId, "6ème A", niveauClasseId, Guid.NewGuid(), Cycle.College, TypeEnseignement.General);
        var archivee = new Classe(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General);
        archivee.MarquerSupprime(null, DateTime.UtcNow);
        var (handler, classes, _) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null, existantes: [autreAnnee, archivee]);

        await handler.Handle(
            new CreerClasseCommand(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null),
            CancellationToken.None);

        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Once);
    }
}

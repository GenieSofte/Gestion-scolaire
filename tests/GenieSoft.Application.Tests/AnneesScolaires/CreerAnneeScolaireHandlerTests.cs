using GenieSoft.Application.AnneesScolaires.Commands.CreerAnneeScolaire;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.AnneesScolaires;

public class CreerAnneeScolaireHandlerTests
{
    [Fact]
    public async Task Handle_cree_lannee_scolaire_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IAnneeScolaireRepository>();
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerAnneeScolaireHandler(repo.Object, uow.Object);

        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        var id = await handler.Handle(
            new CreerAnneeScolaireCommand(etablissementId, "2026-2027", debut, fin),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.AnneeScolaire>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_une_annee_qui_existe_deja_et_n_enregistre_rien()
    {
        var etablissementId = Guid.NewGuid();
        var existante = new AnneeScolaire(etablissementId, "2026-2027",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc));
        var repo = new Mock<IAnneeScolaireRepository>();
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([existante]);
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerAnneeScolaireHandler(repo.Object, uow.Object);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new CreerAnneeScolaireCommand(etablissementId, " 2026-2027 ",
            new DateTime(2026, 9, 2, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 7, 1, 0, 0, 0, DateTimeKind.Utc)), CancellationToken.None));

        Assert.Equal("Une année nommée 2026-2027 existe déjà.", erreur.Message);
        repo.Verify(r => r.Ajouter(It.IsAny<AnneeScolaire>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_donne_a_la_meme_annee_le_meme_identifiant_sauf_s_il_est_deja_pris()
    {
        var etablissementId = Guid.NewGuid();
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);
        var repo = new Mock<IAnneeScolaireRepository>();
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var handler = new CreerAnneeScolaireHandler(repo.Object, new Mock<IUnitOfWork>().Object, registre.Object);
        var commande = new CreerAnneeScolaireCommand(etablissementId, "2026-2027", debut, fin);

        Assert.Equal(AnneeScolaire.IdentifiantPour(etablissementId, debut, fin), await handler.Handle(commande, CancellationToken.None));

        // Une année archivée porte déjà cet identifiant : la nouvelle en reçoit un neuf au lieu d'échouer à l'enregistrement.
        registre.Setup(r => r.ObtenirParIdAsync("anneescolaire", AnneeScolaire.IdentifiantPour(etablissementId, debut, fin), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AnneeScolaire(etablissementId, "2026-2027", debut, fin));
        Assert.NotEqual(AnneeScolaire.IdentifiantPour(etablissementId, debut, fin), await handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public void IdentifiantPour_ne_depend_que_de_l_ecole_et_des_deux_annees_civiles()
    {
        var ecole = Guid.NewGuid();
        var id = AnneeScolaire.IdentifiantPour(ecole, new DateTime(2026, 9, 1), new DateTime(2027, 6, 30));

        Assert.Equal(id, AnneeScolaire.IdentifiantPour(ecole, new DateTime(2026, 10, 5), new DateTime(2027, 7, 14)));
        Assert.NotEqual(id, AnneeScolaire.IdentifiantPour(Guid.NewGuid(), new DateTime(2026, 9, 1), new DateTime(2027, 6, 30)));
        Assert.NotEqual(id, AnneeScolaire.IdentifiantPour(ecole, new DateTime(2027, 9, 1), new DateTime(2028, 6, 30)));
    }
}

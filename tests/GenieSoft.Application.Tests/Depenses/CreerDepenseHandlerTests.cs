using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Depenses.Commands.CreerDepense;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Depenses;

public class CreerDepenseHandlerTests
{
    private static (Mock<IDepenseRepository> depenses, Mock<ICategorieDepenseRepository> categories, Mock<IModePaiementRepository> modes,
        Mock<IJournalAuditRepository> journal, Mock<IUnitOfWork> uow, CreerDepenseHandler handler) CreerHandler(Mock<IEnseignantRepository>? enseignants = null)
    {
        var depenses = new Mock<IDepenseRepository>();
        var categories = new Mock<ICategorieDepenseRepository>();
        var modes = new Mock<IModePaiementRepository>();
        var journal = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerDepenseHandler(depenses.Object, categories.Object, modes.Object, journal.Object, uow.Object,
            (enseignants ?? new Mock<IEnseignantRepository>()).Object);
        return (depenses, categories, modes, journal, uow, handler);
    }

    [Fact]
    public async Task Handle_cree_et_persiste_une_depense()
    {
        var (depensesMock, categories, modes, _, uowMock, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var categorie = new CategorieDepense("Eau", false, etablissementId);
        var mode = new ModePaiement("ESPECES", "Espèces", true, null);
        categories.Setup(c => c.ObtenirParIdAsync(categorie.Id, It.IsAny<CancellationToken>())).ReturnsAsync(categorie);
        modes.Setup(m => m.ObtenirParIdAsync(mode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(mode);

        var commande = new CreerDepenseCommand(
            etablissementId, categorie.Id, mode.Id, 15000m, DateTime.UtcNow, "SONABEL", "FAC-001", null, null, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        depensesMock.Verify(r => r.Ajouter(It.Is<Depense>(d => d.Montant == 15000m && d.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static readonly DateTime Novembre = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    private static (CreerDepenseHandler Handler, Mock<IDepenseRepository> Depenses, Guid EtablissementId, Guid ModeId) PreparerSalaire(Enseignant? enseignant)
    {
        var enseignants = new Mock<IEnseignantRepository>();
        var etablissementId = enseignant?.EtablissementId ?? Guid.NewGuid();
        if (enseignant is not null)
            enseignants.Setup(e => e.ObtenirParIdAsync(enseignant.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(enseignant);
        var (depenses, categories, modes, _, _, handler) = CreerHandler(enseignants);
        var mode = new ModePaiement("ESPECES", "Espèces", true, null);
        categories.Setup(c => c.ObtenirParIdAsync(CategorieDepense.IdSalairesEnseignants, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CategorieDepense(CategorieDepense.NomSalairesEnseignants, true, null));
        modes.Setup(m => m.ObtenirParIdAsync(mode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(mode);
        return (handler, depenses, etablissementId, mode.Id);
    }

    [Fact]
    public async Task Handle_enregistre_un_salaire_avec_l_enseignant_le_mois_et_les_heures()
    {
        var enseignant = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid());
        var (handler, depenses, etablissementId, modeId) = PreparerSalaire(enseignant);

        await handler.Handle(new CreerDepenseCommand(etablissementId, CategorieDepense.IdSalairesEnseignants, modeId, 24000m, DateTime.UtcNow,
            "Amadou Ibrahim", null, null, null, Guid.NewGuid(), enseignant.Id, Novembre, 12m), CancellationToken.None);

        depenses.Verify(r => r.Ajouter(It.Is<Depense>(d => d.EnseignantId == enseignant.Id && d.MoisPaye == Novembre && d.NombreHeures == 12m)), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_le_salaire_d_un_enseignant_d_une_autre_ecole()
    {
        var (handler, _, etablissementId, modeId) = PreparerSalaire(enseignant: null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(new CreerDepenseCommand(
            etablissementId, CategorieDepense.IdSalairesEnseignants, modeId, 24000m, DateTime.UtcNow, "Inconnu", null, null, null, null,
            Guid.NewGuid(), Novembre), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_la_categorie_des_salaires_sans_enseignant()
    {
        var (handler, _, etablissementId, modeId) = PreparerSalaire(enseignant: null);

        await Assert.ThrowsAsync<GenieSoft.Domain.Exceptions.DomainException>(() => handler.Handle(new CreerDepenseCommand(
            etablissementId, CategorieDepense.IdSalairesEnseignants, modeId, 24000m, DateTime.UtcNow, "Quelqu'un", null, null, null, null),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_une_categorie_archivee()
    {
        var (_, categories, modes, _, _, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var categorie = new CategorieDepense("Eau", false, etablissementId);
        categorie.MarquerSupprime(null, DateTime.UtcNow);
        var mode = new ModePaiement("ESPECES", "Espèces", true, null);
        categories.Setup(c => c.ObtenirParIdAsync(categorie.Id, It.IsAny<CancellationToken>())).ReturnsAsync(categorie);
        modes.Setup(m => m.ObtenirParIdAsync(mode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(mode);

        var commande = new CreerDepenseCommand(etablissementId, categorie.Id, mode.Id, 1000m, DateTime.UtcNow, "SONABEL", null, null, null, null);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_un_mode_de_paiement_archive()
    {
        var (_, categories, modes, _, _, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var categorie = new CategorieDepense("Eau", false, etablissementId);
        var mode = new ModePaiement("ESPECES", "Espèces", true, null);
        mode.MarquerSupprime(null, DateTime.UtcNow);
        categories.Setup(c => c.ObtenirParIdAsync(categorie.Id, It.IsAny<CancellationToken>())).ReturnsAsync(categorie);
        modes.Setup(m => m.ObtenirParIdAsync(mode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(mode);

        var commande = new CreerDepenseCommand(etablissementId, categorie.Id, mode.Id, 1000m, DateTime.UtcNow, "SONABEL", null, null, null, null);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_une_categorie_introuvable()
    {
        var (_, categories, modes, _, _, handler) = CreerHandler();
        categories.Setup(c => c.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((CategorieDepense?)null);

        var commande = new CreerDepenseCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, DateTime.UtcNow, "SONABEL", null, null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}

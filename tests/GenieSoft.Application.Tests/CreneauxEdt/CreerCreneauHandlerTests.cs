using GenieSoft.Application.CreneauxEdt.Commands.CreerCreneau;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CreneauxEdt;

public class CreerCreneauHandlerTests
{
    private static (Guid etablissementId, Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeScolaireId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static (CreerCreneauHandler handler, Mock<ICreneauEdtRepository> creneaux, Mock<IUnitOfWork> uow, Mock<IJournalAuditRepository> journalAudit) CreerHandler(
        Guid etablissementId, Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeScolaireId,
        bool classeTrouvee = true, bool matiereTrouvee = true, bool enseignantTrouve = true, bool anneeScolaireTrouvee = true,
        IReadOnlyList<CreneauEdt>? creneauxExistants = null, bool matiereArchivee = false)
    {
        var creneaux = new Mock<ICreneauEdtRepository>();
        creneaux.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(creneauxExistants ?? Array.Empty<CreneauEdt>());

        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(classeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouvee ? new Classe(etablissementId, "6ème A", Guid.NewGuid(), anneeScolaireId, Cycle.College, TypeEnseignement.General) : null);

        var matieres = new Mock<IMatiereRepository>();
        Matiere? matiere = matiereTrouvee ? new Matiere(etablissementId, "Mathématiques") : null;
        if (matiere is not null && matiereArchivee) matiere.MarquerSupprime(null, DateTime.UtcNow);
        matieres.Setup(r => r.ObtenirParIdAsync(matiereId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiere);

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignantId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enseignantTrouve ? new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid()) : null);

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9)) : null);

        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var handler = new CreerCreneauHandler(creneaux.Object, classes.Object, matieres.Object, enseignants.Object, anneesScolaires.Object, journalAudit.Object, uow.Object);

        return (handler, creneaux, uow, journalAudit);
    }

    [Fact]
    public async Task Handle_cree_un_creneau_et_retourne_son_identifiant()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, uow, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId);

        var id = await handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
                1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 12"),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        creneaux.Verify(r => r.Ajouter(It.Is<CreneauEdt>(c => c.Id == id && c.Salle == "Salle 12")), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Point 8.2 de l'audit : aucun handler de créneau n'écrivait dans IJournalAuditRepository avant ce correctif.</summary>
    [Fact]
    public async Task Handle_persiste_une_entree_de_journal_audit_quand_un_utilisateur_est_fourni()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, _, _, journalAudit) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId);
        var utilisateurId = Guid.NewGuid();

        var id = await handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
                1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 12", utilisateurId),
            CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == utilisateurId
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.EmploiDuTemps
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.Creation
            && a.TypeEntite == nameof(CreneauEdt)
            && a.EntiteId == id)), Times.Once);
    }

    [Fact]
    public async Task Handle_necrit_aucune_entree_de_journal_audit_sans_utilisateur()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, _, _, journalAudit) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId);

        await handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
                1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 12"),
            CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_classe_nappartient_pas_a_letablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, classeTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_matiere_nappartient_pas_a_letablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, matiereTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    /// <summary>Point 10.1 de l'audit (2026-10-19).</summary>
    [Fact]
    public async Task Handle_refuse_une_matiere_archivee()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, matiereArchivee: true);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lenseignant_nappartient_pas_a_letablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, enseignantTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, anneeScolaireTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_DomainException_et_ne_persiste_rien_si_lenseignant_a_deja_un_creneau_chevauchant()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var creneauExistant = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var (handler, creneaux, uow, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            creneauxExistants: new[] { creneauExistant });

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
                1, new TimeSpan(8, 30, 0), new TimeSpan(9, 30, 0), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

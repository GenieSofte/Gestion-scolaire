using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SessionsExamen.Commands.CreerSessionExamen;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SessionsExamen;

public class CreerSessionExamenHandlerTests
{
    private static (CreerSessionExamenHandler Handler, Mock<ISessionExamenRepository> Sessions, Mock<ICandidatExamenRepository> Candidats, Mock<IJournalAuditRepository> JournalAudit)
        CreerHandler(
            Guid etablissementId, Guid classeId, Guid anneeScolaireId,
            bool anneeScolaireTrouvee = true, bool classeTrouvee = true,
            IReadOnlyList<Eleve>? eleves = null, IReadOnlyList<Inscription>? inscriptions = null,
            TypeExamen? typeExamenAssocieNiveau = TypeExamen.Bepc)
    {
        var niveauClasseId = Guid.NewGuid();

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(a => a.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9)) : null);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(classeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouvee ? new Classe(etablissementId, "3ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General) : null);

        var niveauxClasses = new Mock<INiveauClasseRepository>();
        niveauxClasses.Setup(n => n.ObtenirParIdAsync(niveauClasseId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NiveauClasse(etablissementId, "3ème", Cycle.College, typeExamenAssocieNiveau));

        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        inscriptionsRepo.Setup(i => i.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inscriptions ?? []);

        var elevesRepo = new Mock<IEleveRepository>();
        elevesRepo.Setup(e => e.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleves ?? []);

        var sessions = new Mock<ISessionExamenRepository>();
        var candidats = new Mock<ICandidatExamenRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new CreerSessionExamenHandler(
            anneesScolaires.Object, classes.Object, niveauxClasses.Object, inscriptionsRepo.Object, elevesRepo.Object,
            sessions.Object, candidats.Object, journalAudit.Object, uow.Object);

        return (handler, sessions, candidats, journalAudit);
    }

    [Fact]
    public async Task Handle_cree_la_session_et_un_candidat_par_eleve_inscrit_dans_la_classe_choisie()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var autreClasseId = Guid.NewGuid();

        var eleveDeLaClasse = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var eleveAutreClasse = new Eleve(etablissementId, "M003", "Halima", "Garba", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());

        var inscriptions = new List<Inscription>
        {
            new(etablissementId, eleveDeLaClasse.Id, anneeScolaireId, classeId, TypeInscription.Nouvelle),
            new(etablissementId, eleveAutreClasse.Id, anneeScolaireId, autreClasseId, TypeInscription.Nouvelle),
        };

        var (handler, sessions, candidats, _) = CreerHandler(
            etablissementId, classeId, anneeScolaireId,
            eleves: [eleveDeLaClasse, eleveAutreClasse], inscriptions: inscriptions);

        var commande = new CreerSessionExamenCommand(etablissementId, TypeExamen.Bepc, anneeScolaireId, [classeId]);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        sessions.Verify(s => s.Ajouter(It.Is<Domain.Entities.SessionExamen>(x => x.Id == id && x.Type == TypeExamen.Bepc)), Times.Once);
        candidats.Verify(c => c.Ajouter(It.Is<CandidatExamen>(x => x.EleveId == eleveDeLaClasse.Id && x.ClasseId == classeId)), Times.Once);
        // L'élève de l'autre classe (non choisie) n'est jamais candidat : un seul Ajouter au total.
        candidats.Verify(c => c.Ajouter(It.IsAny<CandidatExamen>()), Times.Once);
    }

    /// <summary>Point 12.4 de l'audit : aucun des 4 handlers d'examen n'écrivait dans IJournalAuditRepository avant ce correctif.</summary>
    [Fact]
    public async Task Handle_persiste_une_entree_de_journal_audit_quand_un_utilisateur_est_fourni()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var eleveDeLaClasse = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var inscriptions = new List<Inscription> { new(etablissementId, eleveDeLaClasse.Id, anneeScolaireId, classeId, TypeInscription.Nouvelle) };
        var (handler, _, _, journalAudit) = CreerHandler(etablissementId, classeId, anneeScolaireId, eleves: [eleveDeLaClasse], inscriptions: inscriptions);
        var utilisateurId = Guid.NewGuid();

        var commande = new CreerSessionExamenCommand(etablissementId, TypeExamen.Bepc, anneeScolaireId, [classeId], utilisateurId);
        var id = await handler.Handle(commande, CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == utilisateurId
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.Examen
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.Creation
            && a.TypeEntite == nameof(Domain.Entities.SessionExamen)
            && a.EntiteId == id)), Times.Once);
    }

    [Fact]
    public async Task Handle_necrit_aucune_entree_de_journal_audit_sans_utilisateur()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var eleveDeLaClasse = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var inscriptions = new List<Inscription> { new(etablissementId, eleveDeLaClasse.Id, anneeScolaireId, classeId, TypeInscription.Nouvelle) };
        var (handler, _, _, journalAudit) = CreerHandler(etablissementId, classeId, anneeScolaireId, eleves: [eleveDeLaClasse], inscriptions: inscriptions);

        var commande = new CreerSessionExamenCommand(etablissementId, TypeExamen.Bepc, anneeScolaireId, [classeId]);
        await handler.Handle(commande, CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_annee_scolaire_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, _, _, _) = CreerHandler(etablissementId, classeId, anneeScolaireId, anneeScolaireTrouvee: false);
        var commande = new CreerSessionExamenCommand(etablissementId, TypeExamen.Bepc, anneeScolaireId, [classeId]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_classe_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, _, _, _) = CreerHandler(etablissementId, classeId, anneeScolaireId, classeTrouvee: false);
        var commande = new CreerSessionExamenCommand(etablissementId, TypeExamen.Bepc, anneeScolaireId, [classeId]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_aucun_eleve_actif_dans_les_classes_choisies()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, _, _, _) = CreerHandler(etablissementId, classeId, anneeScolaireId, eleves: [], inscriptions: []);
        var commande = new CreerSessionExamenCommand(etablissementId, TypeExamen.Bepc, anneeScolaireId, [classeId]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    /// <summary>Audit §59 — le lien niveau ↔ examen était jusqu'ici totalement
    /// libre : n'importe quelle classe pouvait être cochée pour n'importe
    /// quel type d'examen. Revérifié ici côté serveur même si le Client ne
    /// propose déjà que les classes éligibles (jamais faire confiance au
    /// client seul pour une règle métier).</summary>
    [Fact]
    public async Task Handle_refuse_si_le_niveau_de_la_classe_nest_pas_associe_a_ce_type_dexamen()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, _, _, _) = CreerHandler(
            etablissementId, classeId, anneeScolaireId, typeExamenAssocieNiveau: TypeExamen.Baccalaureat);
        var commande = new CreerSessionExamenCommand(etablissementId, TypeExamen.Bepc, anneeScolaireId, [classeId]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_le_niveau_de_la_classe_nest_associe_a_aucun_examen()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, _, _, _) = CreerHandler(
            etablissementId, classeId, anneeScolaireId, typeExamenAssocieNiveau: null);
        var commande = new CreerSessionExamenCommand(etablissementId, TypeExamen.Bepc, anneeScolaireId, [classeId]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }
}

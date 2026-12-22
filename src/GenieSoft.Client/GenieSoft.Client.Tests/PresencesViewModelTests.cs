using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Presences;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) : trois
/// défauts corrigés d'un même mouvement — voir le commentaire de tête de
/// PresencesViewModel pour le détail.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class PresencesViewModelTests
{
    private static readonly Guid IdEtablissement = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdEleveDeja = Guid.NewGuid();
    private static readonly Guid IdEleveNouveau = Guid.NewGuid();
    private static readonly Guid IdPresenceExistante = Guid.NewGuid();
    private static readonly Guid IdMotifMaladie = Guid.NewGuid();

    /// <summary><paramref name="autres"/> : des classes d'autres années (Travail 24c).</summary>
    private sealed class FakeClasseRepository(params ClasseApiDto[] autres) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null), .. autres]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([
                new EleveApiDto(IdEleveDeja, "NE-0001", "Aïcha", "Boubacar", Guid.NewGuid(), true),
                new EleveApiDto(IdEleveNouveau, "NE-0002", "Moussa", "Adamou", Guid.NewGuid(), true),
            ]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([
                new InscriptionApiDto(Guid.NewGuid(), IdEleveDeja, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
                new InscriptionApiDto(Guid.NewGuid(), IdEleveNouveau, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            ]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMotifAbsenceRepository : IMotifAbsenceRepository
    {
        public Task<IReadOnlyList<MotifAbsenceApiDto>> ObtenirMotifsAbsenceAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MotifAbsenceApiDto>>([new MotifAbsenceApiDto(IdMotifMaladie, "MALADIE", "Maladie", true, null)]);
    }

    private sealed class FakeCreneauEdtRepository : ICreneauEdtRepository
    {
        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<CreneauEdtApiDto>>([]);
        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierCreneauAsync(Guid id, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverCreneauAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Faux dépôt de présences réellement tenu à jour (pas juste un
    /// journal d'appels) : ObtenirPresencesAsync doit refléter les créations
    /// et modifications déjà envoyées pour que RafraichirLignesRegistre (lu
    /// après EnregistrerAppel) voie les données à jour, comme le ferait une
    /// vraie Api.</summary>
    private sealed class FakePresenceRepository : IPresenceRepository
    {
        public DateTime DateAppel { get; } = DateTime.UtcNow.Date;
        private readonly List<PresenceApiDto> _presences;

        public List<CreerPresenceApiRequest> Creations { get; } = [];
        public List<(Guid Id, ModifierPresenceApiRequest Requete)> Modifications { get; } = [];
        public List<(Guid Id, JustifierPresenceApiRequest Requete)> Justifications { get; } = [];

        public FakePresenceRepository(params PresenceApiDto[] autres)
        {
            _presences = [new PresenceApiDto(IdPresenceExistante, IdEleveDeja, IdClasse, DateAppel, StatutPresenceApi.Present, null, null, null), .. autres];
        }

        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PresenceApiDto>>(_presences.ToList());

        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            var id = Guid.NewGuid();
            _presences.Add(new PresenceApiDto(id, requete.EleveId, requete.ClasseId, requete.Date, requete.Statut, requete.MotifAbsenceId, null, null));
            return Task.FromResult(id);
        }

        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct)
        {
            Modifications.Add((id, requete));
            var index = _presences.FindIndex(p => p.Id == id);
            if (index >= 0) _presences[index] = _presences[index] with { Statut = requete.Statut, MotifAbsenceId = requete.MotifAbsenceId };
            return Task.CompletedTask;
        }

        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct)
        {
            Justifications.Add((id, requete));
            var index = _presences.FindIndex(p => p.Id == id);
            if (index >= 0) _presences[index] = _presences[index] with { JustificationStatut = requete.NouveauStatut };
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<HistoriquePresenceApiDto>>([]);
    }

    private static async Task<(PresencesViewModel Vm, FakePresenceRepository Presences)> CreerViewModelPretAsync()
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
        var presences = new FakePresenceRepository();
        var vm = new PresencesViewModel(
            new FakeClasseRepository(), new FakeEleveRepository(), new FakeInscriptionRepository(), presences,
            new FakeMotifAbsenceRepository(), new FakeCreneauEdtRepository(), new FakeMatiereRepository());

        for (var i = 0; i < 100 && (vm.EstChargementAppel || vm.EstChargementRegistre); i++) await Task.Delay(10);
        vm.DateAppel = presences.DateAppel;
        for (var i = 0; i < 50 && vm.LignesAppel.Count == 0; i++) await Task.Delay(10);

        return (vm, presences);
    }

    /// <summary>Bug du 2026-12-22 (Travail 24c) : après « Préparer 2027-2028 », l'appel proposait deux « 3ème A ». Le registre, lui,
    /// doit toujours nommer la classe d'une absence d'une année passée.</summary>
    [Fact]
    public async Task L_appel_ne_propose_que_les_classes_de_l_annee_affichee_et_le_registre_nomme_toujours_les_anciennes()
    {
        var enCours = new AnneeScolaireApiDto(IdAnnee, "2026-2027", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(7));
        var passee = new AnneeScolaireApiDto(Guid.NewGuid(), "2025-2026", DateTime.Today.AddMonths(-14), DateTime.Today.AddMonths(-5), "Cloturee");
        var preparee = new AnneeScolaireApiDto(Guid.NewGuid(), "2027-2028", DateTime.Today.AddMonths(10), DateTime.Today.AddMonths(19), "EnPreparation");
        var ancienne = new ClasseApiDto(Guid.NewGuid(), "4ème A", Guid.NewGuid(), null, passee.Id, 40, CycleApi.College, TypeEnseignementApi.General, null);
        var copie = new ClasseApiDto(Guid.NewGuid(), "3ème A", Guid.NewGuid(), null, preparee.Id, 40, CycleApi.College, TypeEnseignementApi.General, null);
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            AnneeActive.Definir([enCours, passee, preparee], DateTime.Today);
            var absenceAncienne = new PresenceApiDto(Guid.NewGuid(), IdEleveDeja, ancienne.Id, DateTime.Today.AddMonths(-8), StatutPresenceApi.Absent, null, null, null);
            var vm = new PresencesViewModel(
                new FakeClasseRepository(ancienne, copie), new FakeEleveRepository(), new FakeInscriptionRepository(), new FakePresenceRepository(absenceAncienne),
                new FakeMotifAbsenceRepository(), new FakeCreneauEdtRepository(), new FakeMatiereRepository());
            for (var i = 0; i < 100 && (vm.EstChargementAppel || vm.EstChargementRegistre); i++) await Task.Delay(10);

            Assert.Equal(IdClasse, Assert.Single(vm.ClassesDisponibles).Id);
            Assert.Equal("4ème A", Assert.Single(vm.LignesRegistre).Classe);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task EnregistrerAppel_modifie_une_ligne_deja_enregistree_au_lieu_de_lignorer()
    {
        try
        {
            var (vm, presences) = await CreerViewModelPretAsync();

            var ligneDeja = vm.LignesAppel.Single(l => l.EleveId == IdEleveDeja);
            Assert.True(ligneDeja.ExisteDejaEnBase);
            Assert.Equal(IdPresenceExistante, ligneDeja.PresenceId);

            ligneDeja.Statut = "absent";
            ligneDeja.MotifSelectionne = ligneDeja.MotifsDisponibles.Single(m => m.Id == IdMotifMaladie);

            await vm.EnregistrerAppelCommand.ExecuteAsync(null);

            Assert.Single(presences.Modifications);
            var (id, requete) = presences.Modifications[0];
            Assert.Equal(IdPresenceExistante, id);
            Assert.Equal(StatutPresenceApi.Absent, requete.Statut);
            Assert.Equal(IdMotifMaladie, requete.MotifAbsenceId);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task EnregistrerAppel_cree_une_nouvelle_presence_avec_son_motif_pour_un_eleve_sans_presence_existante()
    {
        try
        {
            var (vm, presences) = await CreerViewModelPretAsync();

            var ligneNouvelle = vm.LignesAppel.Single(l => l.EleveId == IdEleveNouveau);
            Assert.False(ligneNouvelle.ExisteDejaEnBase);

            ligneNouvelle.Statut = "absent";
            ligneNouvelle.MotifSelectionne = ligneNouvelle.MotifsDisponibles.Single(m => m.Id == IdMotifMaladie);

            await vm.EnregistrerAppelCommand.ExecuteAsync(null);

            var creation = Assert.Single(presences.Creations);
            Assert.Equal(IdEleveNouveau, creation.EleveId);
            Assert.Equal(StatutPresenceApi.Absent, creation.Statut);
            Assert.Equal(IdMotifMaladie, creation.MotifAbsenceId);

            // La ligne déjà enregistrée (Aïcha, restée "Présent") est modifiée
            // en plus — "Enregistrer l'appel" commet l'état actuel de tout le
            // registre, pas seulement les lignes qui ont changé.
            Assert.Single(presences.Modifications);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Recherche_filtre_reellement_le_registre_des_absences()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();

            // Fait passer Aïcha Boubacar en "absent" et enregistre, pour peupler le registre.
            var ligne = vm.LignesAppel.Single(l => l.EleveId == IdEleveDeja);
            ligne.Statut = "absent";
            await vm.EnregistrerAppelCommand.ExecuteAsync(null);
            for (var i = 0; i < 50 && vm.LignesRegistre.Count == 0; i++) await Task.Delay(10);

            Assert.NotEmpty(vm.LignesRegistre);

            vm.TermeRecherche = "Boubacar";
            Assert.Single(vm.LignesRegistre);

            vm.TermeRecherche = "Nom-Qui-Nexiste-Pas";
            Assert.Empty(vm.LignesRegistre);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Point 11.2 de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19) — reproduit
    /// exactement le bug signalé : avant ce correctif, MarquerJustifiee ne mutait que la
    /// propriété en mémoire de la ligne sans jamais rappeler AppliquerFiltreRegistre, donc
    /// une ligne juste justifiée restait affichée dans le registre filtré sur
    /// "Justification : En attente" — donnant l'impression trompeuse que la justification
    /// n'avait pas été enregistrée, alors que la base était correcte.</summary>
    [Fact]
    public async Task MarquerJustifiee_retire_la_ligne_du_filtre_En_attente_apres_succes()
    {
        try
        {
            var (vm, presences) = await CreerViewModelPretAsync();

            var ligne = vm.LignesAppel.Single(l => l.EleveId == IdEleveDeja);
            ligne.Statut = "absent";
            await vm.EnregistrerAppelCommand.ExecuteAsync(null);
            for (var i = 0; i < 50 && vm.LignesRegistre.Count == 0; i++) await Task.Delay(10);

            vm.FiltreJustificationVisible = true;
            Assert.Single(vm.LignesRegistre);
            var ligneAJustifier = vm.LignesRegistre[0];
            Assert.True(ligneAJustifier.EstEnAttente);

            await vm.MarquerJustifieeCommand.ExecuteAsync(ligneAJustifier);

            Assert.Single(presences.Justifications);
            Assert.Empty(vm.LignesRegistre);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Le registre montre par défaut toutes les absences (justification « Tous ») avec un compteur libellé.</summary>
    [Fact]
    public async Task Registre_par_defaut_montre_toutes_les_absences_avec_compteur_libelle()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();

            Assert.Equal(0, vm.IndexFiltreJustification);
            var ligne = vm.LignesAppel.Single(l => l.EleveId == IdEleveDeja);
            ligne.Statut = "absent";
            await vm.EnregistrerAppelCommand.ExecuteAsync(null);
            for (var i = 0; i < 50 && vm.LignesRegistre.Count == 0; i++) await Task.Delay(10);

            Assert.Single(vm.LignesRegistre);
            Assert.Equal("1 absence", vm.CompteurRegistre);
            vm.NombreLignesRegistre = 90;
            Assert.Equal("90 absences", vm.CompteurRegistre);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Même correctif que ci-dessus, pour la variante "barre de sélection groupée"
    /// (MarquerSelectionJustifiees) — une seule requête par ligne sélectionnée, mais un seul
    /// rechargement après la boucle.</summary>
    [Fact]
    public async Task MarquerSelectionJustifiees_retire_les_lignes_du_filtre_En_attente_apres_succes()
    {
        try
        {
            var (vm, presences) = await CreerViewModelPretAsync();

            var ligne = vm.LignesAppel.Single(l => l.EleveId == IdEleveDeja);
            ligne.Statut = "absent";
            await vm.EnregistrerAppelCommand.ExecuteAsync(null);
            for (var i = 0; i < 50 && vm.LignesRegistre.Count == 0; i++) await Task.Delay(10);

            vm.FiltreJustificationVisible = true;
            var ligneAJustifier = vm.LignesRegistre[0];
            ligneAJustifier.EstSelectionne = true;

            await vm.MarquerSelectionJustifieesCommand.ExecuteAsync(null);

            Assert.Single(presences.Justifications);
            Assert.Empty(vm.LignesRegistre);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void VoirFicheEleve_positionne_le_contexte_et_demande_la_navigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            var vm = new PresencesViewModel(
                new FakeClasseRepository(), new FakeEleveRepository(), new FakeInscriptionRepository(), new FakePresenceRepository(),
                new FakeMotifAbsenceRepository(), new FakeCreneauEdtRepository(), new FakeMatiereRepository());
            var eleve = new EleveApiDto(IdEleveDeja, "NE-0001", "Aïcha", "Boubacar", Guid.NewGuid(), true);
            var ligne = new AbsenceLigne(
                IdPresenceExistante, eleve, "Aïcha Boubacar", "AB", "NE-0001", IdClasse, "3ème A",
                DateTime.Today, "20 sept. 2026", StatutPresenceApi.Absent, StatutJustificationApi.EnAttente, null);

            string? cleDemandee = null;
            vm.NavigationDemandee += (_, cle) => cleDemandee = cle;

            vm.VoirFicheEleveCommand.Execute(ligne);

            Assert.Equal("eleves-fiche", cleDemandee);
            Assert.NotNull(ContexteFicheEleve.Prochain);
            Assert.Equal(IdEleveDeja, ContexteFicheEleve.Prochain!.Id);
            ContexteFicheEleve.Prochain = null;
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void AbsenceLigne_passe_en_delai_depasse_apres_le_seuil_meme_si_jamais_justifiee_en_base()
    {
        var eleve = new EleveApiDto(IdEleveDeja, "NE-0001", "Aïcha", "Boubacar", Guid.NewGuid(), true);

        // Avant la correction du 2026-09-20, StatutJustificationApi.NonJustifiee
        // n'était JAMAIS positionné par aucun code réel : ce test prouve que
        // l'état "Délai dépassé" est maintenant atteignable depuis une vraie
        // donnée serveur (EnAttente + date ancienne), sans dépendre de cette
        // valeur d'enum inatteignable.
        var ligneRecente = new AbsenceLigne(
            Guid.NewGuid(), eleve, "Aïcha Boubacar", "AB", "NE-0001", IdClasse, "3ème A",
            DateTime.Today.AddDays(-1), "hier", StatutPresenceApi.Absent, StatutJustificationApi.EnAttente, null);
        Assert.True(ligneRecente.EstEnAttente);
        Assert.False(ligneRecente.EstDelaiDepasse);

        var ligneAncienne = new AbsenceLigne(
            Guid.NewGuid(), eleve, "Aïcha Boubacar", "AB", "NE-0001", IdClasse, "3ème A",
            DateTime.Today.AddDays(-(AbsenceLigne.DelaiJoursJustification + 1)), "il y a longtemps",
            StatutPresenceApi.Absent, StatutJustificationApi.EnAttente, null);
        Assert.False(ligneAncienne.EstEnAttente);
        Assert.True(ligneAncienne.EstDelaiDepasse);
        Assert.Equal("Non justifiée", ligneAncienne.JustificationLibelle);
    }

    [Fact]
    public void L_appel_ne_s_enregistre_qu_avec_presence_creer()
    {
        PresencesViewModel Creer() => new(
            new FakeClasseRepository(), new FakeEleveRepository(), new FakeInscriptionRepository(), new FakePresenceRepository(),
            new FakeMotifAbsenceRepository(), new FakeCreneauEdtRepository(), new FakeMatiereRepository());
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            Assert.False(Creer().PeutFaireAppel);

            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.PresenceCreer]);
            Assert.True(Creer().PeutFaireAppel);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}

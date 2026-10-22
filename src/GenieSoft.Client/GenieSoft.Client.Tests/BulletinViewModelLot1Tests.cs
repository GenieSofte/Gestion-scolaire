using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Domain.Bulletins;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Lot 1 du RAPPORT.md §114 sur l'écran Bulletin : retour vers l'écran d'origine (E15), élève précédent / suivant
/// (E16), « ex aequo » et « 1re » (E5), panne de lecture affichée au lieu d'une feuille vide (E18), « Publier »
/// réservé à qui en a le droit (E14).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class BulletinViewModelLot1Tests
{
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdPeriode = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdMaths = Guid.NewGuid();

    private sealed record Eleve(Guid EleveId, Guid BulletinId, string Prenom, string Nom, string Sexe, decimal Moyenne, int Rang, int RangMaths);

    /// <summary>Trois élèves : Awa et Binta ex aequo (2e), Chaïbou 1er.</summary>
    private static readonly Eleve[] Classe =
    [
        new(Guid.NewGuid(), Guid.NewGuid(), "Awa", "Abdou", "F", 12m, 2, 2),
        new(Guid.NewGuid(), Guid.NewGuid(), "Binta", "Boubacar", "F", 12m, 2, 2),
        new(Guid.NewGuid(), Guid.NewGuid(), "Chaïbou", "Chaibou", "M", 15m, 1, 1),
    ];

    private sealed class FakeBulletins(bool enPanne = false) : IBulletinRepository
    {
        public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct)
        {
            if (enPanne) throw new InvalidOperationException("SQLite Error 11: database disk image is malformed");
            return Task.FromResult<IReadOnlyList<BulletinApiDto>>(Classe
                .Where(e => eleveId is null || e.EleveId == eleveId)
                .Select(e => new BulletinApiDto(e.BulletinId, Guid.NewGuid(), IdPeriode, e.EleveId, IdClasse, 1, StatutBulletinApi.Genere,
                    [new LigneBulletinApiDto(Guid.NewGuid(), IdMaths, "Mathématiques", 4m, null, e.Moyenne, 13m, e.RangMaths, null)],
                    new SyntheseBulletinApiDto(Guid.NewGuid(), e.Moyenne, 13m, e.Rang, 3, null, null)))
                .ToList());
        }

        public Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct) => throw new NotSupportedException();
        public Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeEleves : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(Classe
                .Select(e => new EleveApiDto(e.EleveId, "M-" + e.Prenom, e.Prenom, e.Nom, Guid.NewGuid(), true, e.Sexe,
                    new DateTime(2010, 3, 12), "Mirriah"))
                .ToList());
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasses : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([new ClasseApiDto(IdClasse, "Terminale D", Guid.NewGuid(), null, IdAnnee, 70, CycleApi.Lycee, TypeEnseignementApi.General, null)]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodes : IPeriodeNotationRepository
    {
        public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>([new PeriodeNotationApiDto(IdPeriode, IdAnnee, "Semestre 1", DateTime.Today, DateTime.Today.AddMonths(4), false, true)]);
        public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnnees : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([new AnneeScolaireApiDto(IdAnnee, "2025-2026", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(8))]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEtablissement : IEtablissementRepository
    {
        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(new EtablissementApiDto(
            Guid.NewGuid(), "CES Ibil", SecteurApi.Public, "Mirriah", "Zinder", "+227 20 00 00 00", "ces.ibil@exemple.ne", null,
            "Moussa Hamidou", "Le Proviseur", "0744/MEN", 10m, 7, 70, false, false));
        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectations : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignants : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Le calcul de la classe par le moteur : une seule matière, les moyennes de <see cref="Classe"/>.</summary>
    private static ApercuBulletinClasse ApercuClasse() => ConstructeurDocumentBulletinTests.Apercu(
        Classe.Select(e => new EleveCalcul(e.EleveId, true, e.Sexe)).ToList(),
        [("Mathématiques", 4m)],
        Classe.Select(e => (e.EleveId, "Mathématiques", e.Moyenne)).ToList());

    private static async Task<BulletinViewModel> OuvrirAsync(int index, OrigineBulletin? origine, IReadOnlyList<string> permissions, bool enPanne = false)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions);
        ContexteBulletin.Ouvrir((Classe[index].BulletinId, Classe[index].EleveId), origine,
            Classe.Select(e => (e.BulletinId, e.EleveId)).ToList());
        var (bulletins, eleves, classes, periodes, annees) = (new FakeBulletins(enPanne), new FakeEleves(), new FakeClasses(), new FakePeriodes(), new FakeAnnees());
        var (etablissement, affectations, enseignants, apercu) = (new FakeEtablissement(), new FakeAffectations(), new FakeEnseignants(), new ApercuFixe(ApercuClasse));
        var vm = new BulletinViewModel(bulletins, eleves, classes, periodes, annees, etablissement, affectations, enseignants, apercu,
            new ServiceDocumentsBulletin(bulletins, eleves, classes, periodes, annees, etablissement, affectations, enseignants, apercu));
        await AttendreAsync(vm);
        return vm;
    }

    private static async Task AttendreAsync(BulletinViewModel vm)
    {
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
    }

    private static void Nettoyer()
    {
        SessionUtilisateur.Fermer();
        ContexteBulletin.Ouvrir(default, null);
        ContexteBulletin.Prochain = null;
    }

    [Fact]
    public async Task Retour_ramene_a_lecran_dorigine_et_repose_son_contexte()
    {
        try
        {
            var contexteRepose = false;
            var vm = await OuvrirAsync(0, new OrigineBulletin("notes", "Notes & bulletins", () => contexteRepose = true), []);
            string? route = null;
            vm.NavigationDemandee += (_, r) => route = r;

            vm.RetourCommand.Execute(null);

            Assert.Equal("notes", route);
            Assert.True(contexteRepose);
            Assert.Equal("Retour à Notes & bulletins", vm.LibelleRetour);
            Assert.Equal("Notes & bulletins", vm.FilAriane[0].Texte);
            Assert.Null(ContexteBulletin.Origine);
            Assert.Null(ContexteBulletin.Suite);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Precedent_et_suivant_parcourent_la_classe_sans_revenir_a_la_liste()
    {
        try
        {
            var vm = await OuvrirAsync(0, null, []);

            Assert.Equal("Élève 1 sur 3", vm.PositionAffichee);
            Assert.False(vm.ElevePrecedentCommand.CanExecute(null));
            Assert.True(vm.EleveSuivantCommand.CanExecute(null));

            await vm.EleveSuivantCommand.ExecuteAsync(null);
            await AttendreAsync(vm);

            Assert.Equal("Binta Boubacar", vm.NomEleveAffiche);
            Assert.Equal("Élève 2 sur 3", vm.PositionAffichee);
            Assert.True(vm.ElevePrecedentCommand.CanExecute(null));

            await vm.EleveSuivantCommand.ExecuteAsync(null);
            await AttendreAsync(vm);
            Assert.False(vm.EleveSuivantCommand.CanExecute(null));
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_rang_partage_est_marque_ex_aequo_et_1re_au_feminin()
    {
        try
        {
            var vm = await OuvrirAsync(0, null, []);
            var document = vm.Document!;

            Assert.Equal(("2", "e", true), (document.Identite.Rang.Nombre, document.Identite.Rang.Suffixe, document.Identite.Rang.ExAequo));
            Assert.Equal("3", document.Identite.Effectif);
            Assert.True(document.Tableau.Lignes.Single().Rang.ExAequo);
            Assert.Equal(("Née le", "12/03/2010 à Mirriah"), (document.Identite.LibelleNaissance, document.Identite.Naissance));
            Assert.Equal("15,00", document.Tableau.PlusForte);
            Assert.Equal("12,00", document.Tableau.PlusFaible);
            Assert.Equal("Mirriah  ·  Zinder  ·  Tél. +227 20 00 00 00  ·  ces.ibil@exemple.ne  ·  Agrément n° 0744/MEN", document.Entete.LigneDetails);

            var premier = await OuvrirAsync(2, null, []);
            Assert.Equal(("1", "er", false), (premier.Document!.Identite.Rang.Nombre, premier.Document.Identite.Rang.Suffixe, premier.Document.Identite.Rang.ExAequo));
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_panne_de_lecture_affiche_un_message_et_jamais_une_feuille_vide()
    {
        try
        {
            var vm = await OuvrirAsync(0, null, [], enPanne: true);

            Assert.NotNull(vm.ErreurChargement);
            Assert.DoesNotContain("SQLite", vm.ErreurChargement);
            Assert.False(vm.AfficherDocument);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Publier_nest_propose_qua_qui_en_a_le_droit()
    {
        try
        {
            var sansDroit = await OuvrirAsync(0, null, []);
            Assert.False(sansDroit.PeutPublier);

            var avecDroit = await OuvrirAsync(0, null, [CodesPermission.BulletinPublier]);
            Assert.True(avecDroit.PeutPublier);
        }
        finally { Nettoyer(); }
    }

    /// <summary>« Exporter › Ce bulletin » (RAPPORT.md §117) : exactement la page affichée, sous un nom de fichier lisible.</summary>
    [Fact]
    public async Task Exporter_ce_bulletin_prend_la_page_affichee()
    {
        try
        {
            var vm = await OuvrirAsync(0, null, []);

            var export = vm.PreparerExportEleve(FormatExportBulletin.Pdf);

            Assert.NotNull(export);
            Assert.Same(vm.Document, Assert.Single(export.Pages));
            Assert.Equal("bulletin-abdou-awa-semestre-1-2025-2026.pdf", export.NomFichier);
            Assert.Equal("Le bulletin de ABDOU Awa", export.Sujet);
        }
        finally { Nettoyer(); }
    }

    /// <summary>« Exporter › Toute la classe » : une page par élève, dans l'ordre de la liste (et de « précédent / suivant »),
    /// quel que soit l'élève affiché.</summary>
    [Fact]
    public async Task Exporter_toute_la_classe_donne_une_page_par_eleve_dans_lordre_de_la_liste()
    {
        try
        {
            var vm = await OuvrirAsync(1, null, []);

            var export = await vm.PreparerExportClasseAsync(FormatExportBulletin.Word);

            Assert.NotNull(export);
            Assert.Equal(new[] { "ABDOU Awa", "BOUBACAR Binta", "CHAIBOU Chaïbou" }, export.Pages.Select(p => p.Identite.NomPrenom));
            Assert.Equal("bulletins-terminale-d-semestre-1-2025-2026.docx", export.NomFichier);
            Assert.Equal("Les 3 bulletins de Terminale D", export.Sujet);
            Assert.False(vm.EstExportEnCours);
            Assert.Null(vm.MessageErreurExport);
            Assert.True(vm.PeutExporter);
        }
        finally { Nettoyer(); }
    }

    /// <summary>L'écran suit l'export : avancement (menu en attente), puis la confirmation ou la raison de l'échec.</summary>
    [Fact]
    public async Task Le_suivi_de_lexport_affiche_lavancement_puis_le_resultat()
    {
        try
        {
            var vm = await OuvrirAsync(0, null, []);

            vm.SignalerAvancement("Création du PDF : 1 page sur 3…");
            Assert.True(vm.EstExportEnCours);
            Assert.False(vm.PeutExporter);
            Assert.Null(vm.PreparerExportEleve(FormatExportBulletin.Pdf)); // un export à la fois

            vm.SignalerAvancement(null);
            vm.SignalerEchecExport("Le fichier n'a pas pu être enregistré.");
            Assert.Equal("Le fichier n'a pas pu être enregistré.", vm.MessageErreurExport);

            vm.ConfirmerExport("Les 3 bulletins de Terminale D sont enregistrés : b.pdf.");
            Assert.Null(vm.MessageErreurExport);
            Assert.Equal("Les 3 bulletins de Terminale D sont enregistrés : b.pdf.", vm.MessageConfirmation);
            Assert.True(vm.PeutExporter);

            vm.FermerMessageCommand.Execute(null);
            Assert.Null(vm.MessageConfirmation);
        }
        finally { Nettoyer(); }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// RecuViewModel affichait jusque-là "Aminata Souleymane" figée. L'identité
/// vient désormais de ContexteRecu.Prochain et de GET /api/recus.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class RecuViewModelTests
{
    private static readonly Guid IdRecu = Guid.NewGuid();
    private static readonly Guid IdEleve = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdPaiement = Guid.NewGuid();
    private static readonly Guid IdModePaiement = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();

    private sealed class FakeRecuRepository : IRecuRepository
    {
        public Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<RecuApiDto>>([
                new RecuApiDto(IdRecu, "REC-2026-000042", IdEleve, IdPaiement, 60000m, null, new DateTime(2026, 9, 2), null, false, null),
            ]);
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([new EleveApiDto(IdEleve, "NE-0107", "Aminata", "Souleymane", Guid.NewGuid(), true)]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null)]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([new InscriptionApiDto(Guid.NewGuid(), IdEleve, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive)]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePaiementRepository : IPaiementRepository
    {
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PaiementApiDto>>([new PaiementApiDto(IdPaiement, IdEleve, Guid.NewGuid(), 60000m, new DateTime(2026, 9, 2), IdModePaiement, null, IdRecu, null)]);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> CreerPaiementsAsync(CreerPaiementsApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeModePaiementRepository : IModePaiementRepository
    {
        public Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ModePaiementApiDto>>([new ModePaiementApiDto(IdModePaiement, "AIRTEL", "Airtel Money", true, null)]);
        public Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverModePaiementAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEcheancierRepository : IEcheancierRepository
    {
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EcheancierApiDto>>([new EcheancierApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), 60000m, null, 60000m, 0m, StatutEcheancierApi.Solde)]);
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([new AnneeScolaireApiDto(IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1))]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static RecuViewModel CreerViewModel(FauxEtablissement? etablissement = null)
        => new(new FakeRecuRepository(), new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(),
               new FakePaiementRepository(), new FakeModePaiementRepository(), new FakeEcheancierRepository(),
               etablissement ?? new FauxEtablissement(), new FakeAnneeScolaireRepository());

    [Fact]
    public async Task ChargeLidentiteReelleDepuisLeContexte()
    {
        SessionUtilisateur.Fermer();
        ContexteRecu.Prochain = IdRecu;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("Aminata Souleymane", vm.NomEleveAffiche);
            Assert.Equal("NE-0107", vm.MatriculeAffiche);
            Assert.Equal("3ème A", vm.ClasseAffichee);
            Assert.Equal("Airtel Money", vm.ModePaiementAffiche);
            Assert.Equal("REC-2026-000042", vm.NumeroRecuAffiche);
            Assert.Equal("60 000 FCFA", vm.MontantAffiche);
            Assert.Equal("0 FCFA", vm.SoldeRestantAffiche);
            Assert.Null(vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    [Fact]
    public async Task SansContexte_affiche_un_message_derreur_honnete()
    {
        SessionUtilisateur.Fermer();
        ContexteRecu.Prochain = null;
        try
        {
            var vm = CreerViewModel();
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.NotNull(vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    // =====================================================================================================
    // Point 14.5 (RAPPORT.md §124) : le reçu est une page dynamique, exportable en PDF et en Word, imprimable
    // =====================================================================================================

    private static async Task<RecuViewModel> ChargerAsync(FauxEtablissement? etablissement = null)
    {
        ContexteRecu.Prochain = IdRecu;
        var vm = CreerViewModel(etablissement);
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
        return vm;
    }

    [Fact]
    public async Task La_page_du_recu_vient_de_l_identite_de_l_etablissement_et_des_donnees_du_paiement()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = await ChargerAsync();

            var document = vm.Document!;
            Assert.True(vm.AfficherDocument);
            Assert.Equal("COMPLEXE SCOLAIRE LE SAHEL", document.Entete.NomEcole);
            Assert.Equal("2026-2027", document.Entete.AnneeScolaire);
            Assert.Equal("Aminata Souleymane", document.Identite.NomEleve);
            Assert.Equal("3ème A", document.Identite.Classe);
            Assert.Equal("Airtel Money", document.Identite.ModePaiement);
            Assert.Equal("60 000 FCFA", document.Montant);
            Assert.Equal("0 FCFA", document.SoldeRestant);
            Assert.Equal(new SignaturesDocumentRecu("Directeur", "Amadou Sahel"), document.Signatures);
            Assert.Equal("Fait à Niamey, le 02/09/2026", document.Pied.FaitA);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    [Fact]
    public async Task Exporter_et_imprimer_preparent_le_recu_affiche()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = await ChargerAsync();

            var pdf = vm.PreparerExport(FormatExportBulletin.Pdf);
            var word = vm.PreparerExport(FormatExportBulletin.Word);

            Assert.True(vm.PeutExporter);
            Assert.Equal("recu-rec-2026-000042-aminata-souleymane.pdf", pdf!.NomFichier);
            Assert.Equal("recu-rec-2026-000042-aminata-souleymane.docx", word!.NomFichier);
            Assert.Same(vm.Document, pdf.Document);
            Assert.Equal("Le reçu n° REC-2026-000042", pdf.Sujet);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    [Fact]
    public async Task Sans_recu_charge_rien_ne_s_exporte()
    {
        SessionUtilisateur.Fermer();
        ContexteRecu.Prochain = null;
        try
        {
            var vm = CreerViewModel();
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.False(vm.AfficherDocument);
            Assert.False(vm.PeutExporter);
            Assert.Null(vm.PreparerExport(FormatExportBulletin.Pdf));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    [Fact]
    public async Task Pendant_un_export_les_boutons_attendent_et_les_messages_se_suivent()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = await ChargerAsync();

            vm.SignalerAvancement("Création du PDF…");
            Assert.True(vm.EstExportEnCours);
            Assert.False(vm.PeutExporter);
            Assert.Null(vm.PreparerExport(FormatExportBulletin.Pdf));
            Assert.Equal("Création du PDF…", vm.AvancementExport);

            vm.SignalerAvancement(null);
            Assert.True(vm.PeutExporter);

            vm.SignalerEchecExport("Le fichier n'a pas pu être enregistré.");
            Assert.Equal("Le fichier n'a pas pu être enregistré.", vm.MessageErreurExport);
            Assert.Null(vm.MessageConfirmation);

            vm.ConfirmerExport("Le reçu est enregistré.");
            Assert.Equal("Le reçu est enregistré.", vm.MessageConfirmation);
            Assert.Null(vm.MessageErreurExport);

            vm.FermerMessageCommand.Execute(null);
            Assert.Null(vm.MessageConfirmation);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    [Fact]
    public async Task Une_panne_de_l_identite_de_l_etablissement_est_dite_sans_afficher_de_page()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = await ChargerAsync(new FauxEtablissement { EchecLecture = new AppelApiEchoueException("Identité de l'établissement illisible.") });

            Assert.Equal("Identité de l'établissement illisible.", vm.ErreurChargement);
            Assert.False(vm.AfficherDocument);
            Assert.Null(vm.Document);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new RecuViewModel();

        Assert.NotNull(vm);
    }

    // ---------- Retour vers l'écran d'origine (2026-10-27 : il ramenait toujours à la liste des élèves) ----------

    [Fact]
    public void Retour_ramene_a_l_ecran_d_ou_le_recu_a_ete_ouvert()
    {
        ContexteRecu.Ouvrir(IdRecu, new OrigineNavigation("finances", "Finances"));
        var vm = CreerViewModel();
        string? destination = null;
        vm.NavigationDemandee += (_, cible) => destination = cible;

        vm.RetourCommand.Execute(null);

        Assert.Equal("finances", destination);
        Assert.Equal("Retour à Finances", vm.LibelleRetour);
        Assert.Equal("Finances", vm.FilAriane[0].Texte);
        Assert.Null(ContexteRecu.Origine); // lu une seule fois
    }

    [Fact]
    public void Depuis_la_fiche_eleve_le_retour_rouvre_la_fiche_du_meme_eleve()
    {
        var eleveRepris = false;
        ContexteRecu.Ouvrir(IdRecu, new OrigineNavigation("eleves-fiche", "Fiche élève", () => eleveRepris = true));
        var vm = CreerViewModel();
        string? destination = null;
        vm.NavigationDemandee += (_, cible) => destination = cible;

        vm.RetourCommand.Execute(null);

        Assert.Equal("eleves-fiche", destination);
        Assert.True(eleveRepris);
    }

    [Fact]
    public void Sans_origine_le_retour_reste_la_liste_des_eleves()
    {
        ContexteRecu.Ouvrir(IdRecu, origine: null);
        var vm = CreerViewModel();
        string? destination = null;
        vm.NavigationDemandee += (_, cible) => destination = cible;

        vm.RetourCommand.Execute(null);

        Assert.Equal("eleves", destination);
        Assert.Equal("Retour à la liste des élèves", vm.LibelleRetour);
    }
}

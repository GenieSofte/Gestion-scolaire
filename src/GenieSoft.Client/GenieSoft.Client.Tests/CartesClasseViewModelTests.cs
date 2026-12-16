using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>L'écran « Cartes de la classe » (RAPPORT.md §127.6-C, lot 3) : les élèves d'une classe ou d'une sélection, cochables, avec leur état ;
/// le résumé de préparation ; l'aperçu de l'élève choisi ; les cartes établies avant l'export, la réimpression consignée après ; un message de succès
/// et d'échec par action (§127.6-F).</summary>
[Collection("État applicatif statique séquentiel")]
public class CartesClasseViewModelTests
{
    private static readonly AnneeScolaireApiDto Ancienne = new(Guid.NewGuid(), "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 7, 1));
    private static readonly AnneeScolaireApiDto Annee = new(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));

    private sealed class FauxEleves(IReadOnlyList<EleveApiDto> eleves) : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult(eleves);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxInscriptions(IReadOnlyList<InscriptionApiDto> inscriptions) : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(inscriptions);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxClasses(IReadOnlyList<ClasseApiDto> classes) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(classes);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxAnnees : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([Ancienne, Annee]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Le registre en mémoire, avec les règles du service du poste : une carte valable par élève et par année, rang suivant.</summary>
    private sealed class FauxCartes(IReadOnlyList<EleveApiDto> eleves) : IServiceCartesScolaires
    {
        public List<CarteScolaireLigne> Cartes { get; } = [];
        public List<Guid> Reimpressions { get; } = [];
        public Guid? EchecPour { get; set; }

        public Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesEleveAsync(Guid eleveId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CarteScolaireLigne>>(Cartes.Where(c => c.EleveId == eleveId).ToList());

        public Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CarteScolaireLigne>>(Cartes.ToList());

        public Task<CarteScolaireLigne> EmettreAsync(Guid eleveId, Guid inscriptionId, Guid anneeScolaireId, CancellationToken ct)
        {
            if (EchecPour == eleveId) return Task.FromException<CarteScolaireLigne>(new DomainException("Le registre est verrouillé."));
            var valable = Cartes.FirstOrDefault(c => c.EleveId == eleveId && c.AnneeScolaireId == anneeScolaireId && c.Statut == StatutCarteScolaire.Valable);
            return Task.FromResult(valable ?? Ajouter(eleveId, anneeScolaireId));
        }

        public Task<CarteScolaireLigne> RemplacerAsync(Guid carteId, string? motif, CancellationToken ct) => throw new NotSupportedException();
        public Task DeclarerPerdueAsync(Guid carteId, string? motif, CancellationToken ct) => throw new NotSupportedException();

        public Task ConsignerReimpressionAsync(Guid carteId, CancellationToken ct)
        {
            Reimpressions.Add(carteId);
            return Task.CompletedTask;
        }

        public CarteScolaireLigne Ajouter(Guid eleveId, Guid anneeId)
        {
            var matricule = eleves.First(e => e.Id == eleveId).NumeroMatricule;
            var rang = Cartes.Where(c => c.EleveId == eleveId && c.AnneeScolaireId == anneeId).Select(c => c.Rang).DefaultIfEmpty(0).Max() + 1;
            var carte = new CarteScolaireLigne(Guid.NewGuid(), eleveId, anneeId, rang, CarteScolaire.ComposerNumero(matricule, 2026, rang),
                StatutCarteScolaire.Valable, DateTime.UtcNow, "Moussa Garba", null, null);
            Cartes.Add(carte);
            return carte;
        }
    }

    private sealed record Ecran(CartesClasseViewModel Vm, FauxCartes Cartes, IReadOnlyList<EleveApiDto> Eleves);

    // 4e B : Adam ABDOU (prêt, et inscrit l'an dernier en 5e B), Zara ABDOU (sans photo), Bachir ALIO (date de naissance manquante) ; 3e A : Inès DIALLO.
    private static readonly ClasseApiDto ClasseA = ConstructeurCarteScolaireTests.Classe("4e B") with { AnneeScolaireId = Annee.Id };
    private static readonly ClasseApiDto ClasseB = ConstructeurCarteScolaireTests.Classe("3e A") with { AnneeScolaireId = Annee.Id };
    private static readonly ClasseApiDto ClasseAncienne = ConstructeurCarteScolaireTests.Classe("5e B") with { AnneeScolaireId = Ancienne.Id };

    /// <summary>Ouvre l'écran. <paramref name="contexte"/> reçoit les élèves et rend le contexte de navigation (sélection de la liste ou classe).</summary>
    private static async Task<Ecran> OuvrirAsync(
        Action<FauxCartes, IReadOnlyList<EleveApiDto>>? registre = null, Func<IReadOnlyList<EleveApiDto>, ContexteCartesClasse?>? contexte = null)
    {
        var adam = ConstructeurCarteScolaireTests.Aichatou(nom: "Abdou", prenom: "Adam", sexe: "M", matricule: "CSB-0001") with { PhotoNomFichier = "adam.jpg" };
        var zara = ConstructeurCarteScolaireTests.Aichatou(nom: "Abdou", prenom: "Zara", matricule: "CSB-0002");
        var bachir = ConstructeurCarteScolaireTests.Aichatou(nom: "Alio", prenom: "Bachir", sexe: "M", matricule: "CSB-0003")
            with { DateNaissance = null, PhotoNomFichier = "bachir.jpg" };
        var ines = ConstructeurCarteScolaireTests.Aichatou(nom: "Diallo", prenom: "Inès", matricule: "CSB-0004") with { PhotoNomFichier = "ines.jpg" };
        IReadOnlyList<EleveApiDto> eleves = [adam, zara, bachir, ines];
        InscriptionApiDto Inscrire(EleveApiDto e, ClasseApiDto c) =>
            new(Guid.NewGuid(), e.Id, c.AnneeScolaireId, c.Id, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);

        var cartes = new FauxCartes(eleves);
        registre?.Invoke(cartes, eleves);
        ContexteCartesClasse.Prochain = contexte?.Invoke(eleves);
        var vm = new CartesClasseViewModel(
            new FauxEleves(eleves),
            new FauxInscriptions([
                Inscrire(adam, ClasseAncienne), Inscrire(adam, ClasseA), Inscrire(zara, ClasseA), Inscrire(bachir, ClasseA), Inscrire(ines, ClasseB)]),
            new FauxClasses([ClasseB, ClasseA, ClasseAncienne]), new FauxAnnees(),
            new FauxEtablissement { Etablissement = ConstructeurCarteScolaireTests.Babari() },
            new FauxServicePhotos(id => eleves.FirstOrDefault(e => e.Id == id)?.PhotoNomFichier is { } nom ? $"/photos/{nom}" : null), cartes);
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
        return new Ecran(vm, cartes, eleves);
    }

    private static async Task<(CartesClasseViewModel Vm, FauxCartes Cartes)> OuvrirSurLaClasseAAsync(
        Action<FauxCartes, IReadOnlyList<EleveApiDto>>? registre = null)
    {
        var ecran = await OuvrirAsync(registre, _ => new ContexteCartesClasse(null, ClasseA.Id));
        Assert.Equal("4e B", ecran.Vm.ClasseChoisie!.Nom);
        return (ecran.Vm, ecran.Cartes);
    }

    private static readonly string[] DroitsCarte = [CodesPermission.CarteScolaireEmettre, CodesPermission.CarteScolaireRemplacer];

    private static async Task AvecSessionAsync(Func<Task> test, params string[] permissions)
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions.Length == 0 ? DroitsCarte : permissions);
            await test();
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteCartesClasse.Prochain = null;
            ContexteFicheEleve.Prochain = null;
        }
    }

    // ---------------------------------------------------------------------------------------------------- Ouvrir

    [Fact]
    public Task Sans_contexte_l_ecran_s_ouvre_sur_la_derniere_annee_et_sa_premiere_classe() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync()).Vm;

        Assert.Null(vm.ErreurChargement);
        Assert.Equal(Annee.Id, vm.AnneeChoisie!.Id);
        Assert.Equal(["3e A", "4e B"], vm.Classes.Select(c => c.Nom));
        Assert.Equal("3e A", vm.ClasseChoisie!.Nom);
        Assert.Equal(["Inès DIALLO"], vm.Lignes.Select(l => l.Carte.NomEleve));
        Assert.False(vm.EstSelectionListe);
    });

    [Fact]
    public Task Ouvert_sur_une_classe_l_ecran_montre_ses_eleves_coches_et_l_apercu_du_premier() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();

        Assert.Equal(["Adam ABDOU", "Zara ABDOU", "Bachir ALIO"], vm.Lignes.Select(l => l.Carte.NomEleve));
        Assert.Equal(["Prête", "Sans photo", "Incomplète"], vm.Lignes.Select(l => l.Carte.LibelleEtat));
        Assert.True(vm.Lignes.All(l => l.EstCochee));
        Assert.Equal("1 carte prête · 1 sans photo · 1 incomplète", vm.Resume);
        Assert.Equal("3 élèves cochés sur 3", vm.TexteCompteur);
        Assert.Equal("Adam ABDOU", vm.LigneChoisie!.Carte.NomEleve);
        Assert.Equal("N° CSB-0001-26-1", vm.DocumentApercu!.Numero);
    });

    [Fact]
    public Task Changer_de_classe_ou_d_annee_recharge_la_liste() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();

        vm.ClasseChoisie = vm.Classes.First(c => c.Nom == "3e A");
        Assert.Equal(["Inès DIALLO"], vm.Lignes.Select(l => l.Carte.NomEleve));

        vm.AnneeChoisie = vm.Annees.First(a => a.Id == Ancienne.Id);
        Assert.Equal(["5e B"], vm.Classes.Select(c => c.Nom));
        Assert.Equal(["Adam ABDOU"], vm.Lignes.Select(l => l.Carte.NomEleve));
    });

    [Fact]
    public Task Ouvert_depuis_la_liste_l_ecran_montre_les_eleves_choisis_dans_leur_classe_actuelle() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync(contexte: e => new ContexteCartesClasse([e[3].Id, e[0].Id], null))).Vm;

        Assert.True(vm.EstSelectionListe);
        Assert.Equal("2 élèves choisis dans la liste des élèves", vm.TexteSelectionListe);
        Assert.Equal(["Adam ABDOU", "Inès DIALLO"], vm.Lignes.Select(l => l.Carte.NomEleve));
        Assert.Equal(["4e B", "3e A"], vm.Lignes.Select(l => l.Carte.Classe));

        vm.ChoisirUneClasseCommand.Execute(null);

        Assert.False(vm.EstSelectionListe);
        Assert.Equal("3e A", vm.ClasseChoisie!.Nom);
        Assert.Equal(["Inès DIALLO"], vm.Lignes.Select(l => l.Carte.NomEleve));
    });

    [Fact]
    public Task Sans_le_droit_d_etablir_une_carte_l_ecran_le_dit() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync()).Vm;

        Assert.Equal(GardeDroits.MessageRefus("établir une carte scolaire"), vm.ErreurChargement);
        Assert.Empty(vm.Lignes);
    }, CodesPermission.EleveModifier);

    // ---------------------------------------------------------------------------------------------------- Choisir

    [Fact]
    public Task La_recherche_filtre_les_eleves_sans_changer_ce_qui_est_coche() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();

        vm.Recherche = "zara";
        Assert.Equal(["Zara ABDOU"], vm.LignesAffichees.Select(l => l.Carte.NomEleve));
        Assert.Equal(3, vm.Lignes.Count(l => l.EstCochee));

        vm.Recherche = "CSB-0003";
        Assert.Equal(["Bachir ALIO"], vm.LignesAffichees.Select(l => l.Carte.NomEleve));

        vm.Recherche = "";
        Assert.Equal(3, vm.LignesAffichees.Count);
    });

    [Fact]
    public Task Tout_decocher_puis_cocher_met_a_jour_le_resume_et_le_compteur() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();

        vm.ToutDecocherCommand.Execute(null);
        Assert.Equal("Aucun élève coché", vm.Resume);
        Assert.False(vm.PeutExporter);

        vm.Lignes[1].EstCochee = true;
        Assert.Equal("0 carte prête · 1 sans photo", vm.Resume);
        Assert.Equal("1 élève coché sur 3", vm.TexteCompteur);
        Assert.True(vm.PeutExporter);

        vm.ToutCocherCommand.Execute(null);
        Assert.Equal("3 élèves cochés sur 3", vm.TexteCompteur);
    });

    [Fact]
    public Task Choisir_un_eleve_incomplet_montre_la_raison_et_mene_a_sa_fiche() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();
        string? route = null;
        vm.NavigationDemandee += (_, r) => route = r;

        vm.LigneChoisie = vm.Lignes[2];

        Assert.Null(vm.DocumentApercu);
        Assert.Contains("date de naissance", vm.MotifApercu, StringComparison.OrdinalIgnoreCase);
        Assert.True(vm.AfficherCompleterFiche);
        vm.CompleterFicheCommand.Execute(null);
        Assert.Equal("eleves-fiche", route);
        Assert.Equal(vm.Lignes[2].Carte.Eleve.Id, ContexteFicheEleve.Prochain!.Id);
    });

    // ---------------------------------------------------------------------------------------------------- Exporter

    [Fact]
    public Task L_export_etablit_les_cartes_manquantes_et_ecarte_les_incompletes() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();

        var export = await vm.PreparerExportAsync(FormatExportBulletin.Pdf, DispositionCartes.UneParPage);

        Assert.NotNull(export);
        Assert.Equal(["Adam ABDOU", "Zara ABDOU"], export.Cartes.Select(c => c.NomEleve));
        Assert.Equal(2, cartes.Cartes.Count);
        Assert.Equal("cartes-scolaires-4e-b-2026-2027.pdf", export.NomFichier);

        vm.ConfirmerExport(export.MessageConfirmation(export.NomFichier));

        Assert.Equal("Les 2 cartes de 4e B sont enregistrées : cartes-scolaires-4e-b-2026-2027.pdf. 2 cartes établies. "
                     + "1 élève écarté, carte incomplète : Bachir ALIO. 1 carte sans photo, avec un cadre vide. "
                     + "Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.", vm.MessageConfirmation);
        Assert.Empty(cartes.Reimpressions);
        Assert.All(vm.Lignes.Take(2), l => Assert.NotNull(l.Carte.CarteValable));
    });

    [Fact]
    public Task Une_carte_deja_valable_garde_son_numero_et_sa_sortie_est_une_reimpression() => AvecSessionAsync(async () =>
    {
        CarteScolaireLigne? existante = null;
        var (vm, cartes) = await OuvrirSurLaClasseAAsync((c, e) => existante = c.Ajouter(e[0].Id, Annee.Id));
        vm.Lignes[1].EstCochee = false;
        vm.Lignes[2].EstCochee = false;

        var export = await vm.PreparerExportAsync(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4);
        vm.ConfirmerExport(export!.MessageConfirmation(export.NomFichier));

        Assert.Equal(existante!.Id, vm.Lignes[0].Carte.CarteValable!.Id);
        Assert.Equal("N° CSB-0001-26-1", export.Cartes[0].Numero);
        Assert.Single(cartes.Cartes);
        Assert.Equal([existante.Id], cartes.Reimpressions);
        Assert.Equal("La carte de Adam ABDOU est enregistrée : planche-cartes-scolaires-4e-b-2026-2027.pdf.", vm.MessageConfirmation);
    });

    [Fact]
    public Task Si_aucune_carte_cochee_n_est_prete_rien_ne_sort_et_l_ecran_le_dit() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();
        vm.ToutDecocherCommand.Execute(null);
        vm.Lignes[2].EstCochee = true;

        Assert.Null(await vm.PreparerExportAsync(FormatExportBulletin.Pdf, DispositionCartes.UneParPage));
        Assert.Equal("Aucune des cartes cochées n'est prête : complétez les fiches signalées « Incomplète », puis réessayez.", vm.MessageErreur);
    });

    [Fact]
    public Task Un_echec_d_etablissement_arrete_l_export_avec_un_message_clair() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();
        cartes.EchecPour = vm.Lignes[1].Carte.Eleve.Id;

        Assert.Null(await vm.PreparerExportAsync(FormatExportBulletin.Pdf, DispositionCartes.UneParPage));

        Assert.StartsWith("La carte de Zara ABDOU n'a pas pu être établie. ", vm.MessageErreur);
        Assert.DoesNotContain("Exception", vm.MessageErreur);
        Assert.False(vm.EstOperationEnCours);
    });

    [Fact]
    public Task Un_echec_d_ecriture_dit_que_les_cartes_etablies_gardent_leur_numero() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();

        var export = await vm.PreparerExportAsync(FormatExportBulletin.Archive, DispositionCartes.UneParPage);
        vm.SignalerEchecExport("Le fichier n'a pas pu être enregistré.");

        Assert.NotNull(export);
        Assert.Equal("Le fichier n'a pas pu être enregistré. Les 2 cartes établies gardent leur numéro à votre prochain essai.", vm.MessageErreur);
        Assert.Null(vm.MessageConfirmation);

        // Au second essai, elles ne sont ni établies à nouveau ni comptées comme réimpressions.
        var second = await vm.PreparerExportAsync(FormatExportBulletin.Archive, DispositionCartes.UneParPage);
        vm.ConfirmerExport(second!.MessageConfirmation("cartes.zip"));
        Assert.Equal(2, cartes.Cartes.Count);
        Assert.Empty(cartes.Reimpressions);
        Assert.StartsWith("2 images enregistrées dans cartes.zip. 2 cartes établies.", vm.MessageConfirmation);
    });

    [Fact]
    public Task L_avancement_s_affiche_pendant_l_export() => AvecSessionAsync(async () =>
    {
        var (vm, cartes) = await OuvrirSurLaClasseAAsync();

        vm.SignalerAvancement("Création du PDF : 1 page sur 3…");
        Assert.True(vm.EstExportEnCours);
        Assert.False(vm.PeutExporter);

        vm.SignalerAvancement(null);
        Assert.False(vm.EstExportEnCours);
        Assert.True(vm.PeutExporter);
    });

    // ---------------------------------------------------------------------------------------------------- Avant d'imprimer (§233)

    [Fact]
    public Task Avant_d_imprimer_les_eleves_sans_photo_sont_signales_et_peuvent_etre_ecartes() => AvecSessionAsync(async () =>
    {
        var (vm, _) = await OuvrirSurLaClasseAAsync();

        Assert.False(vm.VerifierAvantImpression(DispositionCartes.PlancheA4));

        Assert.True(vm.AfficherVerificationImpression);
        Assert.Equal("1 carte prête (1 feuille).", vm.TitreVerificationImpression);
        Assert.Equal("1 élève sans photo : Zara ABDOU.", vm.TexteVerificationImpression);
        Assert.True(vm.PeutImprimerSansEux);

        Assert.Equal(DispositionCartes.PlancheA4, vm.ImprimerSansEux());
        Assert.False(vm.Lignes[1].EstCochee);
        Assert.False(vm.AfficherVerificationImpression);
        Assert.True(vm.VerifierAvantImpression(DispositionCartes.PlancheA4));
        var export = await vm.PreparerExportAsync(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4);
        Assert.Equal(["Adam ABDOU"], export!.Cartes.Select(c => c.NomEleve));
    });

    [Fact]
    public Task Imprimer_quand_meme_garde_les_eleves_sans_photo_et_annuler_n_imprime_rien() => AvecSessionAsync(async () =>
    {
        var (vm, _) = await OuvrirSurLaClasseAAsync();

        Assert.False(vm.VerifierAvantImpression(DispositionCartes.UneParPage));
        Assert.Equal("1 carte prête.", vm.TitreVerificationImpression);
        Assert.Equal(DispositionCartes.UneParPage, vm.ImprimerQuandMeme());
        Assert.True(vm.Lignes[1].EstCochee);
        Assert.False(vm.AfficherVerificationImpression);

        Assert.False(vm.VerifierAvantImpression(DispositionCartes.UneParPage));
        vm.AnnulerImpressionCommand.Execute(null);
        Assert.False(vm.AfficherVerificationImpression);
        Assert.True(vm.Lignes.All(l => l.EstCochee));

        // Seule Zara, sans photo, est cochée : aucune carte prête, « Imprimer sans eux » n'est pas proposé.
        vm.ToutDecocherCommand.Execute(null);
        vm.Lignes[1].EstCochee = true;
        Assert.False(vm.VerifierAvantImpression(DispositionCartes.PlancheA4));
        Assert.Equal("Aucune carte prête.", vm.TitreVerificationImpression);
        Assert.False(vm.PeutImprimerSansEux);

        // La question portait sur l'ancienne sélection : la changer la retire.
        vm.Lignes[0].EstCochee = true;
        Assert.False(vm.AfficherVerificationImpression);
    });

    // ---------------------------------------------------------------------------------------------------- Écrans

    private static async Task<(Window Fenetre, CartesClasseView Vue)> MontrerAsync(double largeur)
    {
        var vue = new CartesClasseView();
        var (vm, _) = await OuvrirSurLaClasseAAsync();
        vue.DataContext = vm;
        var fenetre = new Window { Width = largeur, Height = 900, Content = vue };
        fenetre.Show();
        Dispatcher.UIThread.RunJobs();
        fenetre.UpdateLayout();
        return (fenetre, vue);
    }

    /// <summary>L'aperçu garde toujours les proportions de la carte (85,6 × 54 mm), sans jamais déborder de sa zone.</summary>
    private static void VerifierApercu(CartesClasseView vue)
    {
        var apercu = vue.FindControl<Viewbox>("Apercu")!;
        var zone = vue.FindControl<Border>("ZoneApercu")!;
        Assert.True(apercu.IsVisible);
        Assert.InRange(apercu.Bounds.Width / apercu.Bounds.Height, 323.53 / 204.09 - 0.01, 323.53 / 204.09 + 0.01);
        Assert.True(apercu.Bounds.Width <= zone.Bounds.Width + 0.5, $"Aperçu plus large que sa zone : {apercu.Bounds.Width} > {zone.Bounds.Width}.");
    }

    [AvaloniaFact]
    public Task A_1366_px_le_choix_est_a_gauche_et_l_apercu_a_droite() => AvecSessionAsync(async () =>
    {
        var (fenetre, vue) = await MontrerAsync(1366);
        var panneau = vue.FindControl<Border>("Panneau")!;
        var zone = vue.FindControl<Border>("ZoneApercu")!;

        Assert.Equal(1, Grid.GetColumn(zone));
        Assert.True(zone.Bounds.X > panneau.Bounds.Right, "L'aperçu doit être à droite du panneau de choix.");
        Assert.Equal(440, panneau.Bounds.Width, 0.5);
        Assert.Equal(3, vue.FindControl<ListBox>("ListeEleves")!.ItemCount);
        VerifierApercu(vue);
        fenetre.Close();
    });

    [AvaloniaFact]
    public Task A_900_px_le_choix_passe_au_dessus_de_l_apercu() => AvecSessionAsync(async () =>
    {
        var (fenetre, vue) = await MontrerAsync(900);
        var panneau = vue.FindControl<Border>("Panneau")!;
        var zone = vue.FindControl<Border>("ZoneApercu")!;

        Assert.Equal(1, Grid.GetRow(zone));
        Assert.True(panneau.Bounds.Bottom <= zone.Bounds.Y, "Le panneau de choix doit être au-dessus de l'aperçu.");
        VerifierApercu(vue);
        fenetre.Close();
    });

    [AvaloniaFact]
    public Task A_420_px_tout_tient_dans_la_largeur_de_l_ecran() => AvecSessionAsync(async () =>
    {
        var (fenetre, vue) = await MontrerAsync(420);
        var corps = vue.FindControl<Grid>("Corps")!;
        var barre = vue.FindControl<Grid>("BarreActions")!;
        var actions = barre.Children.OfType<WrapPanel>().Single();

        Assert.True(corps.Bounds.Width <= 420, $"Le corps déborde : {corps.Bounds.Width} px.");
        Assert.Contains("etroit", barre.Classes);
        Assert.Equal(1, Grid.GetRow(actions));
        Assert.True(actions.Bounds.Right <= barre.Bounds.Width + 0.5, $"Actions hors de l'écran : {actions.Bounds.Right} > {barre.Bounds.Width}.");
        VerifierApercu(vue);
        fenetre.Close();
    });

    /// <summary>§233 : la question avant impression et ses trois boutons tiennent dans la largeur, du poste de bureau à l'écran étroit. Les rendus
    /// vont dans CAPTURES_CARTE si la variable est posée.</summary>
    [AvaloniaTheory]
    [InlineData(1366)]
    [InlineData(420)]
    public Task La_question_avant_impression_tient_dans_la_largeur(int largeur) => AvecSessionAsync(async () =>
    {
        var (fenetre, vue) = await MontrerAsync(largeur);
        var vm = (CartesClasseViewModel)vue.DataContext!;
        var question = vue.FindControl<StackPanel>("VerificationImpression")!;
        Assert.False(question.IsVisible);

        Assert.False(vm.VerifierAvantImpression(DispositionCartes.PlancheA4));
        Dispatcher.UIThread.RunJobs();
        fenetre.UpdateLayout();

        Assert.True(question.IsEffectivelyVisible);
        var boutons = question.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToList();
        Assert.Equal(["Imprimer sans eux", "Imprimer quand même", "Annuler"], boutons.Select(b => (string)b.Content!));
        Assert.All(boutons, b =>
        {
            Assert.True(b.IsVisible);
            var droite = b.TranslatePoint(new Point(b.Bounds.Width, 0), fenetre)!.Value.X;
            Assert.True(droite <= largeur + 0.5, $"« {b.Content} » sort de l'écran : {droite} > {largeur} px.");
        });

        if (Environment.GetEnvironmentVariable("CAPTURES_CARTE") is { Length: > 0 } dossier)
        {
            Directory.CreateDirectory(dossier);
            fenetre.CaptureRenderedFrame()!.Save(Path.Combine(dossier, $"cartes-classe-avant-impression-{largeur}.png"));
        }

        fenetre.Close();
    });
}

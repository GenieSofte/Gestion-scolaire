using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.Views.Documents;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>L'écran « Carte scolaire » (RAPPORT.md §127.6, lot 2) : la carte d'un élève réel et inscrit, plus aucun élève inventé (B5) ; la carte
/// établie à son premier export sous le numéro de l'aperçu, la réimpression consignée sous le même numéro ; remplacer (motif obligatoire), déclarer
/// perdue ; les droits ; « Retour à la fiche » qui rouvre la fiche du même élève (B3). Chaque action a son message de succès et d'échec (§127.6-F).</summary>
[Collection("État applicatif statique séquentiel")]
public class CarteScolaireViewModelTests
{
    private static readonly AnneeScolaireApiDto Annee = new(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));
    private const string Nom = "Aïchatou MAHAMADOU IBRAHIM";

    private static ClasseApiDto Classe() => ConstructeurCarteScolaireTests.Classe() with { AnneeScolaireId = Annee.Id };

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

    private sealed class FauxClasses(ClasseApiDto classe) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([classe]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxAnnees : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([Annee]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Le registre en mémoire, avec les mêmes règles que le service du poste : une carte valable par année, rang suivant, motif obligatoire.</summary>
    private sealed class FauxCartes(string matricule) : IServiceCartesScolaires
    {
        public List<CarteScolaireLigne> Cartes { get; } = [];
        public List<Guid> Reimpressions { get; } = [];
        public int Emissions { get; private set; }
        public Exception? EchecEmission { get; set; }

        public Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesEleveAsync(Guid eleveId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CarteScolaireLigne>>(Cartes.OrderByDescending(c => c.Rang).ToList());

        public Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesAsync(CancellationToken ct) => ObtenirCartesEleveAsync(Guid.Empty, ct);

        public Task<CarteScolaireLigne> EmettreAsync(Guid eleveId, Guid inscriptionId, Guid anneeScolaireId, CancellationToken ct)
        {
            if (EchecEmission is { } echec) return Task.FromException<CarteScolaireLigne>(echec);
            var valable = Cartes.FirstOrDefault(c => c.AnneeScolaireId == anneeScolaireId && c.Statut == StatutCarteScolaire.Valable);
            return Task.FromResult(valable ?? Ajouter(anneeScolaireId));
        }

        public Task<CarteScolaireLigne> RemplacerAsync(Guid carteId, string? motif, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(motif)) return Task.FromException<CarteScolaireLigne>(new DomainException("Indiquez le motif du remplacement."));
            var ancienne = Finir(carteId, StatutCarteScolaire.Remplacee, motif);
            return Task.FromResult(Ajouter(ancienne.AnneeScolaireId));
        }

        public Task DeclarerPerdueAsync(Guid carteId, string? motif, CancellationToken ct)
        {
            Finir(carteId, StatutCarteScolaire.Perdue, motif);
            return Task.CompletedTask;
        }

        public Task ConsignerReimpressionAsync(Guid carteId, CancellationToken ct)
        {
            Reimpressions.Add(carteId);
            return Task.CompletedTask;
        }

        public CarteScolaireLigne Ajouter(Guid anneeId)
        {
            Emissions++;
            var rang = Cartes.Where(c => c.AnneeScolaireId == anneeId).Select(c => c.Rang).DefaultIfEmpty(0).Max() + 1;
            var carte = new CarteScolaireLigne(Guid.NewGuid(), Guid.Empty, anneeId, rang, CarteScolaire.ComposerNumero(matricule, 2026, rang),
                StatutCarteScolaire.Valable, new DateTime(2026, 10, 26, 9, 0, 0, DateTimeKind.Utc), "Moussa Garba", null, null,
                CodeVerificationCarte.NouveauCode());
            Cartes.Add(carte);
            return carte;
        }

        private CarteScolaireLigne Finir(Guid carteId, StatutCarteScolaire statut, string? motif)
        {
            var index = Cartes.FindIndex(c => c.Id == carteId);
            var ancienne = Cartes[index];
            Cartes[index] = ancienne with
            {
                Statut = statut, MotifFinValidite = string.IsNullOrWhiteSpace(motif) ? null : motif.Trim(),
                FinValiditeLe = new DateTime(2026, 10, 27, 9, 0, 0, DateTimeKind.Utc),
            };
            return ancienne;
        }
    }

    private sealed record Ecran(CarteScolaireViewModel Vm, FauxCartes Cartes, FauxEtablissement Etablissement, EleveLigne Ligne);

    private static async Task<Ecran> OuvrirAsync(
        EleveApiDto? eleve = null, bool inscrit = true, bool avecContexte = true, string? photo = null,
        EtablissementApiDto? etablissement = null, Exception? echecLecture = null, Action<FauxCartes>? registre = null)
    {
        eleve ??= ConstructeurCarteScolaireTests.Aichatou();
        var classe = Classe();
        var ligne = new EleveLigne(eleve.Id, eleve.Prenom, eleve.Nom, eleve.NumeroMatricule, true);
        ContexteDocumentEleve.Prochain = avecContexte ? ligne : null;

        var cartes = new FauxCartes(eleve.NumeroMatricule);
        registre?.Invoke(cartes);
        var faux = new FauxEtablissement
        {
            Etablissement = etablissement ?? ConstructeurCarteScolaireTests.Babari(), EchecLecture = echecLecture,
        };
        var vm = new CarteScolaireViewModel(
            new FauxEleves([eleve]),
            new FauxInscriptions(inscrit
                ? [new InscriptionApiDto(Guid.NewGuid(), eleve.Id, Annee.Id, classe.Id, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive)]
                : []),
            new FauxClasses(classe), new FauxAnnees(), faux,
            new FauxServicePhotos(_ => photo), cartes);
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
        return new Ecran(vm, cartes, faux, ligne);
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
            ContexteDocumentEleve.Prochain = null;
            ContexteFicheEleve.Prochain = null;
            ContexteParametres.OngletInitial = null;
        }
    }

    private static string Texte(TexteExposant t) => t.Avant + t.Nombre + t.Exposant + t.Apres;

    private static async Task<string> ExporterAsync(CarteScolaireViewModel vm, FormatExportBulletin format = FormatExportBulletin.Pdf)
    {
        var export = await vm.PreparerExportAsync(format);
        Assert.NotNull(export);
        vm.ConfirmerExport(export.MessageConfirmation(export.NomFichier));
        return vm.MessageConfirmation!;
    }

    [Fact]
    public Task Cartes_de_toute_la_classe_ouvre_l_ecran_de_la_classe_de_l_eleve() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync()).Vm;
        string? route = null;
        vm.NavigationDemandee += (_, r) => route = r;

        vm.OuvrirCartesClasseCommand.Execute(null);

        Assert.Equal("eleves-cartes-classe", route);
        Assert.NotNull(ContexteCartesClasse.Prochain!.ClasseId);
        Assert.Null(ContexteCartesClasse.Prochain.Eleves);
        ContexteCartesClasse.Prochain = null;
    });

    // ---------------------------------------------------------------------------------------------------- Ouvrir

    [Fact]
    public Task La_carte_est_celle_de_l_eleve_consulte_sous_le_numero_qu_elle_aura() => AvecSessionAsync(async () =>
    {
        var (vm, _, _, _) = await OuvrirAsync();

        Assert.Null(ContexteDocumentEleve.Prochain); // Lu une seule fois, comme les autres contextes de navigation.
        Assert.Null(vm.ErreurChargement);
        Assert.True(vm.AfficherDocument);
        Assert.True(vm.PeutExporter);
        var carte = vm.Document!;
        Assert.Equal("N° CSB-0142-26-1", carte.Numero);
        Assert.Equal("COMPLEXE SCOLAIRE BABARI", carte.NomEcole);
        Assert.DoesNotContain(carte.Lignes, l => l.Premier.Etiquette.StartsWith("Contact") || l.Second?.Etiquette.StartsWith("Contact") == true);
        Assert.Equal("Pas encore établie : la carte n° CSB-0142-26-1 sera établie à son premier export ou à sa première impression.", vm.EtatCarte);
        Assert.True(vm.RegistreVide);
        Assert.Equal(["Élèves", Nom, "Carte scolaire"], vm.FilAriane.Select(m => m.Texte));
    });

    [Fact]
    public Task Sans_photo_sur_le_poste_l_ecran_previent_que_le_cadre_sera_vide() => AvecSessionAsync(async () =>
    {
        var sans = (await OuvrirAsync()).Vm;
        var avec = (await OuvrirAsync(photo: "/photos/aichatou.jpg")).Vm;

        Assert.Equal($"{Nom} n'a pas de photo : sa carte aura un cadre vide, pour une photo à coller.", sans.AvertissementPhoto);
        Assert.False(sans.Document!.AUnePhoto);
        Assert.Null(avec.AvertissementPhoto);
        Assert.Equal("/photos/aichatou.jpg", avec.Document!.Photo);
    });

    [Fact]
    public Task La_carte_ne_porte_aucun_contact_d_urgence() => AvecSessionAsync(async () =>
    {
        // RAPPORT.md §150, puis §230 (2026-12-16, après l'essai du §208) : aucun numéro de parent sur une carte qui se perd et se montre.
        var vm = (await OuvrirAsync()).Vm;

        Assert.DoesNotContain(vm.Document!.Lignes, l => l.Premier.Etiquette.StartsWith("Contact") || l.Second?.Etiquette.StartsWith("Contact") == true);
    });

    [Fact]
    public Task Sans_eleve_selectionne_aucun_eleve_n_est_invente() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync(avecContexte: false)).Vm;

        Assert.Equal("Aucun élève sélectionné — ouvrez la carte scolaire depuis la fiche d'un élève ou le menu d'une ligne de la liste des élèves.",
            vm.ErreurChargement);
        Assert.Null(vm.Document);
        Assert.False(vm.AfficherCorps);
        Assert.False(vm.PeutExporter);
        Assert.Equal(["Élèves", "Carte scolaire"], vm.FilAriane.Select(m => m.Texte));
    });

    [Fact]
    public Task Sans_le_droit_d_etablir_une_carte_l_ecran_le_dit() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync()).Vm;

        Assert.Equal("Vous n'avez pas le droit d'établir une carte scolaire. Demandez à un administrateur de le faire.", vm.ErreurChargement);
        Assert.False(vm.PeutEtablir);
        Assert.False(vm.PeutExporter);
    }, CodesPermission.EleveModifier);

    [Fact]
    public Task Un_eleve_non_inscrit_n_a_pas_de_carte() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync(inscrit: false)).Vm;

        Assert.Equal($"{Nom} n'est inscrite dans aucune classe : sa carte ne peut pas être établie. Inscrivez d'abord l'élève.", vm.ErreurChargement);
        Assert.Null(vm.Document);
    });

    [Fact]
    public Task Une_lecture_echouee_donne_un_message_clair_jamais_technique() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync(echecLecture: new InvalidOperationException("SQLite Error 5: 'database is locked'."))).Vm;

        Assert.Equal("La carte de Aïchatou Mahamadou Ibrahim ne peut pas être affichée : ses informations n'ont pas pu être lues sur ce poste. Réessayez.",
            vm.ErreurChargement);
        Assert.DoesNotContain("SQLite", vm.ErreurChargement);
    });

    [Fact]
    public Task Une_date_de_naissance_manquante_refuse_la_carte_et_mene_a_la_fiche() => AvecSessionAsync(async () =>
    {
        var eleve = ConstructeurCarteScolaireTests.Aichatou() with { DateNaissance = null };
        var (vm, _, _, ligne) = await OuvrirAsync(eleve);
        string? route = null;
        vm.NavigationDemandee += (_, r) => route = r;

        Assert.True(vm.AfficherCorps);
        Assert.True(vm.AfficherRefus);
        Assert.False(vm.AfficherDocument);
        Assert.False(vm.PeutExporter);
        Assert.Equal($"La date de naissance de {Nom} manque : complétez sa fiche avant d'établir la carte.", vm.RefusCarte);
        Assert.False(vm.RefusVersParametres);

        vm.RetourFicheCommand.Execute(null);
        Assert.Equal("eleves-fiche", route);
        Assert.Same(ligne, ContexteFicheEleve.Prochain);
    });

    [Fact]
    public Task Des_mentions_officielles_absentes_menent_a_parametres_identite() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync(etablissement: ConstructeurCarteScolaireTests.Babari(intitule: null))).Vm;
        string? route = null;
        vm.NavigationDemandee += (_, r) => route = r;

        Assert.Equal("Les mentions officielles (État, ministère, direction régionale) ne sont pas renseignées : complétez-les dans Paramètres › Identité.",
            vm.RefusCarte);
        Assert.True(vm.RefusVersParametres);

        vm.OuvrirParametresCommand.Execute(null);
        Assert.Equal("parametres", route);
        Assert.Equal("general", ContexteParametres.OngletInitial);
    });

    [Fact]
    public Task Retour_a_la_fiche_rouvre_la_fiche_du_meme_eleve() => AvecSessionAsync(async () =>
    {
        var (vm, _, _, ligne) = await OuvrirAsync();
        string? route = null;
        vm.NavigationDemandee += (_, r) => route = r;

        vm.RetourFicheCommand.Execute(null);

        Assert.Equal("eleves-fiche", route);
        Assert.Same(ligne, ContexteFicheEleve.Prochain); // B3 : sans lui, la fiche s'ouvrait vide.
    });

    [Fact]
    public Task Taille_reelle_bascule_l_apercu() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync()).Vm;

        Assert.Equal("Taille réelle", vm.TexteTaille);
        vm.BasculerTailleReelleCommand.Execute(null);
        Assert.True(vm.TailleReelle);
        Assert.Equal("Aperçu agrandi", vm.TexteTaille);
    });

    // ---------------------------------------------------------------------------------------------------- Exporter, imprimer

    [Fact]
    public Task Le_premier_export_etablit_la_carte_sous_le_numero_de_l_apercu() => AvecSessionAsync(async () =>
    {
        var (vm, cartes, _, _) = await OuvrirAsync();

        var export = await vm.PreparerExportAsync(FormatExportBulletin.Pdf);

        Assert.NotNull(export);
        Assert.Equal(1, cartes.Emissions);
        Assert.Equal("N° CSB-0142-26-1", export.Document.Numero);
        Assert.Equal("carte-scolaire-mahamadou-ibrahim-aichatou-2026-2027.pdf", export.NomFichier);
        vm.ConfirmerExport(export.MessageConfirmation(export.NomFichier));
        Assert.Equal($"La carte de {Nom} est enregistrée : carte-scolaire-mahamadou-ibrahim-aichatou-2026-2027.pdf. La carte n° CSB-0142-26-1 "
                     + "est établie. Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.", vm.MessageConfirmation);
        Assert.Empty(cartes.Reimpressions);
        Assert.Equal("Carte n° CSB-0142-26-1, établie le 26 octobre 2026 par Moussa Garba.", vm.EtatCarte);
        Assert.Equal("Valable", Assert.Single(vm.Registre).Statut);
    });

    [Fact]
    public Task L_impression_dit_d_imprimer_a_100_pourcent() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync()).Vm;

        var export = await vm.PreparerExportAsync(FormatExportBulletin.Pdf);
        vm.ConfirmerExport(export!.MessageImpression());

        Assert.StartsWith($"La carte de {Nom} est ouverte dans votre lecteur PDF : imprimez à 100 %, sans « Ajuster à la page ».", vm.MessageConfirmation);
    });

    [Fact]
    public Task Une_sortie_suivante_est_une_reimpression_consignee_sous_le_meme_numero() => AvecSessionAsync(async () =>
    {
        var (vm, cartes, _, _) = await OuvrirAsync();
        await ExporterAsync(vm);

        var message = await ExporterAsync(vm, FormatExportBulletin.Image);

        Assert.Equal(1, cartes.Emissions);
        Assert.Equal($"La carte de {Nom} est enregistrée : carte-scolaire-mahamadou-ibrahim-aichatou-2026-2027.png.", message);
        for (var i = 0; i < 50 && cartes.Reimpressions.Count == 0; i++) await Task.Delay(10);
        Assert.Equal(cartes.Cartes[0].Id, Assert.Single(cartes.Reimpressions));
    });

    [Fact]
    public Task Une_carte_deja_valable_a_l_ouverture_est_reimprimee_sous_son_numero() => AvecSessionAsync(async () =>
    {
        var (vm, cartes, _, _) = await OuvrirAsync(registre: c => c.Ajouter(Annee.Id));

        Assert.Equal("N° CSB-0142-26-1", vm.Document!.Numero);
        await ExporterAsync(vm);

        Assert.Equal(1, cartes.Emissions);
        for (var i = 0; i < 50 && cartes.Reimpressions.Count == 0; i++) await Task.Delay(10);
        Assert.Single(cartes.Reimpressions);
    });

    [Fact]
    public Task Un_export_annule_puis_repris_n_est_pas_une_reimpression() => AvecSessionAsync(async () =>
    {
        var (vm, cartes, _, _) = await OuvrirAsync();
        Assert.NotNull(await vm.PreparerExportAsync(FormatExportBulletin.Pdf)); // Le sélecteur de fichier est refermé sans enregistrer.
        vm.SignalerAvancement(null);

        var message = await ExporterAsync(vm);

        Assert.Equal(1, cartes.Emissions);
        Assert.Contains("La carte n° CSB-0142-26-1 est établie.", message);
        Assert.Empty(cartes.Reimpressions);
    });

    [Fact]
    public Task Un_echec_d_ecriture_apres_l_etablissement_garde_le_numero() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync()).Vm;
        await vm.PreparerExportAsync(FormatExportBulletin.Pdf);

        vm.SignalerEchecExport("Ce dossier est protégé en écriture : choisissez un autre emplacement (Documents, Bureau…) et réessayez.");

        Assert.Equal("Ce dossier est protégé en écriture : choisissez un autre emplacement (Documents, Bureau…) et réessayez. "
                     + "La carte n° CSB-0142-26-1 est établie : elle gardera ce numéro à votre prochain essai.", vm.MessageErreur);
        Assert.Null(vm.MessageConfirmation);
    });

    [Fact]
    public Task Un_etablissement_refuse_n_exporte_rien_et_le_dit() => AvecSessionAsync(async () =>
    {
        var (vm, cartes, _, _) = await OuvrirAsync();
        cartes.EchecEmission = new InvalidOperationException("SQLite Error 19: 'UNIQUE constraint failed'.");

        var export = await vm.PreparerExportAsync(FormatExportBulletin.Pdf);

        Assert.Null(export);
        Assert.Equal($"La carte de {Nom} n'a pas pu être établie. Une erreur inattendue est survenue. Vos données locales restent en sécurité — "
                     + "réessayez dans quelques instants.", vm.MessageErreur);
        Assert.False(vm.EstOperationEnCours);
    });

    // ---------------------------------------------------------------------------------------------------- Remplacer, déclarer perdue

    [Fact]
    public Task Remplacer_sans_motif_est_refuse_sans_rien_ecrire() => AvecSessionAsync(async () =>
    {
        var (vm, cartes, _, _) = await OuvrirAsync(registre: c => c.Ajouter(Annee.Id));
        vm.DemanderRemplacementCommand.Execute(null);
        vm.Motif = "   ";

        await vm.ConfirmerSaisieCommand.ExecuteAsync(null);

        Assert.Equal("Indiquez le motif du remplacement.", vm.ErreurSaisie);
        Assert.True(vm.EstSaisieOuverte);
        Assert.Single(cartes.Cartes);
    });

    [Fact]
    public Task Remplacer_etablit_la_carte_suivante_et_le_dit() => AvecSessionAsync(async () =>
    {
        var (vm, cartes, _, _) = await OuvrirAsync(registre: c => c.Ajouter(Annee.Id));
        vm.DemanderRemplacementCommand.Execute(null);
        Assert.Equal("Remplacer la carte", vm.TitreSaisie);
        vm.Motif = "Carte abîmée";

        await vm.ConfirmerSaisieCommand.ExecuteAsync(null);

        var nouveauCode = cartes.Cartes.Single(c => c.Statut == StatutCarteScolaire.Valable).Code!;
        Assert.Equal($"Ancienne carte annulée. Nouveau code : {CodeVerificationCarte.Afficher(nouveauCode)}. "
                     + "Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.", vm.MessageConfirmation);
        Assert.False(vm.EstSaisieOuverte);
        Assert.Equal("N° CSB-0142-26-2", vm.Document!.Numero);
        Assert.Equal(["Valable", "Remplacée"], vm.Registre.Select(r => r.Statut));
        Assert.Equal("Remplacée le 27 octobre 2026 : Carte abîmée", vm.Registre[1].FinValidite);

        // La nouvelle carte n'est pas encore sortie : son premier export n'est pas une réimpression.
        Assert.Contains("La carte n° CSB-0142-26-2 est établie.", await ExporterAsync(vm));
        Assert.Empty(cartes.Reimpressions);
    });

    [Fact]
    public Task Declarer_perdue_met_fin_a_la_carte_et_annonce_la_suivante() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync(registre: c => c.Ajouter(Annee.Id))).Vm;
        vm.DemanderPerteCommand.Execute(null);
        Assert.Equal("Circonstances (facultatif)", vm.EtiquetteMotif);

        await vm.ConfirmerSaisieCommand.ExecuteAsync(null);

        Assert.Equal("La carte n° CSB-0142-26-1 est déclarée perdue : elle n'est plus valable. La suivante sera établie à son premier export "
                     + "ou à sa première impression. Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.", vm.MessageConfirmation);
        Assert.False(vm.ACarteValable);
        Assert.False(vm.AfficherRemplacement);
        Assert.Equal("Pas encore établie : la carte n° CSB-0142-26-2 sera établie à son premier export ou à sa première impression.", vm.EtatCarte);
        Assert.Equal("Perdue", Assert.Single(vm.Registre).Statut);
    });

    /// <summary>§231 : avec la clé de l'école, le code de la carte suivante est déjà connu ; la carte de l'écran le porte déjà.</summary>
    [Fact]
    public Task Declarer_perdue_annonce_le_nouveau_code() => AvecSessionAsync(async () =>
    {
        const string cle = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";
        var eleve = ConstructeurCarteScolaireTests.Aichatou();
        var vm = (await OuvrirAsync(eleve, etablissement: ConstructeurCarteScolaireTests.Babari() with { CleVerificationCarte = cle, CodeEcoleCarte = "B7Q4" },
            registre: c => c.Ajouter(Annee.Id))).Vm;
        vm.DemanderPerteCommand.Execute(null);

        await vm.ConfirmerSaisieCommand.ExecuteAsync(null);

        var code = CodeVerificationCarte.Afficher(CodeVerificationCarte.CodeCarte(cle, eleve.Id, Annee.Id, 2));
        Assert.Equal($"Ancienne carte annulée. Nouveau code : {code}. La nouvelle carte sera établie à son premier export ou à sa première impression. "
                     + "Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.", vm.MessageConfirmation);
        Assert.Equal(code, vm.Document!.CodeVerification);
    });

    [Fact]
    public Task Sans_le_droit_de_remplacement_les_actions_sont_masquees() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync(registre: c => c.Ajouter(Annee.Id))).Vm;

        Assert.True(vm.ACarteValable);
        Assert.False(vm.AfficherRemplacement);
        Assert.False(vm.PeutRemplacer);
        vm.DemanderRemplacementCommand.Execute(null);
        Assert.False(vm.EstSaisieOuverte);
    }, CodesPermission.CarteScolaireEmettre);

    [Fact]
    public Task Sans_carte_valable_rien_n_est_a_remplacer() => AvecSessionAsync(async () =>
    {
        var vm = (await OuvrirAsync()).Vm;

        Assert.False(vm.AfficherRemplacement);
        vm.DemanderPerteCommand.Execute(null);
        Assert.False(vm.EstSaisieOuverte);
    });

    // ---------------------------------------------------------------------------------------------------- Vue, à toutes les largeurs

    /// <summary>La vue de l'écran, montrée dans une fenêtre de la largeur donnée avec le ViewModel de l'élève (l'écran crée d'abord le sien,
    /// sans élève : il est remplacé).</summary>
    private static async Task<(Window Fenetre, CarteScolaireView Vue, CarteScolaireViewModel Vm)> MontrerAsync(double largeur)
    {
        var vue = new CarteScolaireView();
        var vm = (await OuvrirAsync(registre: c => c.Ajouter(Annee.Id))).Vm;
        vue.DataContext = vm;
        var fenetre = new Window { Width = largeur, Height = 900, Content = vue };
        fenetre.Show();
        Dispatcher.UIThread.RunJobs();
        fenetre.UpdateLayout();
        return (fenetre, vue, vm);
    }

    /// <summary>L'aperçu garde toujours les proportions de la carte (85,6 × 54 mm), sans jamais déborder de sa zone.</summary>
    private static Viewbox VerifierApercu(CarteScolaireView vue)
    {
        var apercu = vue.FindControl<Viewbox>("Apercu")!;
        var zone = vue.FindControl<Border>("ZoneApercu")!;
        Assert.True(apercu.IsVisible);
        Assert.InRange(apercu.Bounds.Width / apercu.Bounds.Height, 323.53 / 204.09 - 0.01, 323.53 / 204.09 + 0.01);
        Assert.True(apercu.Bounds.Width <= zone.Bounds.Width + 0.5, $"Aperçu plus large que sa zone : {apercu.Bounds.Width} > {zone.Bounds.Width}.");
        return apercu;
    }

    [AvaloniaFact]
    public Task A_1366_px_l_apercu_est_a_gauche_et_le_panneau_a_droite() => AvecSessionAsync(async () =>
    {
        var (fenetre, vue, vm) = await MontrerAsync(1366);
        var zone = vue.FindControl<Border>("ZoneApercu")!;
        var panneau = vue.FindControl<Border>("Panneau")!;

        Assert.Equal(1, Grid.GetColumn(panneau));
        Assert.Equal(0, Grid.GetRow(zone));
        Assert.True(panneau.Bounds.X > zone.Bounds.Right, "Le panneau doit être à droite de l'aperçu.");
        Assert.Equal(380, panneau.Bounds.Width, 0.5);
        var apercu = VerifierApercu(vue);
        Assert.Equal(647, apercu.Bounds.Width, 0.5); // Agrandi jusqu'au double de la taille réelle.

        vm.BasculerTailleReelleCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        fenetre.UpdateLayout();
        Assert.Equal(323.53, VerifierApercu(vue).Bounds.Width, 0.5); // 85,6 mm à 96 ppp.
        fenetre.Close();
    });

    [AvaloniaFact]
    public Task A_900_px_le_panneau_passe_au_dessus_de_l_apercu() => AvecSessionAsync(async () =>
    {
        var (fenetre, vue, _) = await MontrerAsync(900);
        var zone = vue.FindControl<Border>("ZoneApercu")!;
        var panneau = vue.FindControl<Border>("Panneau")!;

        Assert.Equal(0, Grid.GetColumn(panneau));
        Assert.Equal(1, Grid.GetRow(zone));
        Assert.True(panneau.Bounds.Bottom <= zone.Bounds.Y, "Le panneau doit être au-dessus de l'aperçu.");
        Assert.Equal(zone.Bounds.Width, panneau.Bounds.Width, 0.5);
        VerifierApercu(vue);
        fenetre.Close();
    });

    [AvaloniaFact]
    public Task A_420_px_tout_tient_dans_la_largeur_de_l_ecran() => AvecSessionAsync(async () =>
    {
        var (fenetre, vue, _) = await MontrerAsync(420);
        var corps = vue.FindControl<Grid>("Corps")!;
        var panneau = vue.FindControl<Border>("Panneau")!;

        Assert.Equal(1, Grid.GetRow(vue.FindControl<Border>("ZoneApercu")!));
        Assert.True(corps.Bounds.Width <= 420, $"Le corps déborde : {corps.Bounds.Width} px.");
        Assert.True(panneau.Bounds.Right <= corps.Bounds.Width + 0.5);
        var barre = vue.FindControl<Grid>("BarreActions")!;
        var actions = barre.Children.OfType<WrapPanel>().Single();
        Assert.Contains("etroit", barre.Classes);
        Assert.Equal(1, Grid.GetRow(actions)); // « Exporter » et « Imprimer » passent sous « Retour à la fiche ».
        Assert.True(actions.Bounds.Right <= barre.Bounds.Width + 0.5, $"Actions hors de l'écran : {actions.Bounds.Right} > {barre.Bounds.Width}.");
        VerifierApercu(vue);
        fenetre.Close();
    });
}

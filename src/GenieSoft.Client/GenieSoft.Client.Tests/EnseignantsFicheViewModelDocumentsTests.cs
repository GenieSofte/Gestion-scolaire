using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;
using static GenieSoft.Client.Tests.FicheEnseignantFabrique;

namespace GenieSoft.Client.Tests;

/// <summary>Dépôt et téléchargement des documents d'un enseignant (RAPPORT.md §108) : seul service resté en ligne. Droit, remplacement confirmé, contrôle du fichier avant tout envoi, messages de
/// succès et d'échec par option, jamais un texte technique, et jamais de plantage (c'était possible : « async void » sans try/catch, taille contrôlée après lecture complète).</summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsFicheViewModelDocumentsTests
{
    private static readonly string[] DroitsDeposer = [CodesPermission.DocumentEnseignantCreer];
    private static readonly string[] DroitsConsulter = [CodesPermission.DocumentEnseignantConsulter];

    private static void FermerModalesRestantes()
    {
        if (ServiceModal.Instance.ModalActif is ConfirmationViewModel confirmation) confirmation.AnnulerCommand.Execute(null);
    }

    private static DocumentCarte Carte(EnseignantsFicheViewModel vm, string code) => vm.Documents.Donnees!.Cartes.Single(c => c.Code == code);

    // ----- Préparer le dépôt -----

    [Fact]
    public async Task Sans_le_droit_de_deposer_rien_n_est_propose_et_le_refus_est_explique()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();

            Assert.False(await vm.PreparerDepotAsync(Carte(vm, "diplome")));
            Assert.Equal("Vous n'avez pas le droit de déposer un document pour un enseignant. Demandez à un administrateur de le faire.", vm.MessageEchec);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Deposer_un_document_manquant_ne_demande_aucune_confirmation()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(permissions: DroitsDeposer);

            Assert.True(await vm.PreparerDepotAsync(Carte(vm, "diplome")));
            Assert.Null(ServiceModal.Instance.ModalActif);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Remplacer_un_document_demande_confirmation_car_l_ancien_est_detruit()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(
                permissions: DroitsDeposer,
                preparerDocuments: d => d.Documents.Add(new DocumentEnseignantApiDto(Guid.NewGuid(), "diplome", "ancien.pdf", "application/pdf", 100, DateTime.UtcNow)));

            var tache = vm.PreparerDepotAsync(Carte(vm, "diplome"));
            var confirmation = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            Assert.Equal("Remplacer le document « Diplôme » ?", confirmation.Titre);
            Assert.Equal("Le fichier actuel « ancien.pdf » sera remplacé par le nouveau et ne pourra pas être récupéré.", confirmation.Message);
            Assert.True(confirmation.EstDestructif);

            await confirmation.ConfirmerCommand.ExecuteAsync(null);
            Assert.True(await tache);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Annuler_le_remplacement_n_ouvre_pas_le_selecteur()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(
                permissions: DroitsDeposer,
                preparerDocuments: d => d.Documents.Add(new DocumentEnseignantApiDto(Guid.NewGuid(), "diplome", "ancien.pdf", "application/pdf", 100, DateTime.UtcNow)));

            var tache = vm.PreparerDepotAsync(Carte(vm, "diplome"));
            Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif).AnnulerCommand.Execute(null);

            Assert.False(await tache);
            Assert.Null(vm.MessageEchec);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    // ----- Contrôle avant lecture -----

    [Fact]
    public async Task Un_fichier_d_un_mauvais_format_ou_trop_lourd_est_refuse_avant_d_etre_lu()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(permissions: DroitsDeposer);

            Assert.False(vm.AutoriserLectureFichier("installer.exe", 1000));
            Assert.Equal("Seuls les fichiers PDF, JPG ou PNG sont acceptés.", vm.MessageEchec);

            Assert.False(vm.AutoriserLectureFichier("scan.pdf", 12L * 1024 * 1024));
            Assert.Equal("Le fichier « scan.pdf » (12 Mo) dépasse la taille maximale autorisée (10 Mo).", vm.MessageEchec);

            Assert.True(vm.AutoriserLectureFichier("scan.pdf", 1000));
            Assert.Empty(documents.Depots);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_fichier_illisible_sur_le_disque_a_son_message()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(permissions: DroitsDeposer);

            vm.SignalerFichierIllisible(@"C:\Users\moi\diplome.pdf");

            Assert.Equal(
                "Le fichier « diplome.pdf » n'a pas pu être lu. Vérifiez qu'il existe toujours et qu'il n'est pas ouvert dans un autre programme, puis réessayez.",
                vm.MessageEchec);
        }
        finally { Nettoyer(); }
    }

    // ----- Déposer -----

    [Fact]
    public async Task Un_depot_reussi_envoie_le_type_verifie_relit_les_documents_et_leve_l_alerte()
    {
        try
        {
            var (vm, _, _, documents, identite) = await CreerAsync(permissions: DroitsDeposer);
            Assert.Contains(vm.Alertes.Donnees!, a => a.Titre == "Diplôme non déposé");

            await vm.DeposerDocumentAsync(Carte(vm, "diplome"), @"C:\Users\moi\diplome-zm.pdf", Pdf(2048));

            var depot = Assert.Single(documents.Depots);
            Assert.Equal((identite.Id, "diplome", "diplome-zm.pdf", "application/pdf", 2048), depot);
            Assert.Equal("Le document « Diplôme » de Zeinabou Moussa a été enregistré (2 Ko).", vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);
            Assert.False(vm.EstEnCoursDepot);
            Assert.True(Carte(vm, "diplome").Fourni);
            Assert.Equal("1 sur 2 documents fournis", vm.Documents.Donnees!.Resume);
            Assert.DoesNotContain(vm.Alertes.Donnees!, a => a.Titre == "Diplôme non déposé");
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Le_type_de_contenu_envoye_vient_de_la_signature_du_fichier()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(permissions: DroitsDeposer);

            await vm.DeposerDocumentAsync(Carte(vm, "contrat_travail"), "contrat.PNG", Png());

            Assert.Equal("image/png", Assert.Single(documents.Depots).TypeContenu);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_contenu_qui_n_est_pas_un_document_n_est_jamais_envoye()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(permissions: DroitsDeposer);
            var executable = new byte[500];
            "MZ"u8.CopyTo(executable);

            await vm.DeposerDocumentAsync(Carte(vm, "diplome"), "diplome.pdf", executable);

            Assert.Empty(documents.Depots);
            Assert.Equal("Le contenu de « diplome.pdf » ne correspond pas à un fichier PDF, JPG ou PNG valide. Vérifiez le fichier choisi.", vm.MessageEchec);
            Assert.Null(vm.MessageConfirmation);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Sans_le_droit_un_depot_force_est_refuse_sans_rien_envoyer()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync();

            await vm.DeposerDocumentAsync(Carte(vm, "diplome"), "diplome.pdf", Pdf());

            Assert.Empty(documents.Depots);
            Assert.Equal("Vous n'avez pas le droit de déposer un document pour un enseignant. Demandez à un administrateur de le faire.", vm.MessageEchec);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Hors_connexion_le_depot_echoue_avec_un_message_clair_et_la_fiche_reste_utilisable()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(permissions: DroitsDeposer);
            documents.EchecDepot = new HttpRequestException("Connection refused (10.0.0.5:5001)");

            await vm.DeposerDocumentAsync(Carte(vm, "diplome"), "diplome.pdf", Pdf());

            Assert.Equal("Ce poste n'est pas connecté au serveur : le document n'a pas été envoyé. Réessayez quand la connexion sera rétablie.", vm.MessageEchec);
            Assert.DoesNotContain("10.0.0.5", vm.MessageEchec);
            Assert.Null(vm.MessageConfirmation);
            Assert.False(vm.EstEnCoursDepot);
            Assert.False(Carte(vm, "diplome").Fourni);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_refus_du_serveur_a_son_message_personnalise()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(permissions: DroitsDeposer);
            documents.EchecDepot = new AppelApiEchoueException("L'Api a répondu avec une erreur (413).", 413);

            await vm.DeposerDocumentAsync(Carte(vm, "diplome"), "diplome.pdf", Pdf());

            Assert.Equal("Le fichier dépasse la taille maximale autorisée (10 Mo).", vm.MessageEchec);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_second_depot_du_meme_type_remplace_le_premier()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(permissions: DroitsDeposer);

            await vm.DeposerDocumentAsync(Carte(vm, "diplome"), "premier.pdf", Pdf());
            await vm.DeposerDocumentAsync(Carte(vm, "diplome"), "second.pdf", Pdf());

            Assert.Equal(2, documents.Depots.Count);
            Assert.Equal("second.pdf", Carte(vm, "diplome").NomFichier);
            Assert.Equal("Remplacer", Carte(vm, "diplome").ActionLibelle);
        }
        finally { Nettoyer(); }
    }

    // ----- Télécharger -----

    [Fact]
    public async Task Telecharger_sans_le_droit_de_consultation_est_refuse_et_explique()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(
                preparerDocuments: d => d.Documents.Add(new DocumentEnseignantApiDto(Guid.NewGuid(), "contrat_travail", "contrat.pdf", "application/pdf", 100, DateTime.UtcNow)));

            Assert.False(vm.PeutTelechargerDocument);
            var contenu = await vm.TelechargerDocumentAsync(Carte(vm, "contrat_travail"));

            Assert.Null(contenu);
            Assert.Equal("Vous n'avez pas le droit de consulter les documents d'un enseignant. Demandez à un administrateur de le faire.", vm.MessageEchec);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Telecharger_rend_le_contenu_du_document_choisi()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(
                permissions: DroitsConsulter,
                preparerDocuments: d => d.Documents.Add(new DocumentEnseignantApiDto(Guid.NewGuid(), "diplome", "diplome.pdf", "application/pdf", 3, DateTime.UtcNow)));
            documents.Contenu = ("diplome.pdf", "application/pdf", [9, 8, 7]);

            var contenu = await vm.TelechargerDocumentAsync(Carte(vm, "diplome"));

            Assert.NotNull(contenu);
            Assert.Equal("diplome.pdf", contenu!.Value.NomFichier);
            Assert.Equal([9, 8, 7], contenu.Value.Contenu);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_document_manquant_n_a_rien_a_telecharger()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(permissions: DroitsConsulter);

            Assert.Null(await vm.TelechargerDocumentAsync(Carte(vm, "diplome")));
            Assert.Null(vm.MessageEchec);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_document_disparu_du_serveur_ou_un_serveur_injoignable_ont_chacun_leur_message()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(
                permissions: DroitsConsulter,
                preparerDocuments: d => d.Documents.Add(new DocumentEnseignantApiDto(Guid.NewGuid(), "diplome", "diplome.pdf", "application/pdf", 3, DateTime.UtcNow)));

            documents.EchecTelechargement = new AppelApiEchoueException("L'Api a répondu avec une erreur (404).", 404);
            Assert.Null(await vm.TelechargerDocumentAsync(Carte(vm, "diplome")));
            Assert.Equal("Ce document n'existe plus sur le serveur.", vm.MessageEchec);

            documents.EchecTelechargement = new HttpRequestException("timeout");
            Assert.Null(await vm.TelechargerDocumentAsync(Carte(vm, "diplome")));
            Assert.Equal("Ce poste n'est pas connecté au serveur : le document n'a pas pu être téléchargé. Réessayez quand la connexion sera rétablie.", vm.MessageEchec);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task L_enregistrement_du_fichier_telecharge_annonce_son_succes_ou_son_echec()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();

            vm.SignalerResultatEnregistrement(true, "diplome.pdf");
            Assert.Equal("Le document « diplome.pdf » a été enregistré sur ce poste.", vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);

            vm.SignalerResultatEnregistrement(false, "diplome.pdf");
            Assert.Equal("Le fichier n'a pas pu être écrit à cet emplacement. Choisissez un autre dossier, puis réessayez.", vm.MessageEchec);
            Assert.Null(vm.MessageConfirmation);
        }
        finally { Nettoyer(); }
    }
}

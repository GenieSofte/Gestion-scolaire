using System;
using System.Net.Http;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;
using static GenieSoft.Client.Tests.FicheEnseignantFabrique;

namespace GenieSoft.Client.Tests;

/// <summary>Contrôles d'un document d'enseignant avant dépôt et traduction des échecs en messages compréhensibles (RAPPORT.md §108) : sans écran ni réseau.</summary>
public class ValidationDocumentEnseignantTests
{
    // ----- Avant lecture -----

    [Theory]
    [InlineData("diplome.exe")]
    [InlineData("diplome.docx")]
    [InlineData("diplome")]
    [InlineData("script.ps1")]
    public void Seuls_les_pdf_jpg_et_png_sont_acceptes(string nom) =>
        Assert.Equal("Seuls les fichiers PDF, JPG ou PNG sont acceptés.", ValidationDocumentEnseignant.ValiderAvantLecture(nom, 1000));

    [Theory]
    [InlineData("diplome.pdf")]
    [InlineData("DIPLOME.PDF")]
    [InlineData("photo.JPG")]
    [InlineData("photo.jpeg")]
    [InlineData("scan.png")]
    public void Les_extensions_autorisees_passent_sans_tenir_compte_de_la_casse(string nom) =>
        Assert.Null(ValidationDocumentEnseignant.ValiderAvantLecture(nom, 1000));

    [Fact]
    public void Un_fichier_vide_est_refuse_avec_son_nom()
    {
        Assert.Equal("Le fichier « diplome.pdf » est vide.", ValidationDocumentEnseignant.ValiderAvantLecture("diplome.pdf", 0));
    }

    [Fact]
    public void Un_fichier_trop_lourd_est_refuse_avant_toute_lecture_avec_sa_taille()
    {
        var limite = ValidationDocumentEnseignant.TailleMaxOctets;

        Assert.Null(ValidationDocumentEnseignant.ValiderAvantLecture("diplome.pdf", limite));
        Assert.Equal(
            "Le fichier « diplome.pdf » (10 Mo) dépasse la taille maximale autorisée (10 Mo).",
            ValidationDocumentEnseignant.ValiderAvantLecture("diplome.pdf", limite + 1L));
        Assert.Equal(
            "Le fichier « gros.pdf » (12,5 Mo) dépasse la taille maximale autorisée (10 Mo).",
            ValidationDocumentEnseignant.ValiderAvantLecture("gros.pdf", 13_107_200));
    }

    // ----- Signature -----

    [Fact]
    public void Le_type_de_contenu_vient_de_la_signature_du_fichier_pas_de_son_nom()
    {
        Assert.Equal("application/pdf", ValidationDocumentEnseignant.DetecterFormat(Pdf()));
        Assert.Equal("image/png", ValidationDocumentEnseignant.DetecterFormat(Png()));
        Assert.Equal("image/jpeg", ValidationDocumentEnseignant.DetecterFormat([0xFF, 0xD8, 0xFF, 0xE0, 0x00]));
        Assert.Null(ValidationDocumentEnseignant.DetecterFormat("MZ\u0090\u0000"u8.ToArray()));
        Assert.Null(ValidationDocumentEnseignant.DetecterFormat([]));
    }

    [Fact]
    public void Un_executable_renomme_en_pdf_est_refuse()
    {
        var executable = new byte[200];
        "MZ"u8.CopyTo(executable);

        var resultat = ValidationDocumentEnseignant.Valider("diplome.pdf", executable);

        Assert.False(resultat.EstValide);
        Assert.Equal("Le contenu de « diplome.pdf » ne correspond pas à un fichier PDF, JPG ou PNG valide. Vérifiez le fichier choisi.", resultat.Message);
        Assert.Null(resultat.TypeContenu);
    }

    [Fact]
    public void Une_image_deguisee_en_pdf_est_refusee_car_l_extension_ne_correspond_pas_au_contenu()
    {
        var resultat = ValidationDocumentEnseignant.Valider("diplome.pdf", Png());

        Assert.False(resultat.EstValide);
        Assert.Equal("L'extension de « diplome.pdf » ne correspond pas à son contenu. Choisissez le fichier d'origine.", resultat.Message);
    }

    [Fact]
    public void Un_vrai_pdf_est_accepte_avec_son_type_verifie_et_un_nom_nettoye()
    {
        var resultat = ValidationDocumentEnseignant.Valider(@"C:\Users\moi\Documents\diplome.pdf", Pdf());

        Assert.True(resultat.EstValide);
        Assert.Equal("application/pdf", resultat.TypeContenu);
        Assert.Equal("diplome.pdf", resultat.NomFichier);
        Assert.Null(resultat.Message);
    }

    [Theory]
    [InlineData("scan.jpg")]
    [InlineData("scan.jpeg")]
    public void Une_image_jpeg_est_acceptee_sous_ses_deux_extensions(string nom)
    {
        var resultat = ValidationDocumentEnseignant.Valider(nom, [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0]);

        Assert.True(resultat.EstValide);
        Assert.Equal("image/jpeg", resultat.TypeContenu);
    }

    // ----- Nom de fichier -----

    [Fact]
    public void Le_nom_perd_son_dossier_ses_caracteres_de_controle_et_est_borne_a_255_caracteres()
    {
        Assert.Equal("diplome.pdf", ValidationDocumentEnseignant.NettoyerNom("../../etc/diplome.pdf"));
        Assert.Equal("diplome.pdf", ValidationDocumentEnseignant.NettoyerNom(@"..\..\diplome.pdf"));
        Assert.Equal("diplome.pdf", ValidationDocumentEnseignant.NettoyerNom("dip\u0000lo\u0007me.pdf"));

        var long255 = ValidationDocumentEnseignant.NettoyerNom(new string('a', 400) + ".pdf");
        Assert.Equal(ValidationDocumentEnseignant.LongueurNomMax, long255.Length);
        Assert.EndsWith(".pdf", long255);
    }

    [Theory]
    [InlineData(512L, "512 o")]
    [InlineData(2048L, "2 Ko")]
    [InlineData(1_572_864L, "1,5 Mo")]
    public void La_taille_se_lit_en_francais(long octets, string attendu) => Assert.Equal(attendu, ValidationDocumentEnseignant.FormaterTaille(octets));

    // ----- Messages d'échec -----

    [Fact]
    public void Hors_connexion_le_message_le_dit_et_ne_parle_pas_de_donnees_locales()
    {
        var depot = ValidationDocumentEnseignant.MessageEchec(new HttpRequestException("Connection refused 10.0.0.5:5001"), ActionDocument.Deposer);
        var lecture = ValidationDocumentEnseignant.MessageEchec(new TaskCanceledException(), ActionDocument.Telecharger);

        Assert.Equal("Ce poste n'est pas connecté au serveur : le document n'a pas été envoyé. Réessayez quand la connexion sera rétablie.", depot);
        Assert.Equal("Ce poste n'est pas connecté au serveur : le document n'a pas pu être téléchargé. Réessayez quand la connexion sera rétablie.", lecture);
        Assert.DoesNotContain("10.0.0.5", depot);
        Assert.DoesNotContain("locales", depot);
    }

    [Theory]
    [InlineData(401, ActionDocument.Deposer, "Votre session a expiré. Reconnectez-vous, puis réessayez.")]
    [InlineData(403, ActionDocument.Deposer, "Vous n'avez pas le droit de déposer un document pour cet enseignant. Demandez à un administrateur de le faire.")]
    [InlineData(403, ActionDocument.Telecharger, "Vous n'avez pas le droit de consulter ce document. Demandez à un administrateur de le faire.")]
    [InlineData(404, ActionDocument.Telecharger, "Ce document n'existe plus sur le serveur.")]
    [InlineData(413, ActionDocument.Deposer, "Le fichier dépasse la taille maximale autorisée (10 Mo).")]
    [InlineData(500, ActionDocument.Deposer, "Le serveur n'a pas pu enregistrer le document pour l'instant. Réessayez dans un instant.")]
    [InlineData(503, ActionDocument.Telecharger, "Le serveur n'a pas pu fournir le document pour l'instant. Réessayez dans un instant.")]
    public void Chaque_code_du_serveur_a_son_message_personnalise(int code, ActionDocument action, string attendu) =>
        Assert.Equal(attendu, ValidationDocumentEnseignant.MessageEchec(new AppelApiEchoueException("L'Api a répondu avec une erreur (" + code + ").", code), action));

    [Fact]
    public void Un_message_de_validation_ecrit_par_le_serveur_est_repris_mais_jamais_le_message_generique_de_l_Api()
    {
        var valide = new AppelApiEchoueException("Le type de document est obligatoire.", 400);
        var generique = new AppelApiEchoueException("L'Api a répondu avec une erreur (400).", 400);

        Assert.Equal("Le type de document est obligatoire.", ValidationDocumentEnseignant.MessageEchec(valide, ActionDocument.Deposer));
        Assert.Equal("Le document n'a pas été accepté par le serveur.", ValidationDocumentEnseignant.MessageEchec(generique, ActionDocument.Deposer));
    }

    [Fact]
    public void Toute_autre_exception_donne_un_message_sans_aucun_detail_technique()
    {
        var message = ValidationDocumentEnseignant.MessageEchec(new InvalidOperationException("NullReference at Foo.Bar() line 42"), ActionDocument.Deposer);

        Assert.Equal("Le document n'a pas pu être envoyé. Aucune modification n'a été enregistrée. Réessayez.", message);
        Assert.DoesNotContain("NullReference", message);
    }
}

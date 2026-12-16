using System;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>La carte d'identité scolaire d'un élève (RAPPORT.md §127.6-A et G, lot 2) : ce qu'écrit le constructeur d'après l'élève, sa classe, l'année
/// et l'établissement — exactement les deux cartes de la maquette (enseignement général : « Classe » ; professionnel : « Section »), les accords, les
/// lignes vides retirées, la disposition des valeurs côte à côte, le nom long réduit puis refusé.</summary>
public class ConstructeurCarteScolaireTests
{
    private static readonly Guid IdAnnee = Guid.NewGuid();

    internal static EtablissementApiDto Babari(
        string? intitule = "République du Niger", string? ministereGeneral = "Ministère de l'Éducation nationale",
        string? ministerePro = "Ministère de l'Enseignement professionnel et technique", string? drapeau = "#E05206;#FFFFFF;#0DB02B",
        string? direction = "D.R.E.S / Tahoua", string? couleur = "vert", string? logo = null) => new(
        Guid.NewGuid(), "Complexe Scolaire Babari", SecteurApi.Prive, "Tahoua", "Tahoua", "96 69 22 36", null,
        logo, "Moussa Garba", "Directeur", null, 10m, 5, 60, true, true,
        NomPays: "Niger", CouleursDrapeau: drapeau, IntituleEtat: intitule, DeviseNationale: "Fraternité – Travail – Progrès",
        MinistereGeneral: ministereGeneral, MinistereProfessionnel: ministerePro, DirectionRegionale: direction, CouleurCarte: couleur);

    internal static EleveApiDto Aichatou(string nom = "Mahamadou Ibrahim", string prenom = "Aïchatou", string? sexe = "F",
        DateTime? naissance = null, string? lieu = "Tahoua", string matricule = "CSB-0142") => new(
        Guid.NewGuid(), matricule, prenom, nom, Guid.NewGuid(), true, sexe, naissance ?? new DateTime(2011, 3, 14), lieu);

    internal static ClasseApiDto Classe(string nom = "4e B", TypeEnseignementApi type = TypeEnseignementApi.General) => new(
        Guid.NewGuid(), nom, Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, type, null);

    internal static readonly AnneeScolaireApiDto Annee = new(IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));

    private static ResultatCarteScolaire Construire(
        EleveApiDto? eleve = null, ClasseApiDto? classe = null, EtablissementApiDto? etablissement = null,
        string numero = "CSB-0142 · 26 · 1") =>
        ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            eleve ?? Aichatou(), classe ?? Classe(), Annee, etablissement ?? Babari(), numero, null));

    internal static DocumentCarteScolaire Carte(
        EleveApiDto? eleve = null, ClasseApiDto? classe = null, EtablissementApiDto? etablissement = null,
        string numero = "CSB-0142 · 26 · 1")
    {
        var resultat = Construire(eleve, classe, etablissement, numero);
        Assert.Null(resultat.Refus);
        return resultat.Document!;
    }

    private static string Texte(TexteExposant t) => t.Avant + t.Nombre + t.Exposant + t.Apres;

    [Fact]
    public void La_carte_d_enseignement_general_reprend_la_premiere_carte_de_la_maquette()
    {
        var carte = Carte();

        Assert.Equal("#1F4D3A", carte.Accent);
        Assert.Null(carte.Logo);
        Assert.Equal("CSB", carte.Initiales);
        Assert.Equal("RÉPUBLIQUE DU NIGER", carte.IntituleEtat);
        Assert.Equal("Fraternité – Travail – Progrès", carte.Devise);
        Assert.Equal("Ministère de l'Éducation nationale", carte.Ministere);
        Assert.Equal("D.R.E.S / Tahoua", carte.DirectionRegionale);
        Assert.Equal("COMPLEXE SCOLAIRE BABARI", carte.NomEcole);
        Assert.Equal("Tahoua | Tél. 96 69 22 36", carte.Coordonnees);
        Assert.Equal("CARTE D'IDENTITÉ SCOLAIRE", carte.Titre);
        Assert.Equal("2026 – 2027", carte.AnneeScolaire);
        Assert.Equal("N° CSB-0142 · 26 · 1", carte.Numero);
        Assert.Equal("Le Directeur", carte.Fonction);
        Assert.Equal("Moussa Garba", carte.NomSignataire);
        Assert.Equal("Aïchatou MAHAMADOU IBRAHIM", carte.NomEleve);

        // §208 : les paires de la maquette ; jamais de téléphone du parent (§230).
        Assert.Equal(["Nom", "Prénom(s)", "Date de naissance", "Lieu de naissance", "Classe", "Matricule"],
            carte.Lignes.SelectMany(l => new[] { l.Premier, l.Second }).Where(c => c is not null).Select(c => c!.Etiquette));
        // « MAHAMADOU IBRAHIM » est trop large pour partager sa ligne : nom et prénoms prennent chacun la leur.
        Assert.Equal("MAHAMADOU IBRAHIM", Texte(carte.Lignes[0].Premier.Valeur));
        Assert.True(carte.Lignes[0].Premier.Gras);
        Assert.Null(carte.Lignes[0].Second);
        Assert.Equal("Aïchatou", Texte(carte.Lignes[1].Premier.Valeur));
        Assert.Equal("14/03/2011", Texte(carte.Lignes[2].Premier.Valeur));
        Assert.Equal("Tahoua", Texte(carte.Lignes[2].Second!.Valeur));
        Assert.Equal(new TexteExposant("", "4", "e", " B"), carte.Lignes[3].Premier.Valeur);
        Assert.Equal("CSB-0142", Texte(carte.Lignes[3].Second!.Valeur));
        Assert.Equal(4, carte.Lignes.Count);
        Assert.All(carte.Lignes.SelectMany(l => new[] { l.Premier, l.Second }).Where(c => c is not null),
            c => Assert.Equal(ConstructeurCarteScolaire.CorpsValeur, c!.Corps));
    }

    [Fact]
    public void La_carte_d_enseignement_professionnel_reprend_la_seconde_carte_de_la_maquette()
    {
        var lycee = Babari(couleur: "bleu-nuit", direction: "D.R.E.S / Maradi") with
        {
            Nom = "Lycée Technique Dan Kassawa", Ville = "Maradi", Telephone = "20 41 00 00", NomSignataire = "Aminou Sani",
            FonctionSignataire = "Proviseur",
        };
        var abdoulaye = Aichatou("Souley", "Abdoulaye Moctar", "M", new DateTime(2008, 11, 2), "Madarounfa", "LTD-0587");

        var carte = Carte(abdoulaye, Classe("BEP Électricité — 2e année", TypeEnseignementApi.Professionnel), lycee, "LTD-0587 · 26 · 1");

        Assert.Equal("#1D3557", carte.Accent);
        Assert.Equal("LTD", carte.Initiales);
        Assert.Equal("Ministère de l'Enseignement professionnel et technique", carte.Ministere);
        Assert.Equal("LYCÉE TECHNIQUE DAN KASSAWA", carte.NomEcole);
        Assert.Equal("Maradi | Tél. 20 41 00 00", carte.Coordonnees);
        Assert.Equal("Le Proviseur", carte.Fonction);
        // Nom et prénoms tiennent côte à côte, comme date et lieu.
        Assert.Equal("SOULEY", Texte(carte.Lignes[0].Premier.Valeur));
        Assert.Equal("Abdoulaye Moctar", Texte(carte.Lignes[0].Second!.Valeur));
        Assert.Equal("02/11/2008", Texte(carte.Lignes[1].Premier.Valeur));
        Assert.Equal("Madarounfa", Texte(carte.Lignes[1].Second!.Valeur));
        // La section est trop longue pour partager sa ligne : le matricule prend la suivante.
        Assert.Equal("Section", carte.Lignes[2].Premier.Etiquette);
        Assert.Equal("BEP Électricité — 2e année", Texte(carte.Lignes[2].Premier.Valeur));
        Assert.Null(carte.Lignes[2].Second);
        Assert.Equal("Matricule", carte.Lignes[3].Premier.Etiquette);
        Assert.Null(carte.Lignes[3].Second);
    }

    [Theory]
    [InlineData(2011, 3, 14, "14/03/2011")]
    [InlineData(2008, 11, 2, "02/11/2008")]
    [InlineData(2010, 1, 1, "01/01/2010")]
    public void La_date_de_naissance_s_ecrit_toujours_en_JJ_MM_AAAA(int annee, int mois, int jour, string attendue)
    {
        var carte = Carte(Aichatou() with { DateNaissance = new DateTime(annee, mois, jour) });

        Assert.Equal(attendue, Texte(carte.Lignes.SelectMany(l => new[] { l.Premier, l.Second }).Single(c => c?.Etiquette == "Date de naissance")!.Valeur));
    }

    [Theory]
    [InlineData("4e B", "", "4", "e", " B")]
    [InlineData("1re S", "", "1", "re", " S")]
    [InlineData("6ème A", "", "6", "ème", " A")]
    [InlineData("CM2", "CM2", "", "", "")]
    [InlineData("Terminale D", "Terminale D", "", "", "")]
    public void Le_numero_de_la_classe_porte_son_exposant(string classe, string avant, string nombre, string exposant, string apres)
    {
        var champ = Carte(classe: Classe(classe)).Lignes.SelectMany(l => new[] { l.Premier, l.Second }).Single(c => c?.Etiquette == "Classe")!;
        Assert.Equal(new TexteExposant(avant, nombre, exposant, apres), champ.Valeur);
    }

    [Fact]
    public void Une_donnee_absente_fait_disparaitre_sa_ligne()
    {
        var carte = Carte(Aichatou(lieu: null),
            etablissement: Babari(direction: null) with { Telephone = null, NomSignataire = null });

        // Sans lieu de naissance, la date reste seule sur sa ligne (pas de case vide).
        Assert.Equal("14/03/2011", Texte(carte.Lignes[2].Premier.Valeur));
        Assert.Null(carte.Lignes[2].Second);
        Assert.Equal(4, carte.Lignes.Count);
        Assert.Equal("Matricule", carte.Lignes[3].Second!.Etiquette);
        Assert.Null(carte.DirectionRegionale);
        Assert.Equal("Tahoua", carte.Coordonnees);
        Assert.Null(carte.NomSignataire);
    }

    [Fact]
    public void Un_prenom_saisi_en_majuscules_s_ecrit_en_minuscules_accentuees()
    {
        Assert.Equal("Aïchatou Marie-Claire", Texte(Carte(Aichatou(prenom: "AÏCHATOU MARIE-CLAIRE")).Lignes[1].Premier.Valeur));
    }

    [Fact]
    public void La_couleur_de_la_carte_suit_le_choix_de_l_ecole()
    {
        var carte = Carte(etablissement: Babari(drapeau: null, couleur: "bordeaux"));

        Assert.Equal("#7A1F35", carte.Accent);
    }

    [Fact]
    public void Le_ministere_suit_le_type_de_la_classe_puis_se_rabat_sur_l_autre()
    {
        Assert.Equal("Ministère de l'Éducation nationale",
            Carte(classe: Classe("BEP Électricité", TypeEnseignementApi.Professionnel), etablissement: Babari(ministerePro: null)).Ministere);
    }

    [Fact]
    public void Un_matricule_long_prend_sa_propre_ligne()
    {
        var carte = Carte(Aichatou(matricule: "NE-LSA-2026-0107"));

        Assert.Equal(["Classe", "Matricule"], carte.Lignes.TakeLast(2).Select(l => l.Premier.Etiquette));
        Assert.All(carte.Lignes.TakeLast(2), l => Assert.Null(l.Second));
    }

    /// <summary>2026-12-15 : un matricule « WZF-2026-0003 » ou un lieu « Guidan Roumdji » dépassent à peine leur case. Un peu réduits, ils restent à côté
    /// de la classe et de la date : 4 lignes au lieu de 6, et le bloc à côté de la photo n'est plus réduit (étiquettes à 3,2 pt avant).</summary>
    [Fact]
    public void Une_valeur_a_peine_trop_longue_reste_dans_sa_paire_un_peu_reduite()
    {
        var eleve = Aichatou(nom: "Abdourahamane Mahamadou", prenom: "Fatima Zahra", lieu: "Guidan Roumdji", matricule: "WZF-2026-0003");

        var carte = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(eleve, Classe(), Annee, Babari(), "WZF-2026-0003-26-1", null))
            .Document!;

        Assert.Equal(["Nom", "Prénom(s)", "Date de naissance", "Classe"], carte.Lignes.Select(l => l.Premier.Etiquette));
        Assert.Equal("Lieu de naissance", carte.Lignes[2].Second!.Etiquette);
        Assert.Equal("Matricule", carte.Lignes[3].Second!.Etiquette);
        Assert.All([carte.Lignes[2].Second!, carte.Lignes[3].Second!], c =>
            Assert.InRange(c.Corps, ConstructeurCarteScolaire.CorpsMinimalPaire, ConstructeurCarteScolaire.CorpsValeur - 0.01));
        Assert.All([carte.Lignes[2].Premier, carte.Lignes[3].Premier], c => Assert.Equal(ConstructeurCarteScolaire.CorpsValeur, c.Corps));
    }

    [Fact]
    public void Un_nom_long_est_reduit_puis_passe_sur_deux_lignes()
    {
        var reduit = Carte(Aichatou(nom: "Mahamadou Ibrahim Abdourahamane")).Lignes[0].Premier;
        var deuxLignes = Carte(Aichatou(nom: "Mahamadou Ibrahim Abdourahamane Ousmane Boubacar Hamidou")).Lignes[0].Premier;

        Assert.InRange(reduit.Corps, ConstructeurCarteScolaire.CorpsMinimal, ConstructeurCarteScolaire.CorpsValeur - 0.01);
        Assert.DoesNotContain('\n', Texte(reduit.Valeur));
        Assert.Contains('\n', Texte(deuxLignes.Valeur));
        Assert.Equal("MAHAMADOU IBRAHIM ABDOURAHAMANE OUSMANE BOUBACAR HAMIDOU", Texte(deuxLignes.Valeur).Replace('\n', ' '));
    }

    [Fact]
    public void Un_nom_qui_ne_tient_pas_meme_sur_deux_lignes_est_refuse_plutot_que_coupe()
    {
        var resultat = Construire(Aichatou(nom: string.Join(' ', Enumerable.Repeat("Abdourahamane", 8))));

        Assert.Null(resultat.Document);
        Assert.StartsWith("Le nom de Aïchatou ABDOURAHAMANE", resultat.Refus);
        Assert.EndsWith("est trop long pour tenir sur la carte, même en petits caractères : abrégez-le dans sa fiche.", resultat.Refus);
    }

    [Fact]
    public void Sans_date_de_naissance_la_carte_est_refusee_avec_la_marche_a_suivre()
    {
        var resultat = Construire(Aichatou() with { DateNaissance = null });

        Assert.Equal("La date de naissance de Aïchatou MAHAMADOU IBRAHIM manque : complétez sa fiche avant d'établir la carte.", resultat.Refus);
    }

    /// <summary>§231 : sans matricule, la carte s'établit ; son numéro est son code court, déjà imprimé sous le QR : ni « N° » sous la photo, ni
    /// ligne « Matricule ».</summary>
    [Fact]
    public void Sans_matricule_la_carte_s_etablit_et_son_numero_est_son_code()
    {
        var resultat = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(Aichatou(matricule: " "), Classe(), Annee,
            Babari() with { CodeEcoleCarte = "B7Q4" }, "K7M2QX9P", null, CodeCarte: "K7M2QX9P"));

        Assert.Null(resultat.Refus);
        var carte = resultat.Document!;
        Assert.Equal(string.Empty, carte.Numero);
        Assert.DoesNotContain(carte.Lignes, l => l.Premier.Etiquette == "Matricule" || l.Second?.Etiquette == "Matricule");
        Assert.Equal("K7M2-QX9P", carte.CodeVerification);
    }

    /// <summary>§231 : le QR porte le lien de la page de vérification, en mode alphanumérique : 29 × 29 modules (version 3, correction M), soit
    /// 37 modules de 12 px avec la marge blanche.</summary>
    [Fact]
    public void Avec_le_code_de_l_ecole_le_QR_porte_le_lien_de_verification()
    {
        var resultat = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(Aichatou(), Classe(), Annee,
            Babari() with { CodeEcoleCarte = "B7Q4", CleVerificationCarte = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f" },
            "CSB-0142-26-1", null, CodeCarte: "K7M2QX9P"));

        var carte = resultat.Document!;
        Assert.Equal("N° CSB-0142-26-1", carte.Numero);
        Assert.Equal("K7M2-QX9P", carte.CodeVerification);
        Assert.Equal(GenieSoft.Client.Utilitaires.QrCarteScolaire.DataUri("HTTPS://VERIFICATION.GENIESOFTE.COM/C/B7Q4/K7M2QX9P"), carte.Qr);
        using var image = SkiaSharp.SKBitmap.Decode(Convert.FromBase64String(carte.Qr!["data:image/png;base64,".Length..]));
        Assert.Equal(37 * 12, image.Width);
    }

    [Theory]
    [InlineData(null, "Ministère de l'Éducation nationale")]
    [InlineData("République du Niger", null)]
    public void Sans_mentions_officielles_la_carte_est_refusee(string? intitule, string? ministere)
    {
        var resultat = Construire(etablissement: Babari(intitule, ministere, null));

        Assert.Equal("Les mentions officielles (État, ministère, direction régionale) ne sont pas renseignées : "
                     + "complétez-les dans Paramètres › Identité.", resultat.Refus);
    }

    [Fact]
    public void Le_nom_de_fichier_suit_le_nom_de_l_eleve_et_l_annee()
    {
        Assert.Equal("carte-scolaire-mahamadou-ibrahim-aichatou-2026-2027.pdf", ConstructeurCarteScolaire.NomFichier(Carte(), "pdf"));
    }

    // ---------------------------------------------------------------------------------------------------- Signature et cachet (lot 4)

    private static readonly VisuelsCarte Visuels = new("data:image/png;base64,c2lnbmF0dXJl", "data:image/png;base64,Y2FjaGV0");

    [Fact]
    public void Avec_le_choix_numerique_la_carte_porte_la_signature_et_le_cachet()
    {
        var etablissement = Babari() with { SignatureNumeriqueCarte = true };

        var carte = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            Aichatou(), Classe(), Annee, etablissement, "CSB-0142 · 26 · 1", null, Visuels)).Document!;

        Assert.Equal(Visuels.Signature, carte.Signature);
        Assert.Equal(Visuels.Cachet, carte.Cachet);
        Assert.True(carte.AUneSignature);
        Assert.True(carte.AUnCachet);
    }

    [Fact]
    public void Avec_la_zone_vide_choisie_les_images_ne_sont_pas_posees()
    {
        var carte = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            Aichatou(), Classe(), Annee, Babari(), "CSB-0142 · 26 · 1", null, Visuels)).Document!;

        Assert.Null(carte.Signature);
        Assert.Null(carte.Cachet);
    }

    [Fact]
    public void Sans_image_deposee_la_zone_reste_vide_meme_avec_le_choix_numerique()
    {
        var etablissement = Babari() with { SignatureNumeriqueCarte = true };

        var carte = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            Aichatou(), Classe(), Annee, etablissement, "CSB-0142 · 26 · 1", null, new VisuelsCarte("data:image/png;base64,c2ln", null))).Document!;

        Assert.NotNull(carte.Signature);
        Assert.Null(carte.Cachet);
        Assert.False(carte.AUnCachet);
    }

    [Fact]
    public void Avec_la_cle_de_l_ecole_la_carte_porte_le_QR_et_le_code_de_controle()
    {
        const string cle = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";

        var carte = Carte(etablissement: Babari() with { CleVerificationCarte = cle });

        Assert.True(carte.AUnQr);
        Assert.StartsWith("data:image/png;base64,", carte.Qr);
        Assert.Equal(GenieSoft.Domain.Common.CodeVerificationCarte.Afficher(
            GenieSoft.Domain.Common.CodeVerificationCarte.Calculer(cle, "CSB-0142 · 26 · 1")), carte.CodeVerification);
    }

    [Fact]
    public void Sans_la_cle_de_l_ecole_la_zone_du_QR_reste_vide()
    {
        var carte = Carte(etablissement: Babari() with { CleVerificationCarte = null });

        Assert.False(carte.AUnQr);
        Assert.Null(carte.CodeVerification);
    }

    // ---------- Couleur libre et contraste (RAPPORT.md §208) ----------

    [Theory]
    [InlineData("#FFF59D")] // jaune très clair
    [InlineData("#FFFFFF")] // blanc
    [InlineData("#E0F7FA")]
    public void Une_couleur_tres_claire_garde_un_bandeau_lisible_et_des_petits_textes_fonces(string couleur)
    {
        Assert.Equal(ContrasteCarte.Encre, ContrasteCarte.TexteSur(couleur)); // texte foncé sur bandeau clair
        Assert.True(ContrasteCarte.Contraste(ContrasteCarte.TexteSur(couleur), couleur) >= 4.5);
        Assert.True(ContrasteCarte.Contraste(ContrasteCarte.Blanc, ContrasteCarte.AccentLisible(couleur)) >= 4.5);
        Assert.True(ContrasteCarte.EstAjuste(couleur));
    }

    [Theory]
    [InlineData("#000000")]
    [InlineData("#0B1A2E")]
    [InlineData("#1F4D3A")]
    public void Une_couleur_tres_foncee_prend_un_texte_blanc_et_reste_telle_quelle(string couleur)
    {
        Assert.Equal(ContrasteCarte.Blanc, ContrasteCarte.TexteSur(couleur));
        Assert.Equal(couleur, ContrasteCarte.AccentLisible(couleur));
        Assert.False(ContrasteCarte.EstAjuste(couleur));
    }

    [Fact]
    public void La_carte_utilise_la_couleur_libre_de_l_ecole_et_ses_couleurs_derivees()
    {
        Assert.Equal("#C0392B", TeintesCarteScolaire.Depuis("#c0392b").Couleur);
        Assert.Equal("Personnalisée", TeintesCarteScolaire.Depuis("c0392b").Libelle);
        Assert.Equal("#1F4D3A", TeintesCarteScolaire.Depuis("pas-une-couleur").Couleur); // inconnue : le vert
        Assert.Equal("#FFFFFF", ContrasteCarte.Secondaire("#FFFFFF"));
        Assert.Equal("#E4EAE7", ContrasteCarte.Secondaire("#1F4D3A"));
    }

    // ---------- Logo et en-tête (RAPPORT.md §208) ----------

    [Fact]
    public void Le_logo_est_toujours_en_haut_a_gauche_le_filigrane_s_ajoute_sur_choix_et_sans_logo_la_pastille_reste()
    {
        // §230 (2026-12-16) : « le logo qui s'affiche en haut à gauche, obligatoire ». LogoCarteEnTete vrai veut dire désormais « sans filigrane ».
        const string logo = "data:image/png;base64,iVBORw0KGgo=";
        var avecFiligrane = Carte(etablissement: Babari() with { LogoUrl = logo });
        var sansFiligrane = Carte(etablissement: Babari() with { LogoUrl = logo, LogoCarteEnTete = true });
        var sans = Carte();

        Assert.True(avecFiligrane.AUnLogoEnTete);
        Assert.True(avecFiligrane.AUnFiligrane);
        Assert.False(avecFiligrane.AUnePastille);
        Assert.True(sansFiligrane.AUnLogoEnTete);
        Assert.False(sansFiligrane.AUnFiligrane);
        Assert.False(sansFiligrane.AUnePastille);
        Assert.False(sans.AUnFiligrane);
        Assert.False(sans.AUnLogoEnTete);
        Assert.True(sans.AUnePastille); // jamais de case vide
    }

    [Fact]
    public void Un_en_tete_tres_long_est_reduit_sans_descendre_sous_le_minimum_lisible()
    {
        var long_ = Babari() with
        {
            Nom = "Complexe Scolaire Privé Bilingue Excellence et Réussite de Maradi",
            MinistereGeneral = "Ministère de l'Éducation Nationale, de l'Alphabétisation, de l'Enseignement Professionnel et de la Promotion des Langues Nationales",
        };

        var carte = Carte(etablissement: long_);
        var nominales = TaillesEnteteCarte.Nominales;

        Assert.True(carte.TaillesEntete.Ecole < nominales.Ecole);
        Assert.True(carte.TaillesEntete.Ecole >= nominales.Ecole * 0.8 - 0.01);
        Assert.True(carte.TaillesEntete.Ministere >= Math.Max(nominales.Ministere * 0.8, 4 * 96 / 72.0) - 0.01);
        Assert.Equal(nominales.Intitule, Carte().TaillesEntete.Intitule); // un en-tête court garde ses corps
    }
}

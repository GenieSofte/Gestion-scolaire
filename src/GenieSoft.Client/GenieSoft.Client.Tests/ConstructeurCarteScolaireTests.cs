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

    private static readonly AnneeScolaireApiDto Annee = new(IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));

    private static ResultatCarteScolaire Construire(
        EleveApiDto? eleve = null, ClasseApiDto? classe = null, EtablissementApiDto? etablissement = null,
        string numero = "CSB-0142 · 26 · 1", string? contact = "96 11 46 36") =>
        ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            eleve ?? Aichatou(), classe ?? Classe(), Annee, etablissement ?? Babari(), numero, contact, null));

    internal static DocumentCarteScolaire Carte(
        EleveApiDto? eleve = null, ClasseApiDto? classe = null, EtablissementApiDto? etablissement = null,
        string numero = "CSB-0142 · 26 · 1", string? contact = "96 11 46 36")
    {
        var resultat = Construire(eleve, classe, etablissement, numero, contact);
        Assert.Null(resultat.Refus);
        return resultat.Document!;
    }

    private static string Texte(TexteExposant t) => t.Avant + t.Nombre + t.Exposant + t.Apres;

    [Fact]
    public void La_carte_d_enseignement_general_reprend_la_premiere_carte_de_la_maquette()
    {
        var carte = Carte();

        Assert.Equal(["#E05206", "#FFFFFF", "#0DB02B"], carte.Drapeau);
        Assert.Equal("#1F4D3A", carte.Accent);
        Assert.Null(carte.Logo);
        Assert.Equal("CSB", carte.Initiales);
        Assert.Equal("RÉPUBLIQUE DU NIGER", carte.IntituleEtat);
        Assert.Equal("Fraternité – Travail – Progrès", carte.Devise);
        Assert.Equal("Ministère de l'Éducation nationale", carte.Ministere);
        Assert.Equal("D.R.E.S / Tahoua", carte.DirectionRegionale);
        Assert.Equal("COMPLEXE SCOLAIRE BABARI", carte.NomEcole);
        Assert.Equal("Tahoua  ·  Tél. 96 69 22 36", carte.Coordonnees);
        Assert.Equal("CARTE D'IDENTITÉ SCOLAIRE", carte.Titre);
        Assert.Equal("2026 – 2027", carte.AnneeScolaire);
        Assert.Equal("N° CSB-0142 · 26 · 1", carte.Numero);
        Assert.Equal("Le Directeur", carte.Fonction);
        Assert.Equal("Moussa Garba", carte.NomSignataire);
        Assert.Equal("Aïchatou MAHAMADOU IBRAHIM", carte.NomEleve);

        Assert.Equal(["Nom", "Prénoms", "Née le", "Classe", "Matricule", "Contact d'urgence"],
            carte.Lignes.SelectMany(l => new[] { l.Premier, l.Second }).Where(c => c is not null).Select(c => c!.Etiquette));
        Assert.Equal("MAHAMADOU IBRAHIM", Texte(carte.Lignes[0].Premier.Valeur));
        Assert.True(carte.Lignes[0].Premier.Gras);
        Assert.Equal("Aïchatou", Texte(carte.Lignes[1].Premier.Valeur));
        Assert.Equal("14 mars 2011 à Tahoua", Texte(carte.Lignes[2].Premier.Valeur));
        // « Classe » et « Matricule » tiennent côte à côte ; le contact d'urgence prend sa ligne.
        Assert.Equal(new TexteExposant("", "4", "e", " B"), carte.Lignes[3].Premier.Valeur);
        Assert.Equal("CSB-0142", Texte(carte.Lignes[3].Second!.Valeur));
        Assert.Equal("96 11 46 36", Texte(carte.Lignes[4].Premier.Valeur));
        Assert.Null(carte.Lignes[4].Second);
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

        var carte = Carte(abdoulaye, Classe("BEP Électricité — 2e année", TypeEnseignementApi.Professionnel), lycee, "LTD-0587 · 26 · 1",
            "96 22 18 40");

        Assert.Equal("#1D3557", carte.Accent);
        Assert.Equal("LTD", carte.Initiales);
        Assert.Equal("Ministère de l'Enseignement professionnel et technique", carte.Ministere);
        Assert.Equal("LYCÉE TECHNIQUE DAN KASSAWA", carte.NomEcole);
        Assert.Equal("Maradi  ·  Tél. 20 41 00 00", carte.Coordonnees);
        Assert.Equal("Le Proviseur", carte.Fonction);
        Assert.Equal("Né le", carte.Lignes[2].Premier.Etiquette);
        Assert.Equal("2 novembre 2008 à Madarounfa", Texte(carte.Lignes[2].Premier.Valeur));
        // Comme sur la maquette : la date de naissance s'arrête avant le cachet, au corps de 6,55 pt.
        Assert.Equal(6.55, carte.Lignes[2].Premier.Corps);
        // La section est trop longue pour partager sa ligne : le matricule et le contact se partagent la suivante.
        Assert.Equal("Section", carte.Lignes[3].Premier.Etiquette);
        Assert.Equal("BEP Électricité — 2e année", Texte(carte.Lignes[3].Premier.Valeur));
        Assert.Null(carte.Lignes[3].Second);
        Assert.Equal(("Matricule", "Contact d'urgence"), (carte.Lignes[4].Premier.Etiquette, carte.Lignes[4].Second!.Etiquette));
    }

    [Theory]
    [InlineData("F", "Née le")]
    [InlineData("M", "Né le")]
    [InlineData(null, "Né(e) le")]
    public void L_etiquette_de_naissance_s_accorde_au_sexe(string? sexe, string attendue)
    {
        Assert.Equal(attendue, Carte(Aichatou(sexe: sexe)).Lignes[2].Premier.Etiquette);
    }

    [Theory]
    [InlineData("4e B", "", "4", "e", " B")]
    [InlineData("1re S", "", "1", "re", " S")]
    [InlineData("6ème A", "", "6", "ème", " A")]
    [InlineData("CM2", "CM2", "", "", "")]
    [InlineData("Terminale D", "Terminale D", "", "", "")]
    public void Le_numero_de_la_classe_porte_son_exposant(string classe, string avant, string nombre, string exposant, string apres)
    {
        Assert.Equal(new TexteExposant(avant, nombre, exposant, apres), Carte(classe: Classe(classe)).Lignes[3].Premier.Valeur);
    }

    [Fact]
    public void Une_donnee_absente_fait_disparaitre_sa_ligne()
    {
        var carte = Carte(Aichatou(lieu: null), contact: null,
            etablissement: Babari(direction: null) with { Telephone = null, NomSignataire = null });

        Assert.Equal("14 mars 2011", Texte(carte.Lignes[2].Premier.Valeur));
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
    public void Sans_couleurs_du_pays_le_filet_prend_la_couleur_de_la_carte()
    {
        var carte = Carte(etablissement: Babari(drapeau: null, couleur: "bordeaux"));

        Assert.Equal(["#7A1F35"], carte.Drapeau);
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

        Assert.Equal(["Classe", "Matricule", "Contact d'urgence"], carte.Lignes.Skip(3).Select(l => l.Premier.Etiquette));
        Assert.All(carte.Lignes.Skip(3), l => Assert.Null(l.Second));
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

    [Fact]
    public void Sans_matricule_la_carte_est_refusee()
    {
        var resultat = Construire(Aichatou(matricule: " "));

        Assert.Equal("Aïchatou MAHAMADOU IBRAHIM n'a pas de matricule : attribuez-lui un matricule dans sa fiche avant d'établir sa carte.",
            resultat.Refus);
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
            Aichatou(), Classe(), Annee, etablissement, "CSB-0142 · 26 · 1", null, null, Visuels)).Document!;

        Assert.Equal(Visuels.Signature, carte.Signature);
        Assert.Equal(Visuels.Cachet, carte.Cachet);
        Assert.True(carte.AUneSignature);
        Assert.True(carte.AUnCachet);
    }

    [Fact]
    public void Avec_la_zone_vide_choisie_les_images_ne_sont_pas_posees()
    {
        var carte = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            Aichatou(), Classe(), Annee, Babari(), "CSB-0142 · 26 · 1", null, null, Visuels)).Document!;

        Assert.Null(carte.Signature);
        Assert.Null(carte.Cachet);
    }

    [Fact]
    public void Sans_image_deposee_la_zone_reste_vide_meme_avec_le_choix_numerique()
    {
        var etablissement = Babari() with { SignatureNumeriqueCarte = true };

        var carte = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            Aichatou(), Classe(), Annee, etablissement, "CSB-0142 · 26 · 1", null, null, new VisuelsCarte("data:image/png;base64,c2ln", null))).Document!;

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
}

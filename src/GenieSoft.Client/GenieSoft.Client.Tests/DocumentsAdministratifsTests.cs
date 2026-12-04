using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Le reçu de paiement et le certificat de scolarité comme documents (Points 14.5 et 14.4, RAPPORT.md §124) : ce qu'écrivent les constructeurs
/// d'après l'identité de l'établissement (plus aucun nom, aucune ville, aucun signataire écrit en dur), les noms de fichiers, les messages d'export et le
/// choix de l'inscription la plus récente.</summary>
public class DocumentsAdministratifsTests
{
    private static readonly Guid IdEleve = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();

    internal static EtablissementApiDto Etablissement(
        string? ville = "Niamey", string? signataire = "Amadou Sahel", string? fonction = "Directeur", string? logo = null) => new(
        Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Prive, ville, "Niamey", "+22790000000", "contact@sahel.ne",
        logo, signataire, fonction, "AGR-2020-14", 10m, 5, 60, true, true,
        IntituleEtat: "République du Niger", DeviseNationale: "Fraternité – Travail – Progrès",
        MinistereGeneral: "Ministère de l'Éducation Nationale", DirectionRegionale: "D.R.E.S / Niamey");

    internal static readonly EleveApiDto Aminata = new(
        IdEleve, "NE-0107", "Aminata", "Souleymane", Guid.NewGuid(), true, "F", new DateTime(2012, 3, 15), "Niamey");

    internal static readonly ClasseApiDto Classe = new(
        IdClasse, "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null);

    internal static readonly AnneeScolaireApiDto Annee = new(IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));

    private static RecuApiDto Recu(string? motif = "Frais de scolarité — Trimestre 1", bool annule = false) => new(
        Guid.NewGuid(), "REC-2026-000042", IdEleve, Guid.NewGuid(), 60000m, motif, new DateTime(2026, 9, 2), null, annule, null);

    private static readonly ModePaiementApiDto Airtel = new(Guid.NewGuid(), "AIRTEL", "Airtel Money", true, null);

    internal static DocumentRecu UnRecu(bool annule = false) => ConstructeurDocumentRecu.Construire(
        new EntreeDocumentRecu(Recu(annule: annule), Aminata, Classe, Airtel, 40000m, Annee, Etablissement()));

    internal static DocumentCertificat UnCertificat(EleveApiDto? eleve = null, EtablissementApiDto? etablissement = null) =>
        ConstructeurDocumentCertificat.Construire(new EntreeDocumentCertificat(
            eleve ?? Aminata, Classe, Annee, etablissement ?? Etablissement(), new DateTime(2026, 10, 23)));

    // =====================================================================================================
    // Reçu de paiement
    // =====================================================================================================

    [Fact]
    public void Le_recu_porte_l_identite_de_l_etablissement_et_les_donnees_du_paiement()
    {
        var recu = UnRecu();

        Assert.Equal("COMPLEXE SCOLAIRE LE SAHEL", recu.Entete.NomEcole);
        Assert.Equal("RÉPUBLIQUE DU NIGER", recu.Entete.LignePays);
        Assert.Equal("Niamey  ·  Tél. +22790000000  ·  contact@sahel.ne  ·  Agrément n° AGR-2020-14", recu.Entete.LigneDetails);
        Assert.Equal("2026-2027", recu.Entete.AnneeScolaire);
        Assert.Equal("REÇU DE PAIEMENT", recu.Titre);
        Assert.Equal("N° REC-2026-000042 · 2 septembre 2026", recu.SousTitre);
        Assert.Equal("REC-2026-000042", recu.NumeroRecu);
        Assert.Equal(new IdentiteDocumentRecu("Aminata Souleymane", "NE-0107", "3ème A", "Airtel Money"), recu.Identite);
        Assert.Equal("Frais de scolarité — Trimestre 1", recu.Motif);
        Assert.Equal("60 000 FCFA", recu.Montant);
        Assert.Equal("40 000 FCFA", recu.SoldeRestant);
        Assert.False(recu.Annule);
        Assert.Equal("Soixante mille francs CFA", recu.MontantEnLettres);
        Assert.Equal(new PiedDocumentBulletin("Fait à Niamey, le 02/09/2026", "Reçu n° REC-2026-000042", "Page 1 / 1"), recu.Pied);
    }

    [Fact]
    public void Le_recu_sort_en_deux_exemplaires_identiques_ecole_puis_parent()
    {
        var recu = UnRecu();

        Assert.Equal(["EXEMPLAIRE ÉCOLE", "EXEMPLAIRE PARENT"], recu.Exemplaires.Select(e => e.Libelle));
        Assert.All(recu.Exemplaires, e => Assert.Same(recu, e.Document));
        Assert.Equal("Le Comptable", DocumentRecu.Signataire);
    }

    [Theory]
    [InlineData(0, "zéro")]
    [InlineData(1, "un")]
    [InlineData(21, "vingt et un")]
    [InlineData(71, "soixante et onze")]
    [InlineData(80, "quatre-vingts")]
    [InlineData(81, "quatre-vingt-un")]
    [InlineData(99, "quatre-vingt-dix-neuf")]
    [InlineData(200, "deux cents")]
    [InlineData(201, "deux cent un")]
    [InlineData(1000, "mille")]
    [InlineData(80000, "quatre-vingt mille")]
    [InlineData(141500, "cent quarante et un mille cinq cents")]
    [InlineData(1000000, "un million")]
    [InlineData(2300000, "deux millions trois cent mille")]
    public void La_somme_est_ecrite_en_toutes_lettres(long montant, string attendu) =>
        Assert.Equal(attendu, ConstructeurDocumentRecu.NombreEnLettres(montant));

    [Fact]
    public void Le_logo_de_l_etablissement_est_repris_sur_le_recu()
    {
        const string logo = "data:image/png;base64,iVBORw0KGgo=";

        var recu = ConstructeurDocumentRecu.Construire(
            new EntreeDocumentRecu(Recu(), Aminata, Classe, Airtel, 0m, Annee, Etablissement(logo: logo)));

        Assert.Equal(logo, recu.Entete.Logo);
    }

    [Fact]
    public void Un_recu_sans_motif_dit_frais_de_scolarite_et_un_recu_annule_le_dit()
    {
        var sansMotif = ConstructeurDocumentRecu.Construire(
            new EntreeDocumentRecu(Recu(motif: "  "), Aminata, Classe, Airtel, 0m, Annee, Etablissement()));
        var annule = UnRecu(annule: true);

        Assert.Equal("Frais de scolarité", sansMotif.Motif);
        Assert.True(annule.Annule);
        Assert.EndsWith(" · ANNULÉ", annule.SousTitre);
    }

    [Fact]
    public void Sans_donnees_le_recu_met_des_tirets_et_les_valeurs_par_defaut()
    {
        var recu = ConstructeurDocumentRecu.Construire(new EntreeDocumentRecu(
            Recu(), null, null, null, 0m, null, Etablissement(ville: null, signataire: null, fonction: null)));

        Assert.Equal("—", recu.Entete.AnneeScolaire);
        Assert.Equal(new IdentiteDocumentRecu("—", "—", "—", "—"), recu.Identite);
        Assert.Equal("Fait le 02/09/2026", recu.Pied.FaitA);
        Assert.Equal("0 FCFA", recu.SoldeRestant);
    }

    [Theory]
    [InlineData(0, "0 FCFA")]
    [InlineData(500, "500 FCFA")]
    [InlineData(60000, "60 000 FCFA")]
    [InlineData(1500000, "1 500 000 FCFA")]
    public void Les_montants_ont_un_espace_comme_separateur_de_milliers(int montant, string attendu) =>
        Assert.Equal(attendu, ConstructeurDocumentRecu.FormaterFcfa(montant));

    [Fact]
    public void Le_fichier_du_recu_est_nomme_sans_accent_ni_espace()
    {
        var recu = UnRecu();

        Assert.Equal("recu-rec-2026-000042-aminata-souleymane.pdf", ConstructeurDocumentRecu.NomFichier(recu, "pdf"));
        Assert.Equal("recu-rec-2026-000042-aminata-souleymane.docx", ConstructeurDocumentRecu.NomFichier(recu, "docx"));
    }

    // =====================================================================================================
    // Certificat de scolarité
    // =====================================================================================================

    private static IEnumerable<string> Textes(DocumentCertificat certificat) => certificat.Paragraphes.Select(p => p.Texte);

    [Fact]
    public void Le_certificat_est_ecrit_d_apres_l_eleve_la_classe_l_annee_et_l_etablissement()
    {
        var certificat = UnCertificat();

        Assert.Equal(
            [
                "Je soussigné(e), Amadou Sahel, Directeur de Complexe Scolaire Le Sahel, certifie que :",
                "SOULEYMANE Aminata, matricule NE-0107,",
                "née le 15 mars 2012 à Niamey,",
                "est régulièrement inscrite dans notre établissement, en classe de 3ème A, au titre de l'année scolaire 2026-2027.",
                "En foi de quoi, le présent certificat lui est délivré pour servir et valoir ce que de droit.",
                "Fait à Niamey, le 23 octobre 2026.",
            ],
            Textes(certificat));
        Assert.Equal("CERTIFICAT DE SCOLARITÉ", certificat.Titre);
        Assert.Equal("Année scolaire 2026-2027", certificat.SousTitre);
        Assert.True(certificat.AUnSousTitre);
        Assert.Equal("SOULEYMANE Aminata", certificat.NomEleve);
        Assert.Equal("Directeur", certificat.Fonction);
        Assert.Equal("Amadou Sahel", certificat.Nom);
        Assert.Equal("COMPLEXE SCOLAIRE LE SAHEL", certificat.Entete.NomEcole);
        Assert.Equal(new PiedDocumentBulletin("Complexe Scolaire Le Sahel", string.Empty, "Page 1 / 1"), certificat.Pied);
    }

    [Fact]
    public void Les_noms_propres_du_certificat_sont_en_gras()
    {
        var certificat = UnCertificat();

        var gras = certificat.Paragraphes.SelectMany(p => p.Segments).Where(s => s.Gras).Select(s => s.Texte).ToList();

        Assert.Equal(
            ["Amadou Sahel", "Complexe Scolaire Le Sahel", "SOULEYMANE Aminata", "NE-0107", "15 mars 2012", "Niamey", "3ème A", "2026-2027"],
            gras);
    }

    [Theory]
    [InlineData("F", "née le", "est régulièrement inscrite")]
    [InlineData("M", "né le", "est régulièrement inscrit dans")]
    [InlineData(null, "né(e) le", "est régulièrement inscrit(e)")]
    public void Les_accords_suivent_le_sexe_de_l_eleve(string? sexe, string naissance, string inscription)
    {
        var certificat = UnCertificat(Aminata with { Sexe = sexe });

        Assert.Contains(Textes(certificat), t => t.StartsWith(naissance, StringComparison.Ordinal));
        Assert.Contains(Textes(certificat), t => t.StartsWith(inscription, StringComparison.Ordinal));
    }

    [Fact]
    public void Sans_nom_de_signataire_c_est_la_fonction_qui_certifie()
    {
        var directeur = UnCertificat(etablissement: Etablissement(signataire: null, fonction: "Directeur"));
        var directrice = UnCertificat(etablissement: Etablissement(signataire: null, fonction: "La Directrice"));
        var defaut = UnCertificat(etablissement: Etablissement(signataire: null, fonction: null));

        Assert.Equal("Le Directeur de Complexe Scolaire Le Sahel certifie que :", Textes(directeur).First());
        Assert.Equal("La Directrice de Complexe Scolaire Le Sahel certifie que :", Textes(directrice).First());
        Assert.Equal("Le Chef d'établissement de Complexe Scolaire Le Sahel certifie que :", Textes(defaut).First());
        Assert.Equal(string.Empty, defaut.Nom);
        Assert.Equal("Le Chef d'établissement", defaut.Fonction);
    }

    [Fact]
    public void Ce_qui_n_est_pas_connu_n_est_pas_invente()
    {
        var sansNaissance = UnCertificat(Aminata with { DateNaissance = null, LieuNaissance = null });
        var sansLieu = UnCertificat(Aminata with { LieuNaissance = " " });
        var sansClasseNiAnnee = ConstructeurDocumentCertificat.Construire(
            new EntreeDocumentCertificat(Aminata, null, null, Etablissement(ville: null), new DateTime(2026, 10, 23)));

        Assert.Equal(5, sansNaissance.Paragraphes.Count);
        Assert.DoesNotContain(Textes(sansNaissance), t => t.StartsWith("née le", StringComparison.Ordinal));
        Assert.Contains("née le 15 mars 2012,", Textes(sansLieu));
        Assert.Contains("est régulièrement inscrite dans notre établissement.", Textes(sansClasseNiAnnee));
        Assert.Contains("Fait le 23 octobre 2026.", Textes(sansClasseNiAnnee));
        Assert.Equal(string.Empty, sansClasseNiAnnee.SousTitre);
        Assert.False(sansClasseNiAnnee.AUnSousTitre);
        Assert.Equal("—", sansClasseNiAnnee.Entete.AnneeScolaire);
    }

    [Fact]
    public void Le_fichier_du_certificat_est_nomme_sans_accent_ni_espace()
    {
        var certificat = UnCertificat();

        Assert.Equal(
            "certificat-de-scolarite-souleymane-aminata-annee-scolaire-2026-2027.pdf",
            ConstructeurDocumentCertificat.NomFichier(certificat, "pdf"));
    }

    // =====================================================================================================
    // Export
    // =====================================================================================================

    [Fact]
    public void L_export_du_recu_porte_son_nom_son_titre_et_ses_messages()
    {
        var pdf = ExportDocuments.PourRecu(FormatExportBulletin.Pdf, UnRecu());
        var word = ExportDocuments.PourRecu(FormatExportBulletin.Word, UnRecu());

        Assert.Equal("recu-rec-2026-000042-aminata-souleymane.pdf", pdf.NomFichier);
        Assert.Equal("recu-rec-2026-000042-aminata-souleymane.docx", word.NomFichier);
        Assert.Equal("pdf", pdf.Extension);
        Assert.Equal("docx", word.Extension);
        Assert.Equal("Reçu de paiement n° REC-2026-000042 — Aminata Souleymane", pdf.Titre);
        Assert.Equal("Le reçu n° REC-2026-000042 est enregistré : x.pdf.", pdf.MessageConfirmation("x.pdf"));
        Assert.Equal(
            "Le reçu n° REC-2026-000042 est ouvert dans votre lecteur PDF : lancez l'impression depuis ce lecteur (Ctrl+P).",
            pdf.MessageImpression());
    }

    [Fact]
    public void L_export_du_certificat_porte_son_nom_son_titre_et_ses_messages()
    {
        var pdf = ExportDocuments.PourCertificat(FormatExportBulletin.Pdf, UnCertificat());
        var word = ExportDocuments.PourCertificat(FormatExportBulletin.Word, UnCertificat());

        Assert.Equal("certificat-de-scolarite-souleymane-aminata-annee-scolaire-2026-2027.pdf", pdf.NomFichier);
        Assert.EndsWith(".docx", word.NomFichier);
        Assert.Equal("Certificat de scolarité — SOULEYMANE Aminata", pdf.Titre);
        Assert.Equal("Le certificat de scolarité de SOULEYMANE Aminata est enregistré : x.pdf.", pdf.MessageConfirmation("x.pdf"));
        Assert.Equal(
            "Le certificat de scolarité de SOULEYMANE Aminata est ouvert dans votre lecteur PDF : lancez l'impression depuis ce lecteur (Ctrl+P).",
            pdf.MessageImpression());
    }

    [Theory]
    [InlineData("Éléonore — Çà 2026", "pdf", "eleonore-ca-2026.pdf")]
    [InlineData("  Reçu   n° 7  ", "docx", "recu-n-7.docx")]
    [InlineData("!!!", "pdf", "bulletins.pdf")]
    public void Un_nom_de_fichier_n_a_ni_accent_ni_espace_ni_signe(string texte, string extension, string attendu) =>
        Assert.Equal(attendu, ExportDocuments.NommerFichier(texte, extension));

    // =====================================================================================================
    // Inscription la plus récente
    // =====================================================================================================

    private static InscriptionApiDto Inscription(Guid eleve, Guid annee, Guid classe, DateTime? creation = null) =>
        new(Guid.NewGuid(), eleve, annee, classe, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive, creation);

    [Fact]
    public void L_inscription_retenue_est_celle_de_l_annee_la_plus_recente()
    {
        var ancienne = new AnneeScolaireApiDto(Guid.NewGuid(), "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 7, 1));
        var classeAncienne = Classe with { Id = Guid.NewGuid(), Nom = "4ème B" };

        var (classe, annee) = InscriptionDocument.Recente(
            IdEleve,
            [Inscription(IdEleve, ancienne.Id, classeAncienne.Id), Inscription(IdEleve, IdAnnee, IdClasse)],
            [classeAncienne, Classe],
            [ancienne, Annee]);

        Assert.Equal("3ème A", classe!.Nom);
        Assert.Equal("2026-2027", annee!.Libelle);
    }

    [Fact]
    public void Un_eleve_sans_inscription_n_a_ni_classe_ni_annee()
    {
        var autre = Guid.NewGuid();

        var (classe, annee) = InscriptionDocument.Recente(
            autre, [Inscription(IdEleve, IdAnnee, IdClasse)], [Classe], [Annee]);

        Assert.Null(classe);
        Assert.Null(annee);
    }

    [Fact]
    public void Sans_annee_connue_la_derniere_inscription_creee_l_emporte()
    {
        var premiere = Classe with { Id = Guid.NewGuid(), Nom = "6ème A" };
        var seconde = Classe with { Id = Guid.NewGuid(), Nom = "5ème A" };

        var (classe, annee) = InscriptionDocument.Recente(
            IdEleve,
            [
                Inscription(IdEleve, Guid.NewGuid(), premiere.Id, new DateTime(2024, 9, 1)),
                Inscription(IdEleve, Guid.NewGuid(), seconde.Id, new DateTime(2025, 9, 1)),
            ],
            [premiere, seconde],
            []);

        Assert.Equal("5ème A", classe!.Nom);
        Assert.Null(annee);
    }

    // =====================================================================================================
    // Signature et cachet numériques sur le certificat (RAPPORT.md §149)
    // =====================================================================================================

    [Fact]
    public void Le_certificat_porte_la_signature_et_le_cachet_numeriques_seulement_si_l_ecole_l_a_choisi()
    {
        var visuels = new VisuelsCarte("data:image/png;base64,U0lH", "data:image/png;base64,Q0FD");
        DocumentCertificat Avec(bool numerique) => ConstructeurDocumentCertificat.Construire(new EntreeDocumentCertificat(
            Aminata, Classe, Annee, Etablissement() with { SignatureNumeriqueCarte = numerique }, new DateTime(2026, 10, 23), visuels));

        var numerique = Avec(true);
        var manuel = Avec(false);

        Assert.True(numerique.ASignature);
        Assert.Equal(visuels.Cachet, numerique.Cachet);
        Assert.False(manuel.ASignature); // « zone vide, signée et tamponnée à la main »
        Assert.False(manuel.ACachet);
    }

    // ---- Travail 16 : un seul reçu par paiement, une ligne par frais ----

    [Fact]
    public void Un_paiement_de_cinq_frais_donne_un_recu_de_cinq_lignes_au_total_exact()
    {
        LigneEntreeRecu[] lignes =
        [
            new("Inscription", 25000m, 25000m, 0m), new("Scolarité — Trimestre 1", 40000m, 20000m, 20000m),
            new("Tenue", 15000m, 5000m, 10000m), new("Cantine", 20000m, 5000m, 15000m), new("Assurance", 5000m, 5000m, 0m),
        ];
        var recu = Recu() with { Montant = lignes.Sum(l => l.Paye) };

        var document = ConstructeurDocumentRecu.Construire(new EntreeDocumentRecu(recu, Aminata, Classe, Airtel, 45000m, Annee, Etablissement(), lignes));

        Assert.Equal(5, document.Lignes.Count);
        Assert.Equal(("Scolarité — Trimestre 1", "40 000 FCFA", "20 000 FCFA", "20 000 FCFA"),
            (document.Lignes[1].Designation, document.Lignes[1].Du, document.Lignes[1].Paye, document.Lignes[1].Reste));
        Assert.Equal("60 000 FCFA", document.Montant);
        // Les deux exemplaires sont tirés du même reçu : même numéro, mêmes lignes.
        Assert.All(document.Exemplaires, e => Assert.Equal("REC-2026-000042", e.Document.NumeroRecu));
        Assert.All(document.Exemplaires, e => Assert.Equal(5, e.Document.Lignes.Count));
    }

    [Fact]
    public void Un_ancien_recu_sans_lignes_garde_une_seule_ligne_motif_et_montant()
    {
        var document = UnRecu();

        var ligne = Assert.Single(document.Lignes);
        Assert.Equal(("Frais de scolarité — Trimestre 1", "60 000 FCFA"), (ligne.Designation, ligne.Paye));
        Assert.Null(document.MentionAnnulation);
    }

    [Fact]
    public void Un_recu_annule_porte_son_avis_d_annulation_et_son_motif()
    {
        var recu = Recu(annule: true) with { MotifAnnulation = "Erreur d'élève" };

        var document = ConstructeurDocumentRecu.Construire(new EntreeDocumentRecu(recu, Aminata, Classe, Airtel, 0m, Annee, Etablissement()));

        Assert.Equal("Avis d'annulation AN-REC-2026-000042 · motif : Erreur d'élève", document.MentionAnnulation);
        Assert.Equal("AN-REC-2026-000042", ServiceRecusLocal.NumeroAvisAnnulation(" REC-2026-000042 "));
    }

    [Theory]
    [InlineData(null, "Indiquez le motif de l'annulation.")]
    [InlineData("abc", "Le motif doit faire au moins 5 caractères.")]
    [InlineData("Erreur de saisie", null)]
    public void Le_motif_d_annulation_est_valide(string? motif, string? attendu) =>
        Assert.Equal(attendu, ServiceRecusLocal.ValiderMotif(motif));
}

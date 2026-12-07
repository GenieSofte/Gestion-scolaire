using System.IO.Compression;
using System.Text;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.ImportClasse;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 19a : lecture xlsx/csv, gardes de sécurité, reconnaissance des colonnes.</summary>
public class ImportClasseLectureTests
{
    [Fact]
    public void Le_modele_telecharge_se_relit_et_toutes_ses_colonnes_sont_reconnues()
    {
        var lu = LecteurTableur.Lire("modele.xlsx", ModeleImportClasse.Construire());

        Assert.Null(lu.Erreur);
        Assert.Equal(0, ColonnesImport.TrouverEntete(lu.Lignes));
        var colonnes = ColonnesImport.Detecter(lu.Lignes, 0);
        Assert.True(ColonnesImport.ToutReconnu(colonnes));
        Assert.Equal("Fatima", lu.Lignes[1][2]);
    }

    [Fact]
    public void L_export_excel_de_la_liste_des_eleves_se_relit_avec_titre_au_dessus_et_vraies_dates()
    {
        var export = new ExportListeEleves("École", null, "2026-2027", null, "tous",
            [new EleveExporte("DEMO-1", "DIALLO", "Awa", "6e A", "F", new DateTime(2013, 4, 3), 13, "Niamey", "Actif")], DateTime.Now, "Admin");
        using var flux = new MemoryStream();
        GenerateurExcelListeEleves.Ecrire(export, flux);

        var lu = LecteurTableur.Lire("liste.xlsx", flux.ToArray());

        var entete = ColonnesImport.TrouverEntete(lu.Lignes);
        Assert.Equal(2, entete); // titre, sous-titre (la ligne vide est retirée)
        var ligne = lu.Lignes[entete + 1];
        Assert.Equal("DIALLO", ligne[2]);
        Assert.Equal("03/04/2013", ligne[6]);
    }

    [Fact]
    public void Un_csv_ansi_avec_point_virgule_garde_ses_accents()
    {
        var octets = Encoding.Latin1.GetBytes("Nom;Prénom;Sexe\nKONÉ;Aïcha;F\n");

        var lu = LecteurTableur.Lire("eleves.csv", octets);

        Assert.Equal(["KONÉ", "Aïcha", "F"], lu.Lignes[1]);
        Assert.Equal(ChampImport.Prenom, ColonnesImport.Reconnaitre(lu.Lignes[0][1]));
    }

    [Theory]
    [InlineData("NOM", ChampImport.Nom)]
    [InlineData("Nom de famille", ChampImport.Nom)]
    [InlineData("Prénoms", ChampImport.Prenom)]
    [InlineData("Date naiss.", ChampImport.DateNaissance)]
    [InlineData("Né(e) le", ChampImport.DateNaissance)]
    [InlineData("Tél parent", ChampImport.TelephoneTuteur)]
    [InlineData("Contact", ChampImport.TelephoneTuteur)]
    [InlineData("Nom du parent", ChampImport.NomTuteur)]
    [InlineData("N° matricule", ChampImport.Matricule)]
    [InlineData("Nom et prénoms", ChampImport.NomComplet)]
    [InlineData("Observations", ChampImport.Ignorer)]
    public void Les_entetes_courants_sont_reconnus(string entete, ChampImport attendu) =>
        Assert.Equal(attendu, ColonnesImport.Reconnaitre(entete));

    [Theory]
    [InlineData("DIALLO Awa", "DIALLO", "Awa")]
    [InlineData("Awa Mariam DIALLO", "DIALLO", "Awa Mariam")]
    [InlineData("MAHAMADOU ABDOU Ali", "MAHAMADOU ABDOU", "Ali")]
    [InlineData("Diallo Awa", "Diallo", "Awa")]
    public void Nom_et_prenom_colles_sont_separes(string complet, string nom, string prenom) =>
        Assert.Equal((nom, prenom), ColonnesImport.SeparerNomComplet(complet));

    [Fact]
    public void Une_deuxieme_colonne_du_meme_champ_n_est_pas_prise()
    {
        var colonnes = ColonnesImport.Detecter([["Nom", "Prénom", "Nom"], ["A", "B", "C"]], 0);

        Assert.Equal(ChampImport.Ignorer, colonnes[2].Champ);
    }

    [Fact]
    public void Une_bombe_zip_est_refusee()
    {
        using var flux = new MemoryStream();
        using (var zip = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        using (var e = zip.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.SmallestSize).Open())
            e.Write(new byte[LecteurTableur.TailleMaxDecompressee + 1]);

        var lu = LecteurTableur.Lire("piege.xlsx", flux.ToArray());

        Assert.Contains("refusé par sécurité", lu.Erreur);
    }

    [Fact]
    public void Une_entite_xml_externe_est_refusee()
    {
        using var flux = new MemoryStream();
        using (var zip = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        using (var e = new StreamWriter(zip.CreateEntry("xl/worksheets/sheet1.xml").Open()))
            e.Write("<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData><row><c t=\"inlineStr\"><is><t>&xxe;</t></is></c></row></sheetData></worksheet>");

        var lu = LecteurTableur.Lire("piege.xlsx", flux.ToArray());

        Assert.NotNull(lu.Erreur);
        Assert.Empty(lu.Lignes);
    }

    [Fact]
    public void Un_fichier_xls_ancien_est_refuse_avec_un_conseil()
    {
        var ole = new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, 0, 0 };

        Assert.Contains("enregistrez-le en .xlsx", LecteurTableur.Lire("vieux.xls", ole).Erreur);
        Assert.Contains("mot de passe", LecteurTableur.Lire("protege.xlsx", ole).Erreur);
    }
}

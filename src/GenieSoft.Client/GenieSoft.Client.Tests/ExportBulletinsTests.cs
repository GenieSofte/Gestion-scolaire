using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using GenieSoft.Domain.Bulletins;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Export des bulletins en PDF et en Word (RAPPORT.md §117) : un élève ou toute une classe, une page A4 par élève.
/// Le PDF est la page de l'écran dessinée en vectoriel ; le Word refait la même page en tableaux, et doit rester un fichier
/// que Word ouvre sans réparation (validateur Open XML).
/// </summary>
public class ExportBulletinsTests
{
    /// <summary>Deux pages de la classe du bulletin 1 : l'élève du bulletin et un camarade.</summary>
    private static IReadOnlyList<DocumentBulletin> DeuxPages()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var camarade = apercu.Resultat.Eleves.First(e => e.EleveId != eleve).EleveId;
        return
        [
            ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, eleve, decision: "Passe")),
            ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, camarade, sexe: "F")),
        ];
    }

    private static byte[] Png(int cote)
    {
        using var surface = SKSurface.Create(new SKImageInfo(cote, cote));
        surface.Canvas.Clear(SKColors.White);
        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    // =====================================================================================================
    // Word
    // =====================================================================================================

    [Fact]
    public void Le_fichier_Word_est_conforme_et_donne_une_page_par_eleve()
    {
        var pages = DeuxPages();
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.Ecrire(pages, memoire, "Bulletins de Terminale D", new ImagesBulletinWord(Png(272), Png(635)));

        memoire.Position = 0;
        using var docx = WordprocessingDocument.Open(memoire, false);
        var erreurs = new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx).ToList();
        Assert.True(erreurs.Count == 0, string.Join(Environment.NewLine, erreurs.Select(e => $"{e.Path?.XPath} : {e.Description}")));

        var corps = docx.MainDocumentPart!.Document.Body!;
        var sections = corps.Descendants<SectionProperties>().ToList();
        Assert.Equal(2, sections.Count);
        Assert.All(sections, s => Assert.Equal(SectionMarkValues.NextPage, s.GetFirstChild<SectionType>()?.Val?.Value));
        Assert.All(sections, s => Assert.NotNull(s.GetFirstChild<FooterReference>()));

        // Le contenu est celui de la page de l'écran.
        var texte = corps.InnerText;
        Assert.Contains("BULLETIN SEMESTRIEL", texte);
        Assert.Contains(pages[0].Identite.NomPrenom, texte);
        Assert.Contains(pages[0].Tableau.TotalPoints, texte);
        Assert.Contains("MOYENNE DE LA CLASSE", texte);
        Assert.Contains("☒ Passe", texte);
        Assert.Contains("APPRÉCIATION DU CHEF D'ÉTABLISSEMENT", texte);

        // Pied de page : « Fait à …, le … » seul, le même pour toute la classe ; ni version ni numéro de page (RAPPORT.md §238).
        var pied = docx.MainDocumentPart.FooterParts.Single().Footer.InnerText;
        Assert.Equal("Fait à Mirriah, le 15/02/2026", pied);

        // Le logo (ou son emplacement) et le cachet sont des images.
        Assert.Equal(2, docx.MainDocumentPart.ImageParts.Count());
        Assert.Equal("Bulletins de Terminale D", docx.PackageProperties.Title);
    }

    [Fact]
    public void Sans_images_le_fichier_Word_reste_conforme()
    {
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.Ecrire(DeuxPages().Take(1).ToList(), memoire, "Bulletin", new ImagesBulletinWord(null, null));

        memoire.Position = 0;
        using var docx = WordprocessingDocument.Open(memoire, false);
        Assert.Empty(new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx));
        Assert.Empty(docx.MainDocumentPart!.ImageParts);
        // Sans cachet, sa case reste blanche : le repère « CACHET » n'existe qu'à l'écran (RAPPORT.md §238).
        Assert.DoesNotContain("CACHET", docx.MainDocumentPart.Document.Body!.InnerText);
    }

    /// <summary>Conduite automatique : la ligne grisée « CONDUITE » est écrite juste avant le TOTAL, sans texte qui explique le calcul
    /// (RAPPORT.md §238), et le fichier reste conforme.</summary>
    [Fact]
    public void La_conduite_automatique_est_ecrite_au_dessus_du_total_dans_le_Word()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1(conduiteParDefaut: 18m);
        var page = ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, eleve));
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.Ecrire([page], memoire, "Bulletin", new ImagesBulletinWord(null, null));

        memoire.Position = 0;
        using var docx = WordprocessingDocument.Open(memoire, false);
        Assert.Empty(new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx));
        var textes = docx.MainDocumentPart!.Document.Body!.Descendants<Run>().Select(r => r.InnerText).ToList();
        var conduite = textes.IndexOf("CONDUITE");
        Assert.True(conduite >= 0, "Ligne CONDUITE absente du Word.");
        Assert.Equal("TOTAL", textes.Skip(conduite).First(t => t is "TOTAL" or "Conduite"));
        Assert.DoesNotContain(textes, t => t.Contains("par défaut") || t.Contains("somme des") || t.Contains("multipliée"));
    }

    /// <summary>15 matières aux noms longs : comme le PDF réduit la page entière, le Word réduit ses mesures verticales pour que
    /// le bulletin tienne sur sa feuille (sans cela, le cadre des signatures passait seul sur une seconde page).</summary>
    [Fact]
    public void Une_page_tres_chargee_est_reduite_pour_tenir_sur_sa_feuille()
    {
        var noms = new[]
        {
            "Mathématiques", "Sciences physiques", "Sciences de la vie et de la Terre", "Français", "Anglais", "Arabe",
            "Histoire et géographie", "Éducation civique et morale", "Philosophie", "Informatique et technologie",
            "Économie familiale et sociale", "Dessin et arts plastiques", "Musique", "Éducation physique et sportive", "Conduite",
        };
        var eleve = Guid.NewGuid();
        var apercu = ConstructeurDocumentBulletinTests.Apercu(
            [new EleveCalcul(eleve, true, "M")],
            noms.Select((n, i) => (n, (decimal?)(1 + i % 4))).ToList(),
            noms.Select((n, i) => (eleve, n, (decimal)(8 + i % 11))).ToList());
        var chargee = ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, eleve));

        static int CorpsDeLaPremiereDiscipline(DocumentBulletin page)
        {
            using var memoire = new MemoryStream();
            GenerateurWordBulletins.Ecrire([page], memoire, "Bulletin", new ImagesBulletinWord(null, null));
            memoire.Position = 0;
            using var docx = WordprocessingDocument.Open(memoire, false);
            Assert.Empty(new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx));
            var discipline = docx.MainDocumentPart!.Document.Body!.Descendants<Run>().First(r => r.InnerText == page.Tableau.Lignes[0].Discipline);
            return int.Parse(discipline.RunProperties!.FontSize!.Val!.Value!);
        }

        Assert.Equal(19, CorpsDeLaPremiereDiscipline(DeuxPages()[0])); // 9,5 pt, comme à l'écran
        Assert.InRange(CorpsDeLaPremiereDiscipline(chargee), 14, 18);
    }

    /// <summary>Un caractère invisible collé dans une appréciation (saut de ligne vertical, caractère de contrôle) n'empêche pas
    /// l'écriture du Word : il est retiré, le reste du texte est gardé.</summary>
    [Fact]
    public void Un_caractere_invisible_colle_dans_une_appreciation_ne_bloque_pas_le_Word()
    {
        var page = DeuxPages()[0];
        page = page with { Signatures = page.Signatures with { AppreciationChef = "Bon travail\u000B à poursuivre.\u0001" } };
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.Ecrire([page], memoire, "Bulletin", new ImagesBulletinWord(null, null));

        memoire.Position = 0;
        using var docx = WordprocessingDocument.Open(memoire, false);
        Assert.Empty(new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx));
        Assert.Contains("Bon travail à poursuivre.", docx.MainDocumentPart!.Document.Body!.InnerText);
    }

    [Fact]
    public void Un_export_Word_sans_page_est_refuse()
    {
        using var memoire = new MemoryStream();

        Assert.Throws<ArgumentException>(() => GenerateurWordBulletins.Ecrire([], memoire, "Vide", new ImagesBulletinWord(null, null)));
    }

    // =====================================================================================================
    // PDF
    // =====================================================================================================

    [AvaloniaFact]
    public async Task Le_PDF_a_une_page_A4_par_eleve()
    {
        var hote = new Canvas { Width = 0, Height = 0, ClipToBounds = true };
        var fenetre = new Window { Width = 400, Height = 300, Content = new Grid { Children = { hote } } };
        fenetre.Show();
        var avancement = new List<int>();
        using var memoire = new MemoryStream();

        await GenerateurPdfBulletins.EcrireAsync(hote, DeuxPages(), memoire, "Bulletins de Terminale D", avancement.Add);

        var pdf = Encoding.Latin1.GetString(memoire.ToArray());
        Assert.StartsWith("%PDF-", pdf);
        Assert.Equal(2, Regex.Matches(pdf, @"/Type\s*/Page\b").Count);
        Assert.Equal(2, Regex.Matches(pdf, @"/MediaBox\s*\[0 0 595 842\]").Count); // A4
        Assert.Contains("Bulletins de Terminale D", pdf);
        Assert.Equal(new[] { 1, 2 }, avancement);
        Assert.Empty(hote.Children); // Chaque page est retirée de l'hôte après son dessin.
        fenetre.Close();
    }

    /// <summary>Le logo (ou son emplacement) et le cachet du Word sont pris sur la page imprimée, à 4 fois sa résolution. Sans cachet,
    /// le cercle de repère n'est pas sur le papier (il reste à l'écran) : pas d'image de cachet (RAPPORT.md §238).</summary>
    [AvaloniaFact]
    public async Task Les_images_du_Word_sont_prises_sur_la_page_imprimee()
    {
        var hote = new Canvas { Width = 0, Height = 0, ClipToBounds = true };
        var fenetre = new Window { Width = 400, Height = 300, Content = new Grid { Children = { hote } } };
        fenetre.Show();
        var page = DeuxPages()[0];

        Task<ImagesBulletinWord> Images(DocumentBulletin document) => RenduPageBulletin.AvecPageAsync(hote, document, (vue, dessin) =>
            new ImagesBulletinWord(RenduPageBulletin.ZoneEnPng(vue, dessin, "ZoneLogo"), RenduPageBulletin.ZoneEnPng(vue, dessin, "ZoneCachet")));

        static (int Largeur, int Hauteur, int Encre) Lire(byte[]? png)
        {
            using var image = SKBitmap.Decode(png);
            var encre = image.Pixels.Count(p => p.Red < 200 || p.Green < 200 || p.Blue < 200);
            return (image.Width, image.Height, encre);
        }

        var sansCachet = await Images(page);
        var avecCachet = await Images(page with { Signatures = page.Signatures with { Cachet = CachetEnDataUri() } });

        var logo = Lire(sansCachet.Logo);
        Assert.True(logo.Largeur == logo.Hauteur && logo.Largeur >= 272, $"{logo}"); // 68 px × 4, un peu plus avec peu de matières (RAPPORT.md §244)
        Assert.True(logo.Encre > 500, $"Emplacement du logo vide : {logo.Encre} pixels dessinés.");
        Assert.Null(sansCachet.Cachet);
        var cachet = Lire(avecCachet.Cachet);
        Assert.Equal((600, 600), (cachet.Largeur, cachet.Hauteur)); // 150 px (4 cm, RAPPORT.md §239) × 4
        Assert.True(cachet.Encre > 500, $"Cachet absent de l'image : {cachet.Encre} pixels dessinés.");
        Assert.Empty(hote.Children);
        fenetre.Close();
    }

    /// <summary>Un cachet de test (disque rouge sur fond transparent), en data URI comme ceux de l'établissement.</summary>
    internal static string CachetEnDataUri()
    {
        using var surface = SKSurface.Create(new SKImageInfo(200, 200));
        surface.Canvas.Clear(SKColors.Transparent);
        using var pinceau = new SKPaint { Color = SKColors.DarkRed, IsAntialias = true };
        surface.Canvas.DrawCircle(100, 100, 90, pinceau);
        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return "data:image/png;base64," + Convert.ToBase64String(png.ToArray());
    }

    // =====================================================================================================
    // Noms de fichiers et messages
    // =====================================================================================================

    [Fact]
    public void Les_noms_de_fichiers_sont_sans_accents_ni_espaces()
    {
        var page = DeuxPages()[0];

        var eleve = ExportBulletins.PourEleve(FormatExportBulletin.Pdf, page, "Semestre 1");
        var classe = ExportBulletins.PourClasse(FormatExportBulletin.Word, new PagesBulletinsClasse("6ème A", "Semestre 1", [page, page], []));

        Assert.Equal("bulletin-souley-ibrahim-semestre-1-2025-2026.pdf", eleve.NomFichier);
        Assert.Equal("Bulletin de SOULEY Ibrahim — Terminale D — Semestre 1 2025-2026", eleve.Titre);
        Assert.Equal("bulletins-6eme-a-semestre-1-2025-2026.docx", classe.NomFichier);
        Assert.Equal("docx", classe.Extension);
    }

    [Fact]
    public void La_confirmation_nomme_les_bulletins_retires_pour_impaye()
    {
        var page = DeuxPages()[0];

        var un = ExportBulletins.PourClasse(FormatExportBulletin.Pdf,
            new PagesBulletinsClasse("6ème A", "Semestre 1", [page, page], [], ["Awa Issa (25 000 FCFA)"]));
        var deux = ExportBulletins.PourClasse(FormatExportBulletin.Pdf,
            new PagesBulletinsClasse("6ème A", "Semestre 1", [page, page], [], ["Awa Issa (25 000 FCFA)", "Fati Garba (5 000 FCFA)"]));

        Assert.EndsWith("Le bulletin de Awa Issa (25 000 FCFA) n'y figure pas : des échéances échues restent à régler.", un.MessageConfirmation("b.pdf"));
        Assert.EndsWith("2 bulletins n'y figurent pas, car des échéances échues restent à régler : Awa Issa (25 000 FCFA), Fati Garba (5 000 FCFA).",
            deux.MessageImpression());
    }

    [Fact]
    public void La_confirmation_dit_ce_qui_est_enregistre_et_qui_manque()
    {
        var page = DeuxPages()[0];

        var eleve = ExportBulletins.PourEleve(FormatExportBulletin.Pdf, page, "Semestre 1");
        var classe = ExportBulletins.PourClasse(FormatExportBulletin.Pdf, new PagesBulletinsClasse("6ème A", "Semestre 1", [page, page], ["Kader Issa"]));
        var classe2 = classe with { ElevesAbsents = ["Kader Issa", "Awa Sani"] };

        Assert.Equal("Le bulletin de SOULEY Ibrahim est enregistré : b.pdf.", eleve.MessageConfirmation("b.pdf"));
        Assert.Equal("Les 2 bulletins de 6ème A sont enregistrés : c.pdf. Kader Issa n'y figure pas : cet élève n'est plus inscrit dans la classe.",
            classe.MessageConfirmation("c.pdf"));
        Assert.Equal("Les 2 bulletins de 6ème A sont enregistrés : c.pdf. 2 élèves n'y figurent pas, car ils ne sont plus inscrits dans la classe : "
            + "Kader Issa, Awa Sani.", classe2.MessageConfirmation("c.pdf"));
    }

    // =====================================================================================================
    // Pages de toute une classe
    // =====================================================================================================

    [Fact]
    public async Task Les_pages_de_la_classe_suivent_la_liste_et_prennent_la_derniere_version()
    {
        var donnees = new DonneesClasse();
        var service = donnees.Service();

        var classe = await service.ConstruireClasseAsync(donnees.IdClasse, donnees.IdPeriode, CancellationToken.None);

        Assert.Equal("6ème A", classe.Classe);
        Assert.Equal("Semestre 1", classe.Periode);
        Assert.Equal(new[] { "ABDOU Ali", "ABDOU Binta", "MOUSSA Zara" }, classe.Pages.Select(p => p.Identite.NomPrenom));
        // La version n'est plus écrite au pied (RAPPORT.md §238) : la dernière (la 2e d'Ali) se reconnaît à sa décision « Passe ».
        Assert.Empty(classe.Pages[0].Pied.Version);
        Assert.True(classe.Pages[0].Blocs.Observations.Single(o => o.Libelle == "Passe").Cochee);
        Assert.Equal(new[] { "Kader Issa" }, classe.ElevesNonRecalcules); // inscrit au bulletin, absent du calcul de la classe
    }

    [Fact]
    public async Task Sans_bulletin_genere_l_export_de_la_classe_le_dit()
    {
        var donnees = new DonneesClasse { SansBulletin = true };

        var erreur = await Assert.ThrowsAsync<ApercuBulletinImpossibleException>(
            () => donnees.Service().ConstruireClasseAsync(donnees.IdClasse, donnees.IdPeriode, CancellationToken.None));

        Assert.StartsWith("Aucun bulletin n'a encore été généré pour cette classe sur cette période", erreur.Message);
    }

    [Fact]
    public async Task Un_coefficient_manquant_bloque_l_export_de_la_classe_avec_la_marche_a_suivre()
    {
        var donnees = new DonneesClasse { SansCoefficientFrancais = true };

        var erreur = await Assert.ThrowsAsync<ApercuBulletinImpossibleException>(
            () => donnees.Service().ConstruireClasseAsync(donnees.IdClasse, donnees.IdPeriode, CancellationToken.None));

        Assert.Equal(
            "Les bulletins de cette classe ne peuvent pas être calculés : le coefficient de « Français » n'est pas défini pour le niveau de "
            + "cette classe. Renseignez-le dans Paramètres › Matières (coefficients), puis relancez l'export.",
            erreur.Message);
    }

    /// <summary>Une classe de 6ème A : Ali (deux versions de bulletin), Binta, Zara, et Kader, qui a un bulletin mais ne fait
    /// plus partie du calcul de la classe.</summary>
    internal sealed class DonneesClasse :
        IBulletinRepository, IEleveRepository, IClasseRepository, IPeriodeNotationRepository, IAnneeScolaireRepository,
        IEtablissementRepository, IAffectationEnseignantRepository, IEnseignantRepository
    {
        public Guid IdClasse { get; } = Guid.NewGuid();
        public Guid IdPeriode { get; } = Guid.NewGuid();
        private readonly Guid _idAnnee = Guid.NewGuid();
        private readonly Guid _ali = Guid.NewGuid();
        private readonly Guid _binta = Guid.NewGuid();
        private readonly Guid _zara = Guid.NewGuid();
        private readonly Guid _kader = Guid.NewGuid();
        private readonly Dictionary<(Guid, int), Guid> _idsBulletins = [];

        /// <summary>Le dernier bulletin d'Ali (version 2) : celui qu'ouvre l'écran « Bulletin ».</summary>
        public (Guid BulletinId, Guid EleveId) BulletinAli => (IdBulletin(_ali, 2), _ali);

        private Guid IdBulletin(Guid eleve, int version) =>
            _idsBulletins.TryGetValue((eleve, version), out var id) ? id : _idsBulletins[(eleve, version)] = Guid.NewGuid();

        public bool SansBulletin { get; init; }
        public bool SansCoefficientFrancais { get; init; }

        /// <summary>Le calcul de la classe par le moteur (Kader n'y figure pas).</summary>
        public IServiceApercuBulletin Calcul() => new ApercuFixe(() =>
            ConstructeurDocumentBulletinTests.Apercu(
                [new EleveCalcul(_zara, true, "F"), new EleveCalcul(_ali, true, "M"), new EleveCalcul(_binta, true, "F")],
                [("Mathématiques", 4m), ("Français", SansCoefficientFrancais ? null : 3m)],
                [(_zara, "Mathématiques", 14m), (_ali, "Mathématiques", 11m), (_binta, "Mathématiques", 9m), (_ali, "Français", 12m)]));

        public ServiceDocumentsBulletin Service() => new(this, this, this, this, this, this, this, this, Calcul());

        public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct)
        {
            BulletinApiDto Bulletin(Guid eleve, int version, string? decision = null) => new(
                IdBulletin(eleve, version), Guid.NewGuid(), IdPeriode, eleve, IdClasse, version, StatutBulletinApi.Genere, [],
                new SyntheseBulletinApiDto(Guid.NewGuid(), 11m, 11m, 1, 3, null, decision));

            return Task.FromResult<IReadOnlyList<BulletinApiDto>>(SansBulletin
                ? []
                : new[] { Bulletin(_zara, 1), Bulletin(_ali, 1), Bulletin(_kader, 1), Bulletin(_ali, 2, "Passe"), Bulletin(_binta, 1) }
                    .Where(b => eleveId is null || b.EleveId == eleveId)
                    .ToList());
        }

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>(
        [
            new EleveApiDto(_zara, "M-3", "Zara", "Moussa", Guid.NewGuid(), true, "F"),
            new EleveApiDto(_ali, "M-1", "Ali", "Abdou", Guid.NewGuid(), true, "M"),
            new EleveApiDto(_binta, "M-2", "Binta", "Abdou", Guid.NewGuid(), true, "F"),
            new EleveApiDto(_kader, "M-4", "Kader", "Issa", Guid.NewGuid(), false, "M"),
        ]);

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>(
            [new ClasseApiDto(IdClasse, "6ème A", Guid.NewGuid(), null, _idAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null)]);

        public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>(
            [new PeriodeNotationApiDto(IdPeriode, _idAnnee, "Semestre 1", new DateTime(2025, 10, 1), new DateTime(2026, 2, 10), false, true)]);

        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(
            [new AnneeScolaireApiDto(_idAnnee, "2025-2026", new DateTime(2025, 10, 1), new DateTime(2026, 7, 31))]);

        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(new EtablissementApiDto(
            Guid.NewGuid(), "CEG Test", SecteurApi.Public, "Niamey", "Niamey", null, null, null, null, null, null, 10m, 7, 50, false, false));

        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);

        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);

        public Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct) => throw new NotSupportedException();
        public Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }
}

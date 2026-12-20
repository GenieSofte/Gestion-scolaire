using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Les deux images que Word ne sait pas dessiner seul, prises en PNG sur la page A4 de l'écran : la zone du logo (le
/// logo de l'école, ou son emplacement en pointillés) et l'emplacement du cachet. Null : la zone reste en texte.</summary>
public sealed record ImagesBulletinWord(byte[]? Logo, byte[]? Cachet);

/// <summary>
/// Écrit des bulletins au format Word (.docx), RAPPORT.md §117 : la même page A4 que l'écran et le PDF
/// (<see cref="DocumentBulletin"/>, maquette maquette-college-lycee.png), refaite en vrais tableaux Word pour rester
/// modifiable (compléter une appréciation, cocher une case). Une section par élève : chaque bulletin commence sur une
/// nouvelle page, avec son propre pied (« Fait à …, le … » seul : ni version ni numéro de page, RAPPORT.md §238).
/// Mesures reprises de DocumentBulletinView (96 ppp) : 1 px = 15 twips = 0,75 pt. Police Arial : la police de l'écran
/// (Inter) n'est pas installée sur les postes, Arial l'est partout. Le paquet est écrit à la main (XML + zip), sans
/// bibliothèque : le format est fixe et les tests le valident avec le validateur Open XML.
/// </summary>
public static partial class GenerateurWordBulletins
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace Pic = "http://schemas.openxmlformats.org/drawingml/2006/picture";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string TypesRelations = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";

    // Encre et papier de DocumentBulletinView.
    private const string Encre = "12211B";
    private const string EncreDouce = "33423B";
    private const string EncrePale = "5A6B62";
    private const string Trait = "4A5751";
    private const string TraitLeger = "C9CFC9";
    private const string Pointille = "A9B2AC";
    private const string Sauge = "2D6A4F";
    private const string SaugeFonce = "1E4636";
    private const string SaugeTeinte = "EAF2ED";
    private const string Creux = "F4F2EC";

    private const string Police = "Arial";

    /// <summary>☐ et ☒ : glyphes absents d'Arial, pris dans une police de symboles présente sur Windows (Word en substitue
    /// une autre ailleurs).</summary>
    private const string PoliceCases = "Segoe UI Symbol";

    // Page A4 (twips) ; marges de la vue : 34 px en haut, 45 px sur les côtés ; le pied Word tient dans la marge du bas.
    private const int PageLargeur = 11906;
    private const int PageHauteur = 16838;
    private const int MargeHaut = 510;
    private const int MargeCote = 675;
    private const int MargeBas = 720;
    private const int DistancePied = 390;
    private const int Corps = PageLargeur - 2 * MargeCote;

    /// <summary>Hauteur du corps de page, en px : sert à donner au cadre des signatures le reste de la page, comme à l'écran.</summary>
    private const double HauteurCorps = (PageHauteur - MargeHaut - MargeBas) / 15.0;

    /// <summary>Marge gardée sous le cadre des signatures : les hauteurs de Word sont estimées, jamais mesurées, et un
    /// débordement ferait passer le bas du bulletin sur une seconde page.</summary>
    private const double Securite = 28;

    private static readonly Bord CadreEpais = new(Encre, 1.33);
    private static readonly Bord TraitFin = new(Trait, 0.67);

    /// <summary>Écrit le .docx dans <paramref name="sortie"/> (laissé ouvert) : une page par élève, dans l'ordre reçu.</summary>
    public static void Ecrire(IReadOnlyList<DocumentBulletin> pages, Stream sortie, string titre, ImagesBulletinWord images, DateTime? creation = null)
    {
        if (pages.Count == 0)
        {
            throw new ArgumentException("Il faut au moins un bulletin à écrire.", nameof(pages));
        }

        var contexte = new Contexte(images);
        EcrirePaquet(contexte, [.. pages.Select(p => new PageWord(Page(p, contexte), p.Pied))], sortie, titre, images, creation);
    }

    /// <summary>Une page du paquet : ses blocs (déjà mis en forme) et son pied.</summary>
    private sealed record PageWord(IReadOnlyList<XElement> Blocs, PiedDocumentBulletin Pied);

    /// <summary>Assemble le .docx : une section par page (chacune sur une nouvelle feuille, avec son pied), puis les parties du paquet. C'est le
    /// même assemblage pour les bulletins, le reçu de paiement et le certificat de scolarité (RAPPORT.md §124).</summary>
    private static void EcrirePaquet(
        Contexte contexte, IReadOnlyList<PageWord> pages, Stream sortie, string titre, ImagesBulletinWord images, DateTime? creation)
    {
        var corps = new XElement(W + "body");
        for (var i = 0; i < pages.Count; i++)
        {
            corps.Add(pages[i].Blocs);
            var section = contexte.Section(pages[i].Pied);
            if (i < pages.Count - 1)
            {
                // Saut de section : la page suivante commence sur une nouvelle feuille, avec son propre pied.
                corps.Add(new XElement(W + "p", ProprietesParagraphe(new Para(Interligne: 1), section)));
            }
            else
            {
                corps.Add(new XElement(W + "p", ProprietesParagraphe(new Para(Interligne: 1))));
                corps.Add(section);
            }
        }

        var document = new XElement(W + "document",
            new XAttribute(XNamespace.Xmlns + "w", W),
            new XAttribute(XNamespace.Xmlns + "r", R),
            new XAttribute(XNamespace.Xmlns + "wp", Wp),
            new XAttribute(XNamespace.Xmlns + "a", A),
            new XAttribute(XNamespace.Xmlns + "pic", Pic),
            corps);

        using var zip = new ZipArchive(sortie, ZipArchiveMode.Create, leaveOpen: true);
        AjouterXml(zip, "[Content_Types].xml", TypesDeContenu(contexte));
        AjouterXml(zip, "_rels/.rels", Relations(
            ("rId1", "officeDocument", "word/document.xml"),
            ("rId2", "http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties", "docProps/core.xml"),
            ("rId3", "extended-properties", "docProps/app.xml")));
        AjouterXml(zip, "docProps/core.xml", ProprietesCoeur(titre, creation ?? DateTime.Now));
        AjouterXml(zip, "docProps/app.xml", new XElement(
            (XNamespace)"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties" + "Properties",
            new XElement((XNamespace)"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties" + "Application", "GenieSoft")));
        AjouterXml(zip, "word/document.xml", document);
        AjouterXml(zip, "word/styles.xml", Styles());
        AjouterXml(zip, "word/settings.xml", Reglages());
        AjouterXml(zip, "word/_rels/document.xml.rels", RelationsDocument(contexte));
        foreach (var (id, pied) in contexte.Pieds)
        {
            AjouterXml(zip, $"word/{NomPartiePied(id)}", Pied(pied));
        }

        if (contexte.Logo is not null)
        {
            AjouterOctets(zip, "word/media/logo.png", images.Logo!);
        }

        if (contexte.Cachet is not null)
        {
            AjouterOctets(zip, "word/media/cachet.png", images.Cachet!);
        }
    }

    // =====================================================================================================
    // La page d'un élève
    // =====================================================================================================

    private static IReadOnlyList<XElement> Page(DocumentBulletin page, Contexte contexte)
    {
        // Maquette « Formation professionnelle » : une autre composition de la page (GenerateurWordBulletinsProfessionnel.cs).
        if (page.EstProfessionnel)
        {
            return PageProfessionnelle(page, contexte);
        }

        var (espace, echelle) = Proportions(page);
        var vides = LignesVides(espace, LigneVide);
        var blocs = new List<XElement>
        {
            EnteteBulletin(page.Entete, contexte),
            Paragraphe(new Para("center", Avant: 8.3),
                Texte(page.Titre, new Typo(18.67, Gras: true, Couleur: SaugeFonce, Espacement: 4.1))),
            Paragraphe(new Para("center", Avant: 2.3, Apres: 8.3),
                Texte(page.SousTitre, new Typo(12, Couleur: EncrePale, Espacement: 0.6))),
            Identite(page.Identite),
            Espace(8.3),
            // Le reste de la page va dans les lignes vides du tableau : les deux cadres du bas, de hauteur fixe, tombent au même endroit
            // sur chaque bulletin (RAPPORT.md §238, §239).
            Tableau(page.Tableau, vides.Nombre, vides.Hauteur),
            Espace(EcartSousTableau + vides.Reste),
            Blocs(page.Blocs),
            Espace(8.3),
            Signatures(page.Signatures, contexte),
        };

        if (echelle < 1)
        {
            Comprimer(blocs, echelle);
        }

        return blocs;
    }

    /// <summary>Réduit toutes les mesures verticales d'une page trop chargée (corps du texte, espaces, marges hautes et basses
    /// des cases, hauteurs de lignes, images) : elle tient sur sa feuille, comme le PDF, qui réduit la page entière.</summary>
    private static void Comprimer(IEnumerable<XElement> blocs, double echelle)
    {
        void Reduire(XElement element, XName attribut)
        {
            if (element.Attribute(attribut) is { } valeur
                && double.TryParse(valeur.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var nombre))
            {
                valeur.Value = ((long)Math.Round(nombre * echelle)).ToString(CultureInfo.InvariantCulture);
            }
        }

        foreach (var element in blocs.SelectMany(b => b.DescendantsAndSelf()))
        {
            var parent = element.Parent?.Name;
            if (element.Name == W + "sz" || element.Name == W + "szCs" || element.Name == W + "trHeight")
            {
                Reduire(element, W + "val");
            }
            else if (element.Name == W + "spacing" && parent == W + "pPr")
            {
                Reduire(element, W + "before");
                Reduire(element, W + "after");
                if ((string?)element.Attribute(W + "lineRule") == "exact") Reduire(element, W + "line");
            }
            else if (parent == W + "tcMar" && (element.Name == W + "top" || element.Name == W + "bottom"))
            {
                Reduire(element, W + "w");
            }
            else if (element.Name == Wp + "extent" || element.Name == A + "ext")
            {
                Reduire(element, "cx");
                Reduire(element, "cy");
            }
        }
    }

    /// <summary>① Logo, pays, coordonnées et nom de l'école ; année scolaire à droite ; filet vert dessous.</summary>
    private static XElement Entete(EnteteDocumentBulletin entete, Contexte contexte)
    {
        var grille = Grille(87, 497, Reste);
        var basDeCase = new Marges(0, 0, 0, 9.8);
        return Table(grille, new Cadre(Bas: new Bord(Sauge, 1.87)),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille[0], basDeCase),
                    contexte.Logo is { } logo
                        ? Paragraphe(new Para(), Image(logo, 68, 68, contexte.ProchainIdentifiant(), "Logo de l'école"))
                        : Paragraphe(new Para("center"), Texte("LOGO", new Typo(10, Gras: true, Couleur: EncrePale, Espacement: 1.4)))),
                Cellule(new CaseTableau(grille[1], basDeCase),
                    entete.AUneLignePays ? Paragraphe(new Para(Apres: 1.5), Texte(entete.LignePays, new Typo(12, Gras: true, Espacement: 1.2))) : null,
                    entete.AUneLigneDevise ? Paragraphe(new Para(Apres: 1.5), Texte(entete.LigneDevise, new Typo(9.5, Couleur: EncrePale))) : null,
                    entete.AUneLigneTutelle ? Paragraphe(new Para(Apres: 1.5), Texte(entete.LigneTutelle, new Typo(10.5, Couleur: EncreDouce))) : null,
                    string.IsNullOrEmpty(entete.LigneDetails)
                        ? null
                        : Paragraphe(new Para(Apres: 1.5), Texte(entete.LigneDetails, new Typo(11.33, Couleur: EncreDouce, Espacement: 0.23))),
                    Paragraphe(new Para(Avant: 3), Texte(entete.NomEcole, new Typo(18, Gras: true, Espacement: 1.44)))),
                Cellule(new CaseTableau(grille[2], basDeCase),
                    Paragraphe(new Para("right"), Texte("ANNÉE SCOLAIRE", new Typo(9.07, Couleur: EncrePale, Espacement: 1.09))),
                    Paragraphe(new Para("right"), Texte(entete.AnneeScolaire, new Typo(16.67, Gras: true, Espacement: 0.33))))),
        ]);
    }

    /// <summary>① En-tête du bulletin, une information par ligne comme DocumentBulletinView (RAPPORT.md §238) : logo ; pays, devise, ministère,
    /// direction régionale, nom de l'école ; à droite l'année scolaire en haut, puis le lieu et le téléphone calés en bas, là où étaient
    /// l'e-mail et l'agrément (RAPPORT.md §239) ; filet vert dessous. Le logo et les mentions couvrent les deux rangées de droite : Word
    /// donne à la seconde la hauteur qui manque, et les coordonnées y descendent.</summary>
    private static XElement EnteteBulletin(EnteteDocumentBulletin entete, Contexte contexte)
    {
        var grille = Grille(87, Reste, ColonneDroiteEntete);
        var basDeCase = new Marges(0, 0, 0, 9.8);
        var mention = new Typo(10.5, Couleur: EncreDouce);
        var coordonnee = new Typo(10, Couleur: EncreDouce, Espacement: 0.2);
        return Table(grille, new Cadre(Bas: new Bord(Sauge, 1.87)),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille[0], basDeCase, FusionVerticale: Fusion.Debut),
                    contexte.Logo is { } logo
                        ? Paragraphe(new Para(), Image(logo, 68, 68, contexte.ProchainIdentifiant(), "Logo de l'école"))
                        : Paragraphe(new Para("center"), Texte("LOGO", new Typo(10, Gras: true, Couleur: EncrePale, Espacement: 1.4)))),
                Cellule(new CaseTableau(grille[1], basDeCase, FusionVerticale: Fusion.Debut),
                    entete.AUneLignePays ? Paragraphe(new Para(Apres: 1.5), Texte(entete.LignePays, new Typo(12, Gras: true, Espacement: 1.2))) : null,
                    entete.AUneLigneDevise ? Paragraphe(new Para(Apres: 1.5), Texte(entete.LigneDevise, new Typo(9.5, Couleur: EncrePale))) : null,
                    entete.LigneMinistere.Length > 0 ? Paragraphe(new Para(Apres: 1.5), Texte(entete.LigneMinistere, mention)) : null,
                    entete.LigneDirection.Length > 0 ? Paragraphe(new Para(Apres: 1.5), Texte(entete.LigneDirection, mention)) : null,
                    Paragraphe(new Para(Avant: 3), Texte(entete.NomEcole, new Typo(18, Gras: true, Espacement: 1.44)))),
                Cellule(new CaseTableau(grille[2], Marges.Aucune, Vertical: "top"),
                    Paragraphe(new Para("right"), Texte("ANNÉE SCOLAIRE", new Typo(9.07, Couleur: EncrePale, Espacement: 1.09))),
                    Paragraphe(new Para("right", Apres: 5), Texte(entete.AnneeScolaire, new Typo(16.67, Gras: true, Espacement: 0.33))))),
            Rangee(null,
                Cellule(new CaseTableau(grille[0], basDeCase, FusionVerticale: Fusion.Suite)),
                Cellule(new CaseTableau(grille[1], basDeCase, FusionVerticale: Fusion.Suite)),
                Cellule(new CaseTableau(grille[2], basDeCase, Vertical: "bottom"),
                    [.. entete.Coordonnees.Select(c => Paragraphe(new Para("right"), Texte(c, coordonnee)))])),
        ]);
    }

    /// <summary>Largeur de la colonne de droite de l'en-tête du bulletin (année scolaire, coordonnées), en px.</summary>
    private const double ColonneDroiteEntete = 220;

    /// <summary>③ Identité (deux colonnes libellé / valeur) et résultat (moyenne, rang) sur fond vert pâle.</summary>
    private static XElement Identite(IdentiteDocumentBulletin identite)
    {
        var grille = Grille(306.4, 211.6, Reste);
        var libelle = new Typo(10.67, Couleur: EncrePale);
        var valeur = new Typo(12.67, Gras: true);
        var marges = new Marges(11.3, 9, 11.3, 9);

        static double Retrait(Typo typo, params string[] libelles) => libelles.Max(l => Largeur(l, typo.Taille)) + 11.3;

        XElement Ligne(string etiquette, string texte, Typo typoValeur, double retrait, bool derniere) =>
            Paragraphe(new Para(Apres: derniere ? 0 : 4.9, RetraitGauche: retrait, Suspendu: retrait),
                Texte(etiquette, libelle), Tabulation(), Texte(texte, typoValeur));

        var retraitGauche = Retrait(libelle, "Nom et prénom", identite.LibelleNaissance, "Professeur principal");
        var retraitMilieu = Retrait(libelle, "Classe", "Matricule", "Redoublant");
        var resultat = new Marges(11.3, 6, 11.3, 6);
        var taquet = new[] { new Taquet("right", 181 - 22.6) };
        var etiquetteResultat = new Typo(9.07, Gras: true, Couleur: SaugeFonce, Espacement: 0.9);
        var petit = new Typo(11.33, Couleur: EncrePale);

        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(40,
                Cellule(new CaseTableau(grille[0], marges, Droite: TraitFin, FusionVerticale: Fusion.Debut),
                    Ligne("Nom et prénom", identite.NomPrenom, new Typo(14, Gras: true, Espacement: 0.28), retraitGauche, false),
                    Ligne(identite.LibelleNaissance, identite.Naissance, valeur, retraitGauche, false),
                    Ligne("Professeur principal", identite.ProfesseurPrincipal, valeur, retraitGauche, true)),
                Cellule(new CaseTableau(grille[1], marges, Droite: CadreEpais, FusionVerticale: Fusion.Debut),
                    Ligne("Classe", identite.Classe, valeur, retraitMilieu, false),
                    Ligne("Matricule", identite.Matricule, valeur, retraitMilieu, false),
                    Ligne("Redoublant", identite.Redoublant, valeur, retraitMilieu, true)),
                Cellule(new CaseTableau(grille[2], resultat, Fond: SaugeTeinte, Bas: TraitFin),
                    Paragraphe(new Para(Taquets: taquet),
                        Texte("MOYENNE", etiquetteResultat), Tabulation(),
                        Texte(identite.Moyenne, new Typo(20, Gras: true)), Texte(" / 20", petit)))),
            Rangee(40,
                Cellule(new CaseTableau(grille[0], Marges.Aucune, Droite: TraitFin, FusionVerticale: Fusion.Suite)),
                Cellule(new CaseTableau(grille[1], Marges.Aucune, Droite: CadreEpais, FusionVerticale: Fusion.Suite)),
                Cellule(new CaseTableau(grille[2], resultat, Fond: SaugeTeinte),
                    Paragraphe(new Para(Taquets: taquet),
                        Texte("RANG", etiquetteResultat), Tabulation(),
                        Texte(identite.Rang.Nombre, new Typo(20, Gras: true)),
                        Texte(identite.Rang.Suffixe, new Typo(20, Gras: true, Exposant: true)),
                        Texte(" / ", petit), Texte(identite.Effectif, petit)))),
        ]);
    }

    /// <summary>④ Tableau des disciplines : colonnes de la vue (159, 45, 83, 83, 83, 57, 117 px, reste), les lignes vides qui le
    /// prolongent jusqu'aux blocs du bas (<paramref name="vides"/> lignes de <paramref name="hauteurVide"/> px), puis les totaux.</summary>
    private static XElement Tableau(TableauDocumentBulletin tableau, int vides, double hauteurVide)
    {
        var grille = Grille(159, 45, 83, 83, 83, 57, 117, Reste);
        var derniere = grille.Length - 1;
        var rangees = new List<XElement>();

        // En-tête : fond vert pâle, filet épais dessous.
        var th = new Typo(9.2, Gras: true, Espacement: 0.28);
        var sousTitre = new Typo(8.53, Couleur: EncrePale, Espacement: 0.09);
        XElement EnTete(int colonne, string texte, string? detail = null, string alignement = "center") =>
            Cellule(new CaseTableau(grille[colonne], alignement == "left" ? new Marges(8.3, 5.3, 8.3, 5.3) : new Marges(4.5, 5.3, 4.5, 5.3),
                    Fond: SaugeTeinte, Bas: CadreEpais, Droite: colonne == derniere ? null : TraitFin),
                Paragraphe(new Para(alignement), Texte(texte, th)),
                detail is null ? null : Paragraphe(new Para(alignement), Texte(detail, sousTitre)));

        rangees.Add(Rangee(null,
            EnTete(0, "DISCIPLINES", alignement: "left"),
            EnTete(1, "COEFF."),
            EnTete(2, tableau.LibelleComposante1, tableau.SousTitreNotes),
            EnTete(3, tableau.LibelleComposante2, tableau.SousTitreNotes),
            EnTete(4, "MOYENNE", tableau.SousTitreNotes),
            EnTete(5, "RANG"),
            EnTete(6, "APPRÉCIATION"),
            EnTete(7, "SIGNATURE", "du professeur")));

        // Une ligne par discipline.
        var td = new Marges(8.3, 3.6, 8.3, 3.6);
        var normal = new Typo(12.67);
        var pale = new Typo(12.67, Couleur: EncrePale);
        XElement Donnee(int colonne, params XElement?[] paragraphes) =>
            Cellule(new CaseTableau(grille[colonne], td, Bas: TraitFin, Droite: colonne == derniere ? null : TraitFin), paragraphes);

        foreach (var ligne in tableau.Lignes)
        {
            XElement Nombre(string valeur, bool vide, Typo typo) => vide
                ? Paragraphe(new Para("center"), Texte(valeur, pale))
                : Paragraphe(new Para("right", RetraitDroit: 3), Texte(valeur, typo));

            rangees.Add(Rangee(null,
                Donnee(0, Paragraphe(new Para(), Texte(ligne.Discipline, normal))),
                Donnee(1, Paragraphe(new Para("center"), Texte(ligne.Coefficient, normal))),
                Donnee(2, Nombre(ligne.Composante1, ligne.Composante1Vide, normal)),
                Donnee(3, Nombre(ligne.Composante2, ligne.Composante2Vide, normal)),
                Donnee(4, Nombre(ligne.Moyenne, false, ligne.MoyenneNonClassee
                    ? new Typo(12.67, Gras: true, Couleur: EncreDouce, Espacement: 0.76)
                    : new Typo(12.67, Gras: true))),
                Donnee(5,
                    ligne.Rang.EstAucun
                        ? Paragraphe(new Para("center"), Texte(ligne.Rang.Nombre, pale))
                        : Paragraphe(new Para("center"), Texte(ligne.Rang.Nombre, normal), Texte(ligne.Rang.Suffixe, normal with { Exposant = true })),
                    ligne.Rang.ExAequo ? Paragraphe(new Para("center"), Texte("ex æquo", new Typo(8.27, Couleur: EncrePale))) : null),
                Donnee(6, Paragraphe(new Para(), Texte(ligne.Appreciation, new Typo(11.73)))),
                Donnee(7, Paragraphe(new Para()))));
        }

        // Des lignes vides jusqu'aux blocs du bas, comme sur un bulletin imprimé (RAPPORT.md §239).
        for (var i = 0; i < vides; i++)
        {
            rangees.Add(RangeeExacte(hauteurVide, [.. grille.Select((_, colonne) => Donnee(colonne))]));
        }

        // Totaux, sur fond crème : TOTAL, moyenne de la période, moyenne de la classe, moyenne annuelle.
        var libelleTotal = new Typo(9.87, Gras: true, Espacement: 0.59);
        var gras = new Typo(12.67, Gras: true);
        var surVingt = new Typo(10.67, Couleur: EncrePale);
        var info = new Typo(11.2, Couleur: EncreDouce);
        var infoGras = new Typo(11.2, Gras: true);
        var paleTotal = new Typo(10.93, Couleur: EncrePale);

        XElement Total(int colonne, int fusion, Bord? haut, Bord? bas, params XElement?[] paragraphes)
        {
            var largeur = grille.Skip(colonne).Take(fusion).Sum();
            var droite = colonne + fusion - 1 == derniere ? null : TraitFin;
            return Cellule(new CaseTableau(largeur, td, Colonnes: fusion, Fond: Creux, Haut: haut, Bas: bas, Droite: droite), paragraphes);
        }

        XElement Moyenne(string valeur, bool connue) => connue
            ? Paragraphe(new Para("right", RetraitDroit: 3), Texte(valeur, gras), Texte("/20", surVingt))
            : Paragraphe(new Para("center"), Texte(LigneDocumentBulletin.Vide, pale));

        var encreFine = new Bord(Encre, 0.67);
        var hautTotal = CadreEpais;
        if (tableau.Conduite is { } conduite)
        {
            // Conduite automatique, grisée, juste au-dessus du TOTAL ; aucune explication du calcul sur le bulletin (RAPPORT.md §238).
            rangees.Add(Rangee(null,
                Total(0, 1, CadreEpais, null, Paragraphe(new Para(), Texte(conduite.Discipline, libelleTotal))),
                Total(1, 1, CadreEpais, null, Paragraphe(new Para("center"), Texte(conduite.Coefficient, gras))),
                Total(2, 2, CadreEpais, null, Paragraphe(new Para())),
                Total(4, 1, CadreEpais, null, Paragraphe(new Para("right", RetraitDroit: 3), Texte(conduite.Moyenne, gras))),
                Total(5, 3, CadreEpais, null, Paragraphe(new Para()))));
            hautTotal = encreFine;
        }

        rangees.Add(Rangee(null,
            Total(0, 1, hautTotal, encreFine, Paragraphe(new Para(), Texte("TOTAL", libelleTotal))),
            Total(1, 1, hautTotal, encreFine, Paragraphe(new Para("center"), Texte(tableau.TotalCoefficients, gras))),
            Total(2, 2, hautTotal, encreFine, Paragraphe(new Para())),
            Total(4, 1, hautTotal, encreFine, Paragraphe(new Para("right", RetraitDroit: 3), Texte(tableau.TotalPoints, gras))),
            Total(5, 3, hautTotal, encreFine, Paragraphe(new Para()))));

        rangees.Add(Rangee(null,
            Total(0, 1, null, TraitFin, Paragraphe(new Para(), Texte(tableau.LibelleMoyennePeriode, libelleTotal))),
            Total(1, 3, null, TraitFin, Paragraphe(new Para())),
            Total(4, 1, null, TraitFin, Moyenne(tableau.MoyennePeriode, tableau.MoyennePeriodeConnue)),
            Total(5, 3, null, TraitFin, Paragraphe(new Para(),
                Texte("Rang : ", info), Texte(tableau.Rang.Nombre, infoGras), Texte(tableau.Rang.Suffixe, infoGras with { Exposant = true }),
                Texte(" sur ", infoGras), Texte(tableau.Effectif, infoGras), Texte(tableau.SuiteEffectif, info)))));

        rangees.Add(Rangee(null,
            Total(0, 1, null, TraitFin, Paragraphe(new Para(), Texte("MOYENNE DE LA CLASSE", libelleTotal))),
            Total(1, 3, null, TraitFin, Paragraphe(new Para())),
            Total(4, 1, null, TraitFin, Moyenne(tableau.MoyenneClasse, tableau.MoyenneClasseConnue)),
            Total(5, 3, null, TraitFin, Paragraphe(new Para(),
                Texte("Plus forte : ", info), Texte(tableau.PlusForte, infoGras),
                Texte("  ·  Plus faible : ", info), Texte(tableau.PlusFaible, infoGras)))));

        rangees.Add(Rangee(null,
            Total(0, 1, null, null, Paragraphe(new Para(), Texte("MOYENNE ANNUELLE", libelleTotal))),
            Total(1, 3, null, null, Paragraphe(new Para())),
            Total(4, 1, null, null, Moyenne(tableau.MoyenneAnnuelle, tableau.MoyenneAnnuelleConnue)),
            Total(5, 3, null, null, Paragraphe(new Para(),
                Texte(tableau.NoteAnnuelle.Avant, paleTotal), Texte(tableau.NoteAnnuelle.Nombre, paleTotal),
                Texte(tableau.NoteAnnuelle.Exposant, paleTotal with { Exposant = true }), Texte(tableau.NoteAnnuelle.Apres, paleTotal)))));

        return Table(grille, Cadre.Tout(CadreEpais), rangees);
    }

    /// <summary>⑤ Conduite, tableau d'honneur, travail, assiduité (colonnes de 193, 219, 113 px et reste), puis les observations.</summary>
    private static XElement Blocs(BlocsDocumentBulletin blocs)
    {
        var grille = Grille(193, 219, 113, Reste);
        var derniere = grille.Length - 1;
        var bh = new Typo(9.2, Gras: true, Espacement: 0.28);
        var bd = new Marges(9.07, 5.7, 9.07, 5.7);

        XElement EnTete(int colonne, string texte) =>
            Cellule(new CaseTableau(grille[colonne], new Marges(9.07, 5.3, 9.07, 5.3), Fond: SaugeTeinte, Bas: CadreEpais,
                    Droite: colonne == derniere ? null : TraitFin),
                Paragraphe(new Para(), Texte(texte, bh)));

        XElement Contenu(int colonne, IEnumerable<XElement> paragraphes) =>
            Cellule(new CaseTableau(grille[colonne], bd, Droite: colonne == derniere ? null : TraitFin, Vertical: "top"), paragraphes.ToArray());

        var libelle = new Typo(10.67, Couleur: EncrePale);
        var retraitAssiduite = new[] { "Absences", "dont justifiées", "Retards" }.Max(l => Largeur(l, 10.67)) + 11.3;
        XElement Assiduite(string etiquette, string valeur, bool derniere) =>
            Paragraphe(new Para(Apres: derniere ? 0 : 4.2, Taquets: [new Taquet("left", retraitAssiduite)]),
                Texte(etiquette, libelle), Tabulation(), Texte(valeur, new Typo(11.2, Gras: true)));

        var observations = new List<XElement?>
        {
            Texte("OBSERVATIONS", new Typo(9.6, Gras: true, Espacement: 0.58)),
            Texte(" (décision de fin d'année)", new Typo(8.8, Couleur: EncrePale)),
        };
        var position = Largeur("OBSERVATIONS", 9.6, gras: true) + 12 * 0.58 + Largeur(" (décision de fin d'année)", 8.8);
        var taquets = new List<Taquet>();
        foreach (var choix in blocs.Observations)
        {
            position += 22.7;
            taquets.Add(new Taquet("left", position));
            observations.Add(Tabulation());
            observations.AddRange(Cocher(choix));
            position += LargeurCase(choix);
        }

        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(null, EnTete(0, "CONDUITE"), EnTete(1, "TABLEAU D'HONNEUR"), EnTete(2, "TRAVAIL"), EnTete(3, "ASSIDUITÉ")),
            Rangee(null,
                Contenu(0, DeuxColonnes(blocs.ConduiteGauche, blocs.ConduiteDroite)),
                Contenu(1, DeuxColonnes(blocs.HonneurGauche, blocs.HonneurDroite)),
                Contenu(2, DeuxColonnes(blocs.Travail, [])),
                Contenu(3,
                [
                    Assiduite("Absences", blocs.Absences, false),
                    Assiduite("dont justifiées", blocs.AbsencesJustifiees, false),
                    Assiduite("Retards", blocs.Retards, true),
                ])),
            Rangee(null,
                Cellule(new CaseTableau(grille.Sum(), bd, Colonnes: grille.Length, Haut: TraitFin),
                    Paragraphe(new Para(Taquets: taquets), observations.ToArray()))),
        ]);
    }

    /// <summary>Deux listes de cases côte à côte (comme les deux piles de la vue) : une ligne par rang, la seconde colonne
    /// calée sur un taquet après la plus longue case de la première.</summary>
    private static IEnumerable<XElement> DeuxColonnes(IReadOnlyList<CaseACocher> gauche, IReadOnlyList<CaseACocher> droite)
    {
        var lignes = Math.Max(gauche.Count, droite.Count);
        if (lignes == 0)
        {
            yield return Paragraphe(new Para());
            yield break;
        }

        var taquet = gauche.Count == 0 ? 0 : gauche.Max(LargeurCase) + 15.1;
        for (var i = 0; i < lignes; i++)
        {
            var contenu = new List<XElement?>();
            if (i < gauche.Count) contenu.AddRange(Cocher(gauche[i]));
            if (i < droite.Count)
            {
                contenu.Add(Tabulation());
                contenu.AddRange(Cocher(droite[i]));
            }

            yield return Paragraphe(new Para(Apres: i < lignes - 1 ? 4.2 : 0, Taquets: droite.Count > 0 ? [new Taquet("left", taquet)] : null),
                contenu.ToArray());
        }
    }

    /// <summary>☐ ou ☒ puis le libellé, en gras quand la case est cochée.</summary>
    private static IEnumerable<XElement> Cocher(CaseACocher choix)
    {
        yield return Texte(choix.Cochee ? "☒" : "☐", new Typo(12.67, Famille: PoliceCases));
        yield return Texte(" " + choix.Libelle, new Typo(11.2, Gras: choix.Cochee));
    }

    private static double LargeurCase(CaseACocher choix) => 12.67 * 0.9 + Largeur(" " + choix.Libelle, 11.2, choix.Cochee);

    /// <summary>⑥ Appréciation du chef d'établissement, signature et cachet : un cadre de hauteur fixe, le même sur chaque bulletin, sans visa
    /// des parents (RAPPORT.md §238). Colonnes de la vue : l'appréciation (le reste), la signature (200 px) et le cachet (158 px), à 11,3 px
    /// d'écart ; le cachet mesure 4 cm, la taille d'un vrai cachet posé à la main (RAPPORT.md §239). Sans cachet, sa case reste blanche.</summary>
    private static XElement Signatures(SignaturesDocumentBulletin signatures, Contexte contexte)
    {
        var grille = Grille(Reste, 211.3, 162);
        var lignes = signatures.AppreciationChef.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        var taille = TailleAjustee(lignes, grille[0] / 15.0 - 22.6, CorpsChef - 14);
        var cachet = contexte.Cachet is { } image
            ? Paragraphe(new Para("center"), Image(image, 150, 150, contexte.ProchainIdentifiant(), "Cachet de l'établissement"))
            : Paragraphe(new Para());

        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille.Sum(), new Marges(11.3, 4.5, 11.3, 4.5), Colonnes: 3, Fond: SaugeTeinte, Bas: TraitFin),
                    Paragraphe(new Para(), Texte("APPRÉCIATION DU CHEF D'ÉTABLISSEMENT", new Typo(9.6, Gras: true, Espacement: 0.58))))),
            RangeeExacte(CorpsChef,
                Cellule(new CaseTableau(grille[0], new Marges(11.3, 7, 11.3, 7), Vertical: "top"),
                    lignes.Select(l => Paragraphe(new Para(), Texte(l, new Typo(taille)))).ToArray()),
                Cellule(new CaseTableau(grille[1], new Marges(0, 0, 11.3, 7), Vertical: "bottom"),
                    Paragraphe(new Para(Apres: 94), Texte(signatures.Fonction, new Typo(12, Gras: true))),
                    Paragraphe(new Para(TraitHaut: new Bord(Encre, 0.8), EcartTrait: 3), Texte(signatures.Nom, new Typo(12, Couleur: EncreDouce)))),
                Cellule(new CaseTableau(grille[2], new Marges(4, 0, 4, 0)), cachet)),
        ]);
    }

    /// <summary>Hauteur du corps du cadre du chef d'établissement (px), comme à l'écran (42 mm) : la place d'un cachet de 4 cm et d'une
    /// signature à la main (RAPPORT.md §239).</summary>
    private const double CorpsChef = 158;

    /// <summary>Corps d'un texte qui doit tenir dans sa case (px) : 12,67 px, réduit par quarts de px jusqu'à 9,5 px tant que les lignes
    /// estimées dépassent la hauteur, comme TexteAjuste à l'écran ; au-delà, la ligne de hauteur exacte coupe la fin.</summary>
    private static double TailleAjustee(IReadOnlyList<string> lignes, double largeur, double hauteur, double depart = 12.67)
    {
        var taille = depart;
        while (taille > 9.5 && lignes.Sum(l => Lignes(l, taille, largeur)) * taille * 1.15 > hauteur)
        {
            taille = Math.Max(9.5, taille - 0.25);
        }

        return taille;
    }

    /// <summary>Pied de page Word : « Fait à …, le … », la version au centre, la page à droite, sous un filet clair.</summary>
    private static XElement Pied(PiedDocumentBulletin pied)
    {
        var typo = new Typo(10, Couleur: EncrePale);
        return new XElement(W + "ftr",
            new XAttribute(XNamespace.Xmlns + "w", W),
            Paragraphe(new Para(TraitHaut: new Bord(TraitLeger, 0.67), EcartTrait: 6.8,
                    Taquets: [new Taquet("center", Corps / 30.0), new Taquet("right", Corps / 15.0)]),
                Texte(pied.FaitA, typo), Tabulation(), Texte(pied.Version, typo), Tabulation(), Texte(pied.Page, typo)));
    }

    // =====================================================================================================
    // Espace libre : le bas du bulletin au même endroit sur chaque page, comme à l'écran
    // =====================================================================================================

    /// <summary>Espace libre sous les matières (px), que prennent les lignes vides du tableau (<see cref="LignesVides"/>), et échelle de
    /// la page : la hauteur du corps de page moins celle, estimée, de tout
    /// le bulletin (Arial : une ligne = 1,15 × le corps du texte), moins une marge de sécurité. Les cadres du bas (blocs, chef
    /// d'établissement) ont une hauteur fixe : ils tombent donc au même endroit sur chaque bulletin (RAPPORT.md §238). Sur une page
    /// trop chargée (beaucoup de matières), il n'y a plus d'espace et toute la page est réduite d'autant (<see cref="Comprimer"/>).</summary>
    private static (double Espace, double Echelle) Proportions(DocumentBulletin page)
    {
        var disponible = HauteurCorps - Securite;
        var hauteur = page.EstProfessionnel ? HauteurContenuProfessionnel(page) : HauteurContenu(page);
        return hauteur <= disponible ? (disponible - hauteur, 1) : (0, Math.Max(EchelleMin, disponible / hauteur));
    }

    /// <summary>Écart entre le tableau et les blocs (px) : celui des rangées de la vue.</summary>
    private const double EcartSousTableau = 8.3;

    /// <summary>Hauteur d'une ligne de matière d'une seule ligne de texte (px), comme dans <see cref="HauteurContenu"/>.</summary>
    private const double LigneVide = 7.2 + 12.67 * 1.15 + 0.7;

    /// <summary>Lignes vides posées sous les matières (RAPPORT.md §239) : le nombre de lignes le plus proche de ce que l'espace libre
    /// contient, toutes de même hauteur (entre une demi-ligne et une ligne et demie), pour que le tableau descende jusqu'aux blocs du bas
    /// comme à l'écran (PanneauLignesRemplies). Arrondi au plus proche et non par défaut : avec moins d'une ligne de place (12 matières en
    /// pro), une ligne un peu plus basse vaut mieux qu'un blanc. Moins d'une demi-ligne : aucune ligne, ce reste fait un petit blanc.</summary>
    private static (int Nombre, double Hauteur, double Reste) LignesVides(double espace, double ligne)
    {
        var nombre = (int)Math.Round(espace / ligne, MidpointRounding.AwayFromZero);
        return nombre > 0 ? (nombre, espace / nombre, 0) : (0, 0, espace);
    }

    /// <summary>Au-delà (une trentaine de matières), le texte deviendrait illisible : la page déborde plutôt.</summary>
    private const double EchelleMin = 0.7;

    /// <summary>Hauteur estimée de tout le bulletin, sans l'espace libre (px).</summary>
    private static double HauteurContenu(DocumentBulletin page)
    {
        static double L(double taille) => taille * 1.15;

        var entete = page.Entete;
        var centre = Corps / 15.0 - 87 - ColonneDroiteEntete;
        var mentions = (entete.AUneLignePays ? L(12) + 1.5 : 0)
                       + (entete.AUneLigneDevise ? Lignes(entete.LigneDevise, 9.5, centre) * L(9.5) + 1.5 : 0)
                       + (entete.LigneMinistere.Length > 0 ? Lignes(entete.LigneMinistere, 10.5, centre) * L(10.5) + 1.5 : 0)
                       + (entete.LigneDirection.Length > 0 ? Lignes(entete.LigneDirection, 10.5, centre) * L(10.5) + 1.5 : 0)
                       + 3 + Lignes(entete.NomEcole, 18, centre, gras: true) * L(18);
        var droite = L(9.07) + L(16.67) + 5 + entete.Coordonnees.Sum(c => Lignes(c, 10, ColonneDroiteEntete) * L(10));
        var hauteur = Math.Max(68, Math.Max(mentions, droite)) + 9.8 + 1.9;
        hauteur += 8.3 + L(18.67) + 2.3 + L(12) + 8.3;
        hauteur += Math.Max(80, 18 + L(14) + 2 * L(12.67) + 2 * 4.9) + 2.7;
        hauteur += 8.3;

        var tableau = page.Tableau;
        var titres = new[] { tableau.LibelleComposante1, tableau.LibelleComposante2, "APPRÉCIATION" };
        hauteur += 10.6 + (titres.Max(t => Lignes(t, 9.2, 74, gras: true)) + 1) * L(9.2) + 1.3;
        foreach (var ligne in tableau.Lignes)
        {
            var contenu = Math.Max(
                Math.Max(Lignes(ligne.Discipline, 12.67, 142.4) * L(12.67), Lignes(ligne.Appreciation, 11.73, 100.4) * L(11.73)),
                L(12.67) + (ligne.Rang.ExAequo ? L(8.27) : 0));
            hauteur += 7.2 + contenu + 0.7;
        }

        hauteur += (tableau.AUneConduite ? 5 : 4) * (7.2 + L(12.67) + 0.7) + 1.3;
        hauteur += EcartSousTableau;

        var blocs = page.Blocs;
        var lignesBlocs = new[]
        {
            Math.Max(blocs.ConduiteGauche.Count, blocs.ConduiteDroite.Count),
            Math.Max(blocs.HonneurGauche.Count, blocs.HonneurDroite.Count),
            blocs.Travail.Count,
            3,
        }.Max();
        // Une ligne de cases a la hauteur du symbole ☐ (LigneCase), plus haute qu'une ligne de texte.
        hauteur += 10.6 + L(9.2) + 1.3 + 11.4 + lignesBlocs * LigneCase + (lignesBlocs - 1) * 4.2 + 0.7 + 11.4 + LigneCase + 1.3;
        hauteur += 8.3;

        // Cadre du chef d'établissement : sa ligne de titre et son corps de hauteur fixe.
        hauteur += 9 + L(9.6) + 0.7 + CorpsChef + 1.3;

        return hauteur;
    }

    /// <summary>Nombre de lignes qu'occupe un texte dans une largeur donnée (estimation) : les mots passent à la ligne entiers, comme
    /// dans Word, chacun compté 5 % plus large par prudence. Dans une colonne étroite, un simple « largeur totale ÷ largeur de la
    /// colonne » oubliait la place perdue en bout de ligne (RAPPORT.md §238).</summary>
    private static int Lignes(string texte, double taille, double largeurDisponible, bool gras = false)
    {
        largeurDisponible = Math.Max(1, largeurDisponible);
        var espace = Largeur(" ", taille, gras);
        var lignes = 0;
        foreach (var paragraphe in (texte ?? string.Empty).Split('\n'))
        {
            lignes++;
            var position = 0.0;
            foreach (var mot in paragraphe.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var largeur = Largeur(mot, taille, gras) * 1.05;
                if (position > 0 && position + espace + largeur > largeurDisponible)
                {
                    lignes++;
                    position = 0;
                }

                position += (position > 0 ? espace : 0) + largeur;
                for (; position > largeurDisponible; position -= largeurDisponible) lignes++; // mot plus long que la ligne : coupé
            }
        }

        return lignes;
    }

    /// <summary>Largeur approchée d'un texte en Arial (px), d'après les chasses moyennes de la police : sert à placer les
    /// taquets et à estimer les retours à la ligne.</summary>
    private static double Largeur(string texte, double taille, bool gras = false)
    {
        double em = 0;
        foreach (var caractere in texte)
        {
            em += caractere switch
            {
                ' ' or ' ' => 0.278,
                'i' or 'j' or 'l' or 'î' or 'ï' or '\'' or '’' or '.' or ',' or ':' or ';' or '|' => 0.24,
                'f' or 't' or 'I' or '(' or ')' or '/' => 0.29,
                'r' => 0.34,
                'm' or 'M' => 0.84,
                'w' => 0.73,
                'W' => 0.95,
                _ when char.IsDigit(caractere) => 0.56,
                _ when char.IsUpper(caractere) => 0.70,
                _ => 0.54,
            };
        }

        return em * taille * (gras ? 1.06 : 1);
    }

    // =====================================================================================================
    // Briques Word : texte, paragraphes, tableaux, images
    // =====================================================================================================

    /// <summary>Mise en forme d'un texte : corps en px (comme la vue), gras, couleur, espacement des lettres en px, exposant.</summary>
    private sealed record Typo(double Taille, bool Gras = false, string Couleur = Encre, double Espacement = 0, bool Exposant = false, string? Famille = null);

    private sealed record Taquet(string Type, double Position);

    private sealed record Bord(string Couleur, double Epaisseur);

    /// <summary>Mise en forme d'un paragraphe (px) : alignement, espaces avant / après, interligne exact, taquets, retraits,
    /// filet au-dessus.</summary>
    private sealed record Para(
        string Alignement = "left",
        double Avant = 0,
        double Apres = 0,
        double? Interligne = null,
        IReadOnlyList<Taquet>? Taquets = null,
        double RetraitGauche = 0,
        double Suspendu = 0,
        double RetraitDroit = 0,
        Bord? TraitHaut = null,
        double EcartTrait = 0);

    private sealed record Marges(double Gauche, double Haut, double Droite, double Bas)
    {
        public static readonly Marges Aucune = new(0, 0, 0, 0);
    }

    private sealed record Cadre(Bord? Haut = null, Bord? Gauche = null, Bord? Bas = null, Bord? Droite = null)
    {
        public static Cadre Tout(Bord bord) => new(bord, bord, bord, bord);
    }

    private enum Fusion
    {
        Aucune,
        Debut,
        Suite,
    }

    /// <summary>Une case de tableau : largeur (twips), marges intérieures, fusion, fond, filets, alignement vertical.</summary>
    private sealed record CaseTableau(
        int Largeur,
        Marges Marges,
        int Colonnes = 1,
        string? Fond = null,
        Bord? Haut = null,
        Bord? Bas = null,
        Bord? Droite = null,
        string Vertical = "center",
        Fusion FusionVerticale = GenerateurWordBulletins.Fusion.Aucune);

    private static XElement Texte(string texte, Typo typo) =>
        new(W + "r",
            new XElement(W + "rPr",
                typo.Famille is null ? null : new XElement(W + "rFonts",
                    new XAttribute(W + "ascii", typo.Famille), new XAttribute(W + "hAnsi", typo.Famille),
                    new XAttribute(W + "eastAsia", typo.Famille), new XAttribute(W + "cs", typo.Famille)),
                typo.Gras ? new XElement(W + "b") : null,
                typo.Gras ? new XElement(W + "bCs") : null,
                new XElement(W + "color", Valeur(typo.Couleur)),
                typo.Espacement > 0 ? new XElement(W + "spacing", Valeur(Twips(typo.Espacement))) : null,
                new XElement(W + "sz", Valeur(DemiPoints(typo.Taille))),
                new XElement(W + "szCs", Valeur(DemiPoints(typo.Taille))),
                typo.Exposant ? new XElement(W + "vertAlign", Valeur("superscript")) : null),
            new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), SansCaracteresInterdits(texte)));

    /// <summary>Retire les caractères de contrôle interdits en XML (un saut de ligne vertical collé dans une appréciation…) :
    /// sans cela, l'écriture du fichier échouerait pour un caractère invisible.</summary>
    private static string SansCaracteresInterdits(string texte) =>
        texte.All(c => XmlConvert.IsXmlChar(c) || char.IsSurrogate(c))
            ? texte
            : new string(texte.Where(c => XmlConvert.IsXmlChar(c) || char.IsSurrogate(c)).ToArray());

    private static XElement Tabulation() => new(W + "r", new XElement(W + "tab"));

    private static XElement Paragraphe(Para para, params XElement?[] contenu) =>
        new(W + "p", ProprietesParagraphe(para), contenu);

    /// <summary>Un paragraphe vide d'une hauteur exacte : l'écart entre deux blocs (Word colle deux tableaux qui se suivent).</summary>
    private static XElement Espace(double hauteur) => new(W + "p", ProprietesParagraphe(new Para(Interligne: hauteur)));

    private static XElement ProprietesParagraphe(Para para, XElement? section = null) =>
        new(W + "pPr",
            para.TraitHaut is { } trait
                ? new XElement(W + "pBdr", new XElement(W + "top",
                    Valeur("single"), new XAttribute(W + "sz", Huitiemes(trait.Epaisseur)),
                    new XAttribute(W + "space", (int)Math.Round(para.EcartTrait * 0.75)), new XAttribute(W + "color", trait.Couleur)))
                : null,
            para.Taquets is { Count: > 0 } taquets
                ? new XElement(W + "tabs", taquets.Select(t => new XElement(W + "tab", Valeur(t.Type), new XAttribute(W + "pos", Twips(t.Position)))))
                : null,
            new XElement(W + "spacing",
                new XAttribute(W + "before", Twips(para.Avant)),
                new XAttribute(W + "after", Twips(para.Apres)),
                new XAttribute(W + "line", para.Interligne is { } interligne ? Twips(interligne) : 240),
                new XAttribute(W + "lineRule", para.Interligne is null ? "auto" : "exact")),
            para.RetraitGauche > 0 || para.RetraitDroit > 0
                ? new XElement(W + "ind",
                    new XAttribute(W + "left", Twips(para.RetraitGauche)),
                    new XAttribute(W + "right", Twips(para.RetraitDroit)),
                    para.Suspendu > 0 ? new XAttribute(W + "hanging", Twips(para.Suspendu)) : null)
                : null,
            new XElement(W + "jc", Valeur(para.Alignement)),
            section);

    /// <summary>Largeurs de colonnes (px → twips) ; <see cref="Reste"/> prend ce qui reste de la largeur du corps.</summary>
    private static int[] Grille(params double[] colonnes)
    {
        var grille = colonnes.Select(c => c == Reste ? 0 : Twips(c)).ToArray();
        var reste = Array.IndexOf(colonnes, Reste);
        if (reste >= 0) grille[reste] = Corps - grille.Sum();
        return grille;
    }

    private const double Reste = -1;

    private static XElement Table(int[] grille, Cadre cadre, IEnumerable<XElement> rangees) =>
        new(W + "tbl",
            new XElement(W + "tblPr",
                new XElement(W + "tblW", new XAttribute(W + "w", grille.Sum()), new XAttribute(W + "type", "dxa")),
                new XElement(W + "tblInd", new XAttribute(W + "w", 0), new XAttribute(W + "type", "dxa")),
                new XElement(W + "tblBorders",
                    Filet("top", cadre.Haut, true), Filet("left", cadre.Gauche, true), Filet("bottom", cadre.Bas, true),
                    Filet("right", cadre.Droite, true), Filet("insideH", null, true), Filet("insideV", null, true)),
                new XElement(W + "tblLayout", new XAttribute(W + "type", "fixed")),
                new XElement(W + "tblCellMar", Marge("top", 0), Marge("left", 0), Marge("bottom", 0), Marge("right", 0))),
            new XElement(W + "tblGrid", grille.Select(g => new XElement(W + "gridCol", new XAttribute(W + "w", g)))),
            rangees);

    /// <summary>Une ligne de tableau, jamais coupée entre deux pages ; <paramref name="hauteurMin"/> en px.</summary>
    private static XElement Rangee(double? hauteurMin, params XElement[] cellules) =>
        new(W + "tr",
            new XElement(W + "trPr",
                new XElement(W + "cantSplit"),
                hauteurMin is { } hauteur
                    ? new XElement(W + "trHeight", Valeur(Twips(hauteur)), new XAttribute(W + "hRule", "atLeast"))
                    : null),
            cellules);

    /// <summary>Une ligne de hauteur exacte (px) : le cadre ne grandit jamais, quel que soit le texte (RAPPORT.md §238).</summary>
    private static XElement RangeeExacte(double hauteur, params XElement[] cellules)
    {
        var rangee = Rangee(hauteur, cellules);
        rangee.Element(W + "trPr")!.Element(W + "trHeight")!.SetAttributeValue(W + "hRule", "exact");
        return rangee;
    }

    private static XElement Cellule(CaseTableau c, params XElement?[] contenu)
    {
        var paragraphes = contenu.Where(e => e is not null).ToArray();
        return new XElement(W + "tc",
            new XElement(W + "tcPr",
                new XElement(W + "tcW", new XAttribute(W + "w", c.Largeur), new XAttribute(W + "type", "dxa")),
                c.Colonnes > 1 ? new XElement(W + "gridSpan", Valeur(c.Colonnes)) : null,
                c.FusionVerticale switch
                {
                    Fusion.Debut => new XElement(W + "vMerge", Valeur("restart")),
                    Fusion.Suite => new XElement(W + "vMerge"),
                    _ => null,
                },
                c.Haut is null && c.Bas is null && c.Droite is null
                    ? null
                    : new XElement(W + "tcBorders", Filet("top", c.Haut), Filet("bottom", c.Bas), Filet("right", c.Droite)),
                c.Fond is null
                    ? null
                    : new XElement(W + "shd", Valeur("clear"), new XAttribute(W + "color", "auto"), new XAttribute(W + "fill", c.Fond)),
                new XElement(W + "tcMar",
                    Marge("top", c.Marges.Haut), Marge("left", c.Marges.Gauche), Marge("bottom", c.Marges.Bas), Marge("right", c.Marges.Droite)),
                new XElement(W + "vAlign", Valeur(c.Vertical))),
            paragraphes.Length > 0 ? paragraphes : [Paragraphe(new Para())]);
    }

    /// <summary>Un filet (épaisseur en px) ; null : rien (la case hérite du tableau), ou « aucun » pour le cadre du tableau.</summary>
    private static XElement? Filet(string cote, Bord? bord, bool explicite = false) =>
        bord is null
            ? explicite ? new XElement(W + cote, Valeur("nil")) : null
            : new XElement(W + cote, Valeur("single"), new XAttribute(W + "sz", Huitiemes(bord.Epaisseur)),
                new XAttribute(W + "space", 0), new XAttribute(W + "color", bord.Couleur));

    private static XElement Marge(string cote, double px) =>
        new(W + cote, new XAttribute(W + "w", Twips(px)), new XAttribute(W + "type", "dxa"));

    /// <summary>Image PNG dans le texte (taille en px).</summary>
    private static XElement Image(string relation, double largeur, double hauteur, int identifiant, string nom)
    {
        var cx = (long)Math.Round(largeur * 9525);
        var cy = (long)Math.Round(hauteur * 9525);
        return new XElement(W + "r",
            new XElement(W + "drawing",
                new XElement(Wp + "inline",
                    new XAttribute("distT", 0), new XAttribute("distB", 0), new XAttribute("distL", 0), new XAttribute("distR", 0),
                    new XElement(Wp + "extent", new XAttribute("cx", cx), new XAttribute("cy", cy)),
                    new XElement(Wp + "effectExtent", new XAttribute("l", 0), new XAttribute("t", 0), new XAttribute("r", 0), new XAttribute("b", 0)),
                    new XElement(Wp + "docPr", new XAttribute("id", identifiant), new XAttribute("name", nom)),
                    new XElement(Wp + "cNvGraphicFramePr", new XElement(A + "graphicFrameLocks", new XAttribute("noChangeAspect", 1))),
                    new XElement(A + "graphic",
                        new XElement(A + "graphicData", new XAttribute("uri", "http://schemas.openxmlformats.org/drawingml/2006/picture"),
                            new XElement(Pic + "pic",
                                new XElement(Pic + "nvPicPr",
                                    new XElement(Pic + "cNvPr", new XAttribute("id", 0), new XAttribute("name", nom)),
                                    new XElement(Pic + "cNvPicPr")),
                                new XElement(Pic + "blipFill",
                                    new XElement(A + "blip", new XAttribute(R + "embed", relation)),
                                    new XElement(A + "stretch", new XElement(A + "fillRect"))),
                                new XElement(Pic + "spPr",
                                    new XElement(A + "xfrm",
                                        new XElement(A + "off", new XAttribute("x", 0), new XAttribute("y", 0)),
                                        new XElement(A + "ext", new XAttribute("cx", cx), new XAttribute("cy", cy))),
                                    new XElement(A + "prstGeom", new XAttribute("prst", "rect"), new XElement(A + "avLst")))))))));
    }

    private static XAttribute Valeur(object valeur) => new(W + "val", valeur);

    private static int Twips(double px) => (int)Math.Round(px * 15);

    private static int DemiPoints(double px) => (int)Math.Round(px * 1.5);

    /// <summary>Épaisseur d'un filet en huitièmes de point (unité de Word), au moins 2.</summary>
    private static int Huitiemes(double px) => Math.Max(2, (int)Math.Round(px * 6));

    // =====================================================================================================
    // Le paquet : parties, relations, styles
    // =====================================================================================================

    /// <summary>Identifiants des images et des pieds de page du paquet ; un pied par texte distinct (les élèves d'une classe
    /// partagent le même « Fait à …, le … »).</summary>
    private sealed class Contexte(ImagesBulletinWord images)
    {
        private int _identifiant;

        public string? Logo { get; } = images.Logo is { Length: > 0 } ? "rIdLogo" : null;

        public string? Cachet { get; } = images.Cachet is { Length: > 0 } ? "rIdCachet" : null;

        public List<(string Id, PiedDocumentBulletin Pied)> Pieds { get; } = [];

        public int ProchainIdentifiant() => ++_identifiant;

        /// <summary>Les propriétés de section d'une page : A4, marges de la vue, son pied de page, nouvelle page.</summary>
        public XElement Section(PiedDocumentBulletin pied)
        {
            var id = Pieds.FirstOrDefault(p => p.Pied == pied).Id;
            if (id is null)
            {
                id = $"rIdPied{Pieds.Count + 1}";
                Pieds.Add((id, pied));
            }

            return new XElement(W + "sectPr",
                new XElement(W + "footerReference", new XAttribute(W + "type", "default"), new XAttribute(R + "id", id)),
                new XElement(W + "type", Valeur("nextPage")),
                new XElement(W + "pgSz", new XAttribute(W + "w", PageLargeur), new XAttribute(W + "h", PageHauteur)),
                new XElement(W + "pgMar",
                    new XAttribute(W + "top", MargeHaut), new XAttribute(W + "right", MargeCote), new XAttribute(W + "bottom", MargeBas),
                    new XAttribute(W + "left", MargeCote), new XAttribute(W + "header", 0), new XAttribute(W + "footer", DistancePied),
                    new XAttribute(W + "gutter", 0)),
                new XElement(W + "cols", new XAttribute(W + "space", 708)),
                new XElement(W + "docGrid", new XAttribute(W + "linePitch", 360)));
        }
    }

    private static string NomPartiePied(string id) => $"footer{id["rIdPied".Length..]}.xml";

    private static XElement TypesDeContenu(Contexte contexte) =>
        new(Ct + "Types",
            new XElement(Ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
            new XElement(Ct + "Default", new XAttribute("Extension", "png"), new XAttribute("ContentType", "image/png")),
            Remplacement("/word/document.xml", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"),
            Remplacement("/word/styles.xml", "application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"),
            Remplacement("/word/settings.xml", "application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml"),
            contexte.Pieds.Select(p => Remplacement($"/word/{NomPartiePied(p.Id)}", "application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml")),
            Remplacement("/docProps/core.xml", "application/vnd.openxmlformats-package.core-properties+xml"),
            Remplacement("/docProps/app.xml", "application/vnd.openxmlformats-officedocument.extended-properties+xml"));

    private static XElement Remplacement(string partie, string type) =>
        new(Ct + "Override", new XAttribute("PartName", partie), new XAttribute("ContentType", type));

    private static XElement Relations(params (string Id, string Type, string Cible)[] relations) =>
        new(Rel + "Relationships", relations.Select(r => new XElement(Rel + "Relationship",
            new XAttribute("Id", r.Id),
            new XAttribute("Type", r.Type.StartsWith("http", StringComparison.Ordinal) ? r.Type : TypesRelations + r.Type),
            new XAttribute("Target", r.Cible))));

    private static XElement RelationsDocument(Contexte contexte)
    {
        var relations = new List<(string, string, string)>
        {
            ("rIdStyles", "styles", "styles.xml"),
            ("rIdReglages", "settings", "settings.xml"),
        };
        relations.AddRange(contexte.Pieds.Select(p => (p.Id, "footer", NomPartiePied(p.Id))));
        if (contexte.Logo is { } logo) relations.Add((logo, "image", "media/logo.png"));
        if (contexte.Cachet is { } cachet) relations.Add((cachet, "image", "media/cachet.png"));
        return Relations(relations.ToArray());
    }

    private static XElement ProprietesCoeur(string titre, DateTime creation)
    {
        XNamespace cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
        XNamespace dc = "http://purl.org/dc/elements/1.1/";
        XNamespace dcterms = "http://purl.org/dc/terms/";
        XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";
        return new XElement(cp + "coreProperties",
            new XAttribute(XNamespace.Xmlns + "cp", cp),
            new XAttribute(XNamespace.Xmlns + "dc", dc),
            new XAttribute(XNamespace.Xmlns + "dcterms", dcterms),
            new XAttribute(XNamespace.Xmlns + "xsi", xsi),
            new XElement(dc + "title", titre),
            new XElement(dc + "creator", "GenieSoft"),
            new XElement(dcterms + "created", new XAttribute(xsi + "type", "dcterms:W3CDTF"),
                creation.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)));
    }

    /// <summary>Police, corps (9,5 pt = 12,67 px) et couleur de l'encre par défaut ; aucun espace automatique entre paragraphes.</summary>
    private static XElement Styles() =>
        new(W + "styles",
            new XAttribute(XNamespace.Xmlns + "w", W),
            new XElement(W + "docDefaults",
                new XElement(W + "rPrDefault", new XElement(W + "rPr",
                    new XElement(W + "rFonts",
                        new XAttribute(W + "ascii", Police), new XAttribute(W + "hAnsi", Police),
                        new XAttribute(W + "eastAsia", Police), new XAttribute(W + "cs", Police)),
                    new XElement(W + "color", Valeur(Encre)),
                    new XElement(W + "sz", Valeur(DemiPoints(12.67))),
                    new XElement(W + "szCs", Valeur(DemiPoints(12.67))),
                    new XElement(W + "lang", Valeur("fr-FR")))),
                new XElement(W + "pPrDefault", new XElement(W + "pPr",
                    new XElement(W + "spacing", new XAttribute(W + "after", 0), new XAttribute(W + "line", 240), new XAttribute(W + "lineRule", "auto"))))),
            new XElement(W + "style", new XAttribute(W + "type", "paragraph"), new XAttribute(W + "default", 1), new XAttribute(W + "styleId", "Normal"),
                new XElement(W + "name", Valeur("Normal")),
                new XElement(W + "qFormat")),
            new XElement(W + "style", new XAttribute(W + "type", "table"), new XAttribute(W + "default", 1), new XAttribute(W + "styleId", "TableNormal"),
                new XElement(W + "name", Valeur("Normal Table")),
                new XElement(W + "uiPriority", Valeur(99)),
                new XElement(W + "semiHidden"),
                new XElement(W + "unhideWhenUsed"),
                new XElement(W + "tblPr",
                    new XElement(W + "tblInd", new XAttribute(W + "w", 0), new XAttribute(W + "type", "dxa")),
                    new XElement(W + "tblCellMar", Marge("top", 0), Marge("left", 0), Marge("bottom", 0), Marge("right", 0)))));

    /// <summary>Mode de compatibilité Word 2013 et suivants : le cadre des tableaux s'aligne sur la marge, comme sur l'écran.</summary>
    private static XElement Reglages() =>
        new(W + "settings",
            new XAttribute(XNamespace.Xmlns + "w", W),
            new XElement(W + "defaultTabStop", Valeur(709)),
            new XElement(W + "characterSpacingControl", Valeur("doNotCompress")),
            new XElement(W + "compat",
                new XElement(W + "compatSetting",
                    new XAttribute(W + "name", "compatibilityMode"),
                    new XAttribute(W + "uri", "http://schemas.microsoft.com/office/word"),
                    new XAttribute(W + "val", 15))));

    private static void AjouterXml(ZipArchive zip, string chemin, XElement racine)
    {
        var entree = zip.CreateEntry(chemin, CompressionLevel.Optimal);
        using var flux = entree.Open();
        using var ecrivain = XmlWriter.Create(flux, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), racine).Save(ecrivain);
    }

    private static void AjouterOctets(ZipArchive zip, string chemin, byte[] contenu)
    {
        var entree = zip.CreateEntry(chemin, CompressionLevel.Optimal);
        using var flux = entree.Open();
        flux.Write(contenu);
    }
}

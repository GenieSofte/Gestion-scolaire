using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Mise en page « Formation professionnelle » de l'export Word (RAPPORT.md §119), d'après la maquette
/// <c>PLAN/Bulletin/maquettes/maquette-formation-pro.png</c> et la vue <c>DocumentBulletinProView</c> : en-tête centré, identité en
/// trois colonnes avec les deux moyennes, tableau des matières (coefficient, moyenne, points) et ses totaux détaillés, appréciations
/// en cases à cocher, observation et cachet. Mêmes briques que <see cref="GenerateurWordBulletins"/> (partagées par la classe
/// partielle) : seule la composition de la page change.
/// </summary>
public static partial class GenerateurWordBulletins
{
    private static IReadOnlyList<XElement> PageProfessionnelle(DocumentBulletin page, Contexte contexte)
    {
        var (espace, echelle) = Proportions(page);
        var vides = LignesVides(espace, LigneVidePro);
        var blocs = new List<XElement>
        {
            EnteteProfessionnel(page.Entete, contexte),
            Paragraphe(new Para("center", Avant: 9),
                Texte(page.Titre, new Typo(22, Gras: true, Couleur: SaugeFonce, Espacement: 5))),
            Paragraphe(new Para("center", Avant: 2.5, Apres: 9),
                Texte(page.SousTitre, new Typo(13, Couleur: EncrePale, Espacement: 0.8))),
            IdentiteProfessionnelle(page),
            Espace(9),
            // Le reste de la page va dans les lignes vides du tableau : le cadre du bas, de hauteur fixe, tombe au même endroit sur chaque
            // bulletin (RAPPORT.md §238, §239).
            TableauProfessionnel(page.Tableau, vides.Nombre, vides.Hauteur),
            Espace(EcartSousTableauPro + vides.Reste),
            AppreciationsProfessionnelles(page, contexte),
        };

        if (echelle < 1)
        {
            Comprimer(blocs, echelle);
        }

        return blocs;
    }

    /// <summary>① Logo à gauche ; au centre les lignes du modèle, le nom de l'école entre guillemets, puis le lieu et le téléphone, un par
    /// ligne, sans e-mail ni agrément (RAPPORT.md §238, §239) ; filet clair dessous.</summary>
    private static XElement EnteteProfessionnel(EnteteDocumentBulletin entete, Contexte contexte)
    {
        var grille = Grille(87, 530, Reste);
        var basDeCase = new Marges(0, 0, 0, 10);

        var centre = new List<XElement?>();
        foreach (var ligne in entete.Lignes)
        {
            centre.Add(Paragraphe(new Para("center"), Texte(ligne, new Typo(14.5, Gras: true, Espacement: 1.2))));
        }

        centre.Add(Paragraphe(new Para("center", Avant: 2),
            Texte($"« {entete.NomEcole} »", new Typo(22, Gras: true, Couleur: SaugeFonce, Espacement: 3))));
        centre.AddRange(entete.Coordonnees.Select(c => Paragraphe(new Para("center"), Texte(c, new Typo(11, Couleur: EncreDouce)))));

        return Table(grille, new Cadre(Bas: new Bord(TraitLeger, 0.67)),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille[0], basDeCase, Vertical: "top"),
                    contexte.Logo is { } logo
                        ? Paragraphe(new Para(), Image(logo, 68, 68, contexte.ProchainIdentifiant(), "Logo de l'école"))
                        : Paragraphe(new Para("center"), Texte("LOGO", new Typo(10, Gras: true, Couleur: EncrePale, Espacement: 1.4)))),
                Cellule(new CaseTableau(grille[1], basDeCase), centre.ToArray()),
                Cellule(new CaseTableau(grille[2], basDeCase), Paragraphe(new Para()))),
        ]);
    }

    /// <summary>③ Matricule, nom, prénom ; section, période, année ; et les deux moyennes sur fond vert pâle.</summary>
    private static XElement IdentiteProfessionnelle(DocumentBulletin page)
    {
        var identite = page.Identite;
        var grille = Grille(262, 241, Reste);
        var libelle = new Typo(11.5, Couleur: EncrePale);
        var valeur = new Typo(13.5, Gras: true);
        var marges = new Marges(12, 10, 12, 10);

        static double Retrait(Typo typo, params string[] libelles) => libelles.Max(l => Largeur(l, typo.Taille)) + 12;

        XElement Ligne(string etiquette, string texte, Typo typoValeur, double retrait, bool derniere) =>
            Paragraphe(new Para(Apres: derniere ? 0 : 6, RetraitGauche: retrait, Suspendu: retrait),
                Texte(etiquette, libelle), Tabulation(), Texte(texte, typoValeur));

        var retraitGauche = Retrait(libelle, "Matricule", "Nom", "Prénom");
        var retraitMilieu = Retrait(libelle, "Section", "Période", "Année scolaire");
        var nom = new Typo(15, Gras: true, Espacement: 0.3);
        var etiquetteResultat = new Typo(9.07, Gras: true, Couleur: SaugeFonce, Espacement: 0.9);
        var resultat = new Marges(11.3, 6, 11.3, 6);

        XElement Moyenne(string etiquette, string valeurMoyenne, bool derniere) =>
            Cellule(new CaseTableau(grille[2], resultat, Fond: SaugeTeinte, Bas: derniere ? null : TraitFin),
                Paragraphe(new Para(), Texte(etiquette, etiquetteResultat)),
                Paragraphe(new Para("right"),
                    Texte(valeurMoyenne, new Typo(22, Gras: true)), Texte(" / 20", new Typo(11.33, Couleur: EncrePale))));

        var tableau = page.Tableau;
        var avecRang = !identite.Rang.EstAucun;
        var petit = new Typo(11.33, Couleur: EncrePale);
        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(48,
                Cellule(new CaseTableau(grille[0], marges, Droite: TraitFin, FusionVerticale: Fusion.Debut),
                    Ligne("Matricule", identite.Matricule, valeur, retraitGauche, false),
                    Ligne("Nom", identite.Nom, nom, retraitGauche, false),
                    Ligne("Prénom", identite.Prenom, nom, retraitGauche, true)),
                Cellule(new CaseTableau(grille[1], marges, Droite: CadreEpais, FusionVerticale: Fusion.Debut),
                    Ligne("Section", identite.Classe, valeur, retraitMilieu, false),
                    Ligne("Période", identite.Periode, valeur, retraitMilieu, false),
                    Ligne("Année scolaire", page.Entete.AnneeScolaire, valeur, retraitMilieu, true)),
                Moyenne(tableau.LibelleMoyennePeriodeCourt, tableau.MoyennePeriode, false)),
            Rangee(48,
                Cellule(new CaseTableau(grille[0], Marges.Aucune, Droite: TraitFin, FusionVerticale: Fusion.Suite)),
                Cellule(new CaseTableau(grille[1], Marges.Aucune, Droite: CadreEpais, FusionVerticale: Fusion.Suite)),
                Moyenne("MOYENNE ANNUELLE", tableau.MoyenneAnnuelle, !avecRang)),
            .. (avecRang
                ? [Rangee(40,
                    Cellule(new CaseTableau(grille[0], Marges.Aucune, Droite: TraitFin, FusionVerticale: Fusion.Suite)),
                    Cellule(new CaseTableau(grille[1], Marges.Aucune, Droite: CadreEpais, FusionVerticale: Fusion.Suite)),
                    Cellule(new CaseTableau(grille[2], resultat, Fond: SaugeTeinte),
                        Paragraphe(new Para(), Texte("RANG", etiquetteResultat)),
                        Paragraphe(new Para("right"),
                            Texte(identite.Rang.Nombre, new Typo(22, Gras: true)),
                            Texte(identite.Rang.Suffixe, new Typo(22, Gras: true, Exposant: true)),
                            Texte(" / ", petit), Texte(identite.Effectif, petit))))]
                : Array.Empty<XElement>()),
        ]);
    }

    /// <summary>④ Tableau des matières (colonnes de 330, 85, 145 px et le reste), les lignes vides qui le prolongent jusqu'au cadre du bas
    /// (<paramref name="vides"/> lignes de <paramref name="hauteurVide"/> px), puis TOTAL et les deux moyennes avec leur calcul.</summary>
    private static XElement TableauProfessionnel(TableauDocumentBulletin tableau, int vides, double hauteurVide)
    {
        var grille = Grille(330, 85, 145, Reste);
        var derniere = grille.Length - 1;
        var rangees = new List<XElement>();

        var th = new Typo(9.6, Gras: true, Espacement: 0.3);
        var sousTitre = new Typo(8.53, Couleur: EncrePale, Espacement: 0.09);
        XElement EnTete(int colonne, string texte, string? detail = null, string alignement = "center") =>
            Cellule(new CaseTableau(grille[colonne], new Marges(8.3, 6, 8.3, 6),
                    Fond: SaugeTeinte, Bas: CadreEpais, Droite: colonne == derniere ? null : TraitFin),
                Paragraphe(new Para(alignement), Texte(texte, th)),
                detail is null ? null : Paragraphe(new Para(alignement), Texte(detail, sousTitre)));

        rangees.Add(Rangee(null,
            EnTete(0, "MATIÈRES", alignement: "left"),
            EnTete(1, "COEFF."),
            EnTete(2, tableau.LibelleComposante1, tableau.SousTitreNotes),
            EnTete(3, "POINTS", "moyenne × coeff.")));

        var td = new Marges(8.3, 4.6, 8.3, 4.6);
        var normal = new Typo(13.2);
        var gras = new Typo(13.2, Gras: true);
        XElement Donnee(int colonne, params XElement?[] paragraphes) =>
            Cellule(new CaseTableau(grille[colonne], td, Bas: TraitFin, Droite: colonne == derniere ? null : TraitFin), paragraphes);

        foreach (var ligne in tableau.Lignes)
        {
            rangees.Add(Rangee(null,
                Donnee(0, Paragraphe(new Para(), Texte(ligne.Discipline, normal))),
                Donnee(1, Paragraphe(new Para("center"), Texte(ligne.Coefficient, normal))),
                Donnee(2, Paragraphe(new Para("right", RetraitDroit: 9), Texte(ligne.Moyenne, ligne.MoyenneNonClassee
                    ? new Typo(13.2, Gras: true, Couleur: EncreDouce, Espacement: 0.76)
                    : normal))),
                Donnee(3, Paragraphe(new Para("right", RetraitDroit: 9), Texte(ligne.Points, gras)))));
        }

        // Des lignes vides jusqu'au cadre du bas, comme sur un bulletin imprimé (RAPPORT.md §239).
        for (var i = 0; i < vides; i++)
        {
            rangees.Add(RangeeExacte(hauteurVide, [.. grille.Select((_, colonne) => Donnee(colonne))]));
        }

        var libelleTotal = new Typo(9.87, Gras: true, Espacement: 0.59);
        var pale = new Typo(11.5, Couleur: EncrePale);
        var surVingt = new Typo(10.67, Couleur: EncrePale);
        var encreFine = new Bord(Encre, 0.67);

        XElement Total(int colonne, int fusion, Bord? haut, Bord? bas, params XElement?[] paragraphes)
        {
            var largeur = grille.Skip(colonne).Take(fusion).Sum();
            var droite = colonne + fusion - 1 == derniere ? null : TraitFin;
            return Cellule(new CaseTableau(largeur, td, Colonnes: fusion, Fond: Creux, Haut: haut, Bas: bas, Droite: droite), paragraphes);
        }

        XElement Moyenne(string valeur, bool connue) => connue
            ? Paragraphe(new Para("right", RetraitDroit: 9), Texte(valeur, gras), Texte(" /20", surVingt))
            : Paragraphe(new Para("right", RetraitDroit: 9), Texte(LigneDocumentBulletin.Vide, pale));

        var hautTotal = CadreEpais;
        if (tableau.Conduite is { } conduite)
        {
            // Conduite automatique (note de conduite par défaut de l'école), grisée, juste au-dessus du TOTAL.
            rangees.Add(Rangee(null,
                Total(0, 1, CadreEpais, null, Paragraphe(new Para(), Texte(conduite.Discipline, libelleTotal))),
                Total(1, 1, CadreEpais, null, Paragraphe(new Para("center"), Texte(conduite.Coefficient, gras))),
                Total(2, 1, CadreEpais, null, Paragraphe(new Para("right", RetraitDroit: 9), Texte(conduite.Moyenne, normal))),
                Total(3, 1, CadreEpais, null, Paragraphe(new Para("right", RetraitDroit: 9), Texte(conduite.Points, gras)))));
            hautTotal = encreFine;
        }

        rangees.Add(Rangee(null,
            Total(0, 1, hautTotal, encreFine, Paragraphe(new Para(), Texte("TOTAL", libelleTotal))),
            Total(1, 1, hautTotal, encreFine, Paragraphe(new Para("center"), Texte(tableau.TotalCoefficients, gras))),
            Total(2, 1, hautTotal, encreFine, Paragraphe(new Para())),
            Total(3, 1, hautTotal, encreFine, Paragraphe(new Para("right", RetraitDroit: 9), Texte(tableau.TotalPoints, gras)))));

        rangees.Add(Rangee(null,
            Total(0, 1, null, TraitFin, Paragraphe(new Para(), Texte(tableau.LibelleMoyennePeriode, libelleTotal))),
            Total(1, 2, null, TraitFin, Paragraphe(new Para(), Texte(tableau.FormulePeriode, pale))),
            Total(3, 1, null, TraitFin, Moyenne(tableau.MoyennePeriode, tableau.MoyennePeriodeConnue))));

        rangees.Add(Rangee(null,
            Total(0, 1, null, null, Paragraphe(new Para(), Texte(tableau.LibelleMoyenneAnnuelle, libelleTotal))),
            Total(1, 2, null, null, Paragraphe(new Para(), Texte(tableau.FormuleAnnuelle, pale))),
            Total(3, 1, null, null, Moyenne(tableau.MoyenneAnnuelle, tableau.MoyenneAnnuelleConnue))));

        return Table(grille, Cadre.Tout(CadreEpais), rangees);
    }

    /// <summary>⑤ Appréciations (conduite, travail, décision, observation) à gauche ; cachet et signature à droite, dans une case
    /// fusionnée calée en haut. Un cadre de hauteur fixe (<see cref="CadrePro"/>), le même sur chaque bulletin, comme DocumentBulletinProView
    /// (RAPPORT.md §238) : chaque ligne de cases a la hauteur de tous ses libellés en gras, l'observation prend le reste. Sans cachet,
    /// sa place reste blanche.</summary>
    private static XElement AppreciationsProfessionnelles(DocumentBulletin page, Contexte contexte)
    {
        var blocs = page.Blocs;
        var signatures = page.Signatures;
        var grille = Grille(104, 351, Reste);
        var titre = new Typo(9.6, Gras: true, Espacement: 0.58);
        var enTete = new Marges(11.3, 5.3, 11.3, 5.3);
        var etiquette = new Marges(11.3, 9, 6, 9);
        var contenu = new Marges(11.3, 9, 11.3, 9);

        IEnumerable<XElement> Cases(IReadOnlyList<CaseACocher> choix)
        {
            for (var i = 0; i < choix.Count; i++)
            {
                if (i > 0)
                {
                    yield return Texte("    ", new Typo(11.8));
                }

                foreach (var element in Cocher(choix[i]))
                {
                    yield return element;
                }
            }
        }

        // Largeur utile de la colonne des cases (px) : sa largeur moins ses marges.
        var largeurCases = grille[1] / 15.0 - 22.6;
        XElement Ligne(string libelle, IReadOnlyList<CaseACocher> choix, XElement droite) =>
            Rangee(HauteurLigneCases(choix, largeurCases),
                Cellule(new CaseTableau(grille[0], etiquette, Bas: TraitFin, Droite: TraitFin), Paragraphe(new Para(), Texte(libelle, titre))),
                Cellule(new CaseTableau(grille[1], contenu, Bas: TraitFin, Droite: TraitFin), Paragraphe(new Para(), Cases(choix).ToArray())),
                droite);

        // Cachet (avec la signature posée dessus, pris en image sur la page), puis le filet, le nom et la fonction. Sans cachet, un
        // blanc de sa hauteur garde le nom en bas.
        var cachet = contexte.Cachet is { } image
            ? Paragraphe(new Para("center", Apres: 10), Image(image, 150, 150, contexte.ProchainIdentifiant(), "Cachet de l'établissement"))
            : Paragraphe(new Para(Interligne: 150, Apres: 10));

        // Calée en haut : calée en bas, cette case fusionnée était placée 13 px plus bas sur un bulletin sur deux par LibreOffice,
        // qui coupait alors la fonction (RAPPORT.md §238).
        XElement Droite(Fusion fusion, params XElement?[] paragraphes) =>
            Cellule(new CaseTableau(grille[2], new Marges(14, 0, 14, 10), FusionVerticale: fusion, Vertical: "top"), paragraphes);

        var hauteurObservation = HauteurObservationPro(blocs, largeurCases);
        var lignes = signatures.AppreciationChef.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        var taille = TailleAjustee(lignes, largeurCases, hauteurObservation - 18, depart: 13.2);

        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille[0] + grille[1], enTete, Colonnes: 2, Fond: SaugeTeinte, Bas: TraitFin, Droite: TraitFin),
                    Paragraphe(new Para(), Texte("APPRÉCIATIONS", titre))),
                Cellule(new CaseTableau(grille[2], enTete, Fond: SaugeTeinte, Bas: TraitFin),
                    Paragraphe(new Para(), Texte("CACHET ET SIGNATURE", titre)))),
            Ligne("CONDUITE", blocs.ConduiteComplete,
                Droite(Fusion.Debut,
                    cachet,
                    Paragraphe(new Para("center", TraitHaut: new Bord(Encre, 0.8), EcartTrait: 4),
                        Texte(signatures.Nom, new Typo(12.5, Gras: true))),
                    Paragraphe(new Para("center"), Texte(signatures.Fonction, new Typo(11.5, Couleur: EncreDouce))))),
            Ligne("TRAVAIL", blocs.Travail, Droite(Fusion.Suite)),
            Ligne("DÉCISION", blocs.Observations, Droite(Fusion.Suite)),
            RangeeExacte(hauteurObservation,
                Cellule(new CaseTableau(grille[0], etiquette, Droite: TraitFin, Vertical: "top"),
                    Paragraphe(new Para(), Texte("OBSERVATION", titre))),
                Cellule(new CaseTableau(grille[1], contenu, Droite: TraitFin, Vertical: "top"),
                    lignes.Select(l => Paragraphe(new Para(), Texte(l, new Typo(taille)))).ToArray()),
                Droite(Fusion.Suite)),
        ]);
    }

    /// <summary>Hauteur du cadre des appréciations et du cachet (px), comme à l'écran (64 mm) : la place d'un cachet de 4 cm (RAPPORT.md §239).</summary>
    private const double CadrePro = 240;

    /// <summary>Écart entre le tableau et le cadre du bas (px) : celui des rangées de la vue.</summary>
    private const double EcartSousTableauPro = 9;

    /// <summary>Hauteur d'une ligne de matière d'une seule ligne de texte (px), comme dans <see cref="HauteurContenuProfessionnel"/>.</summary>
    private const double LigneVidePro = 9.2 + 13.2 * 1.15 + 0.7;

    /// <summary>Hauteur d'une ligne de cases dans Word (px) : ☐ en Segoe UI Symbol à 12,67 px (1,33 fois le corps), arrondie au-dessus.</summary>
    private const double LigneCase = 17;

    /// <summary>Hauteur d'une ligne de cases (px) : ses marges et autant de lignes qu'il en faut quand tous les libellés sont en gras,
    /// pour qu'une autre case cochée ne la change jamais (RAPPORT.md §238).</summary>
    private static double HauteurLigneCases(IReadOnlyList<CaseACocher> choix, double largeur)
    {
        var separateur = Largeur("    ", 11.8);
        var lignes = 1;
        var position = 0.0;
        foreach (var largeurCase in choix.Select(c => (12.67 * 0.9 + Largeur(" " + c.Libelle, 11.2, gras: true)) * 1.1))
        {
            if (position > 0 && position + separateur + largeurCase > largeur)
            {
                lignes++;
                position = 0;
            }

            position += (position > 0 ? separateur : 0) + largeurCase;
        }

        return 18 + lignes * LigneCase;
    }

    /// <summary>Hauteur de la ligne « observation » (px) : le cadre moins ses filets, sa ligne de titre et les trois lignes de cases ;
    /// au moins une ligne de texte au plus petit corps.</summary>
    private static double HauteurObservationPro(BlocsDocumentBulletin blocs, double largeurCases) =>
        Math.Max(30, CadrePro - 2 * 1.33 - (10.6 + 9.6 * 1.15 + 0.67)
                     - new[] { blocs.ConduiteComplete, blocs.Travail, blocs.Observations }.Sum(c => HauteurLigneCases(c, largeurCases) + 0.67));

    /// <summary>Hauteur estimée de tout le bulletin « Formation professionnelle », sans l'espace libre (px).</summary>
    private static double HauteurContenuProfessionnel(DocumentBulletin page)
    {
        static double L(double taille) => taille * 1.15;

        var entete = page.Entete;
        var hauteur = Math.Max(
                          68,
                          entete.Lignes.Sum(l => Lignes(l, 14.5, 530, gras: true) * L(14.5)) + 2
                          + Lignes($"« {entete.NomEcole} »", 22, 530, gras: true) * L(22)
                          + entete.Coordonnees.Sum(c => Lignes(c, 11, 530) * L(11)))
                      + 10 + 0.7;
        hauteur += 9 + L(22) + 2.5 + L(13) + 9;
        hauteur += (page.Identite.Rang.EstAucun ? 2 : 3) * 48 + 2.7 + 9; // moyennes de la période et de l'année, puis le rang

        var tableau = page.Tableau;
        hauteur += 12 + 2 * L(9.6) + 1.3;
        foreach (var ligne in tableau.Lignes)
        {
            hauteur += 9.2 + Lignes(ligne.Discipline, 13.2, 314) * L(13.2) + 0.7;
        }

        hauteur += (tableau.AUneConduite ? 4 : 3) * (9.2 + L(13.2) + 0.7) + 1.3;
        return hauteur + EcartSousTableauPro + CadrePro;
    }
}

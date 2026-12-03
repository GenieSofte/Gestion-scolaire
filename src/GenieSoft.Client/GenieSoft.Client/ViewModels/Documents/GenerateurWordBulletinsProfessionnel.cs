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
        var (hauteurObservation, echelle) = ProportionsProfessionnelles(page);
        var blocs = new List<XElement>
        {
            EnteteProfessionnel(page.Entete, contexte),
            Paragraphe(new Para("center", Avant: 9),
                Texte(page.Titre, new Typo(22, Gras: true, Couleur: SaugeFonce, Espacement: 5))),
            Paragraphe(new Para("center", Avant: 2.5, Apres: 9),
                Texte(page.SousTitre, new Typo(13, Couleur: EncrePale, Espacement: 0.8))),
            IdentiteProfessionnelle(page),
            Espace(9),
            TableauProfessionnel(page.Tableau),
            Paragraphe(new Para(Avant: 2, Apres: 9),
                Texte(page.Tableau.Legende.Debut, new Typo(9.6, Couleur: EncrePale)),
                Texte(page.Tableau.Legende.Gras, new Typo(9.6, Gras: true, Couleur: EncreDouce)),
                Texte(page.Tableau.Legende.Fin, new Typo(9.6, Couleur: EncrePale))),
            AppreciationsProfessionnelles(page, hauteurObservation, contexte),
        };

        if (echelle < 1)
        {
            Comprimer(blocs, echelle);
        }

        return blocs;
    }

    /// <summary>① Logo à gauche ; au centre les lignes du modèle, le nom de l'école entre guillemets, les coordonnées et l'agrément ;
    /// filet clair dessous.</summary>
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
        if (!string.IsNullOrEmpty(entete.LigneDetails))
        {
            centre.Add(Paragraphe(new Para("center"), Texte(entete.LigneDetails, new Typo(11.5, Couleur: EncreDouce))));
        }

        if (entete.AUneLigneAgrement)
        {
            centre.Add(Paragraphe(new Para("center"), Texte(entete.LigneAgrement, new Typo(11, Couleur: EncrePale))));
        }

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

    /// <summary>④ Tableau des matières (colonnes de 330, 85, 145 px et le reste), puis TOTAL et les deux moyennes avec leur calcul.</summary>
    private static XElement TableauProfessionnel(TableauDocumentBulletin tableau)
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
        foreach (var ligne in tableau.Lignes)
        {
            XElement Donnee(int colonne, params XElement?[] paragraphes) =>
                Cellule(new CaseTableau(grille[colonne], td, Bas: TraitFin, Droite: colonne == derniere ? null : TraitFin), paragraphes);

            rangees.Add(Rangee(null,
                Donnee(0, Paragraphe(new Para(), Texte(ligne.Discipline, normal))),
                Donnee(1, Paragraphe(new Para("center"), Texte(ligne.Coefficient, normal))),
                Donnee(2, Paragraphe(new Para("right", RetraitDroit: 9), Texte(ligne.Moyenne, ligne.MoyenneNonClassee
                    ? new Typo(13.2, Gras: true, Couleur: EncreDouce, Espacement: 0.76)
                    : normal))),
                Donnee(3, Paragraphe(new Para("right", RetraitDroit: 9), Texte(ligne.Points, gras)))));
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

    /// <summary>⑤ Appréciations (conduite, travail, décision, observation) à gauche ; cachet et signature à droite.</summary>
    private static XElement AppreciationsProfessionnelles(DocumentBulletin page, double hauteurObservation, Contexte contexte)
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

        XElement Ligne(string libelle, IReadOnlyList<CaseACocher> choix, XElement cachet) =>
            Rangee(null,
                Cellule(new CaseTableau(grille[0], etiquette, Bas: TraitFin, Droite: TraitFin), Paragraphe(new Para(), Texte(libelle, titre))),
                Cellule(new CaseTableau(grille[1], contenu, Bas: TraitFin, Droite: TraitFin), Paragraphe(new Para(), Cases(choix).ToArray())),
                cachet);

        var cachetImage = contexte.Cachet is { } image
            ? Paragraphe(new Para("center"), Image(image, 158.7, 158.7, contexte.ProchainIdentifiant(), "Cachet de l'établissement"))
            : Paragraphe(new Para("center"), Texte("CACHET", new Typo(8.8, Gras: true, Couleur: Pointille, Espacement: 1.41)));

        XElement Cachet(Fusion fusion, params XElement?[] paragraphes) =>
            Cellule(new CaseTableau(grille[2], new Marges(14, 12, 14, 10), FusionVerticale: fusion), paragraphes);

        var observation = signatures.AppreciationChef
            .Split('\n')
            .Select(l => Paragraphe(new Para(Interligne: 19), Texte(l.TrimEnd('\r'), new Typo(13.2))))
            .ToArray();

        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille[0] + grille[1], enTete, Colonnes: 2, Fond: SaugeTeinte, Bas: TraitFin, Droite: TraitFin),
                    Paragraphe(new Para(), Texte("APPRÉCIATIONS", titre))),
                Cellule(new CaseTableau(grille[2], enTete, Fond: SaugeTeinte, Bas: TraitFin),
                    Paragraphe(new Para(), Texte("CACHET ET SIGNATURE", titre)))),
            Ligne("CONDUITE", blocs.ConduiteComplete, Cachet(Fusion.Debut, cachetImage)),
            Ligne("TRAVAIL", blocs.Travail, Cachet(Fusion.Suite)),
            Ligne("DÉCISION", blocs.Observations, Cachet(Fusion.Suite)),
            Rangee(hauteurObservation,
                Cellule(new CaseTableau(grille[0], etiquette, Droite: TraitFin, Vertical: "top"),
                    Paragraphe(new Para(), Texte("OBSERVATION", titre))),
                Cellule(new CaseTableau(grille[1], contenu, Droite: TraitFin, Vertical: "top"), observation),
                Cellule(new CaseTableau(grille[2], new Marges(14, 6, 14, 10), Vertical: "bottom"),
                    Paragraphe(new Para("center", TraitHaut: new Bord(Encre, 0.8), EcartTrait: 4),
                        Texte(signatures.Nom, new Typo(12.5, Gras: true))),
                    Paragraphe(new Para("center"), Texte(signatures.Fonction, new Typo(11.5, Couleur: EncreDouce))))),
        ]);
    }

    /// <summary>Hauteur de la ligne « observation » (px) et échelle de la page, comme <see cref="Proportions"/> pour la mise en
    /// page « Collège / lycée » : elle prend le reste de la page, ou son minimum et toute la page est réduite d'autant.</summary>
    private static (double Observation, double Echelle) ProportionsProfessionnelles(DocumentBulletin page)
    {
        var disponible = HauteurCorps - Securite;
        var reste = HauteurSansObservation(page);

        // Une longue observation agrandit sa ligne : lignes de 19 px, 328 px de large.
        var lignesObservation = page.Signatures.AppreciationChef.Split('\n').Sum(l => Lignes(l.TrimEnd('\r'), 13.2, 328));
        var minimum = Math.Max(ObservationMin, 18 + lignesObservation * 19);

        return disponible - reste >= minimum
            ? (disponible - reste, 1)
            : (minimum, Math.Max(EchelleMin, disponible / (reste + minimum)));
    }

    /// <summary>Hauteur minimale de la ligne « observation » (px) : avec le cachet au-dessus, la colonne de droite tient alors sur
    /// sa hauteur (cachet de 158,7 px, filet, nom et fonction).</summary>
    private const double ObservationMin = 70;

    /// <summary>Hauteur estimée de tout le bulletin sauf la ligne « observation » (px).</summary>
    private static double HauteurSansObservation(DocumentBulletin page)
    {
        static double L(double taille) => taille * 1.15;

        var entete = page.Entete;
        var hauteur = Math.Max(
                          68,
                          entete.Lignes.Sum(l => Lignes(l, 14.5, 530, gras: true) * L(14.5)) + 2
                          + Lignes($"« {entete.NomEcole} »", 22, 530, gras: true) * L(22)
                          + Lignes(entete.LigneDetails, 11.5, 530) * L(11.5)
                          + (entete.AUneLigneAgrement ? Lignes(entete.LigneAgrement, 11, 530) * L(11) : 0))
                      + 10 + 0.7;
        hauteur += 9 + L(22) + 2.5 + L(13) + 9;
        hauteur += 2 * 48 + 2.7 + 9;

        var tableau = page.Tableau;
        hauteur += 12 + 2 * L(9.6) + 1.3;
        foreach (var ligne in tableau.Lignes)
        {
            hauteur += 9.2 + Lignes(ligne.Discipline, 13.2, 314) * L(13.2) + 0.7;
        }

        hauteur += (tableau.AUneConduite ? 4 : 3) * (9.2 + L(13.2) + 0.7) + 1.3;
        hauteur += 2 + Lignes(tableau.Legende.Debut + tableau.Legende.Gras + tableau.Legende.Fin, 9.6, 704) * L(9.6) + 9;

        // Appréciations : le titre, puis conduite, travail et décision, au moins aussi hautes que le cachet (158,7 px) qu'elles portent.
        hauteur += 10.6 + L(9.6) + 0.7;
        hauteur += Math.Max(3 * (18 + L(12.5) + 0.7), 158.7 + 22 + 1.4);
        return hauteur + 2.7;
    }
}

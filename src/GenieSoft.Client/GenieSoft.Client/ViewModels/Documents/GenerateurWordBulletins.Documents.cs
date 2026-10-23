using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Le reçu de paiement et le certificat de scolarité au format Word (.docx), Points 14.5 et 14.4, RAPPORT.md §124 : les mêmes pages que l'écran et le PDF
/// (<see cref="DocumentRecu"/>, <see cref="DocumentCertificat"/>), refaites en vrais tableaux et paragraphes Word pour rester modifiables. C'est le moteur
/// du bulletin (<see cref="GenerateurWordBulletins"/>) : mêmes briques (tableaux, textes, images), même assemblage du paquet, mêmes polices et mêmes
/// couleurs d'encre — seule la composition de la page change.
/// </summary>
public static partial class GenerateurWordBulletins
{
    /// <summary>Rouge d'un reçu annulé.</summary>
    private const string Alerte = "9B2C2C";

    /// <summary>Écrit le .docx d'un reçu de paiement dans <paramref name="sortie"/> (laissé ouvert). <paramref name="images"/> : le logo de l'école
    /// (le cachet n'est pas utilisé sur un reçu).</summary>
    public static void EcrireRecu(DocumentRecu recu, Stream sortie, string titre, ImagesBulletinWord images, DateTime? creation = null)
    {
        var contexte = new Contexte(images);
        EcrirePaquet(contexte, [new PageWord(PageRecu(recu, contexte), recu.Pied)], sortie, titre, images, creation);
    }

    /// <summary>Écrit le .docx d'un certificat de scolarité dans <paramref name="sortie"/> (laissé ouvert). <paramref name="images"/> : le logo de
    /// l'école et l'emplacement (ou l'image) du cachet.</summary>
    public static void EcrireCertificat(DocumentCertificat certificat, Stream sortie, string titre, ImagesBulletinWord images, DateTime? creation = null)
    {
        var contexte = new Contexte(images);
        EcrirePaquet(contexte, [new PageWord(PageCertificat(certificat, contexte), certificat.Pied)], sortie, titre, images, creation);
    }

    // =====================================================================================================
    // Le reçu de paiement
    // =====================================================================================================

    private static IReadOnlyList<XElement> PageRecu(DocumentRecu recu, Contexte contexte)
    {
        var blocs = new List<XElement>
        {
            Entete(recu.Entete, contexte),
            Paragraphe(new Para("center", Avant: 16),
                Texte(recu.Titre, new Typo(18.67, Gras: true, Couleur: SaugeFonce, Espacement: 4.1))),
            Paragraphe(new Para("center", Avant: 2.3, Apres: recu.Annule ? 6 : 14),
                Texte(recu.SousTitre, new Typo(12, Couleur: EncrePale, Espacement: 0.6))),
        };

        if (recu.Annule)
        {
            blocs.Add(Paragraphe(new Para("center", Apres: 14),
                Texte("REÇU ANNULÉ — ce reçu n'a plus de valeur.", new Typo(12.67, Gras: true, Couleur: Alerte))));
        }

        blocs.Add(IdentiteRecu(recu.Identite));
        blocs.Add(Espace(14));
        blocs.Add(TableauRecu(recu));
        blocs.Add(Paragraphe(new Para(Avant: 14),
            Texte("Solde restant sur l'année scolaire : ", new Typo(12.67, Couleur: EncrePale)),
            Texte(recu.SoldeRestant, new Typo(12.67, Gras: true))));
        blocs.Add(Espace(22));
        blocs.Add(SignaturesRecu(recu.Signatures));
        return blocs;
    }

    /// <summary>L'élève, son matricule, sa classe et le mode de paiement, en deux colonnes dans un cadre.</summary>
    private static XElement IdentiteRecu(IdentiteDocumentRecu identite)
    {
        var grille = Grille(351.8, Reste);
        var haut = new Marges(11.3, 8, 11.3, 4);
        var bas = new Marges(11.3, 4, 11.3, 8);
        var libelle = new Typo(10.67, Couleur: EncrePale);
        var valeur = new Typo(12.67, Gras: true);

        XElement Case(int largeur, Marges marges, string nom, string texte, Typo typo) => Cellule(
            new CaseTableau(largeur, marges, Vertical: "top"),
            Paragraphe(new Para(Apres: 2), Texte(nom, libelle)),
            Paragraphe(new Para(), Texte(texte, typo)));

        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(null,
                Case(grille[0], haut, "Élève", identite.NomEleve, new Typo(14, Gras: true)),
                Case(grille[1], haut, "Matricule", identite.Matricule, valeur)),
            Rangee(null,
                Case(grille[0], bas, "Classe", identite.Classe, valeur),
                Case(grille[1], bas, "Mode de paiement", identite.ModePaiement, valeur)),
        ]);
    }

    /// <summary>Le motif et le montant, puis le total réglé sur fond clair.</summary>
    private static XElement TableauRecu(DocumentRecu recu)
    {
        var grille = Grille(Reste, 180);
        var tete = new Marges(11.3, 6, 11.3, 6);
        var ligne = new Marges(11.3, 10, 11.3, 10);
        var total = new Marges(11.3, 8, 11.3, 8);
        var titre = new Typo(9.6, Gras: true, Espacement: 0.58);

        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille[0], tete, Fond: SaugeTeinte, Bas: CadreEpais), Paragraphe(new Para(), Texte("MOTIF", titre))),
                Cellule(new CaseTableau(grille[1], tete, Fond: SaugeTeinte, Bas: CadreEpais), Paragraphe(new Para("right"), Texte("MONTANT", titre)))),
            Rangee(null,
                Cellule(new CaseTableau(grille[0], ligne, Bas: TraitFin), Paragraphe(new Para(), Texte(recu.Motif, new Typo(12.67)))),
                Cellule(new CaseTableau(grille[1], ligne, Bas: TraitFin), Paragraphe(new Para("right"), Texte(recu.Montant, new Typo(12.67))))),
            Rangee(null,
                Cellule(new CaseTableau(grille[0], total, Fond: Creux), Paragraphe(new Para(), Texte("TOTAL RÉGLÉ", new Typo(11, Gras: true, Espacement: 0.59)))),
                Cellule(new CaseTableau(grille[1], total, Fond: Creux), Paragraphe(new Para("right"), Texte(recu.Montant, new Typo(14, Gras: true))))),
        ]);
    }

    /// <summary>Trois signatures côte à côte : le secrétariat, le signataire de l'établissement (fonction et nom), le parent ou tuteur.</summary>
    private static XElement SignaturesRecu(SignaturesDocumentRecu signatures)
    {
        var tiers = Corps / 15.0 / 3;
        var grille = Grille(tiers, tiers, Reste);
        var marges = new Marges(15, 0, 15, 0);
        var trait = new Bord(Encre, 0.8);
        var pale = new Typo(10.67, Couleur: EncrePale);

        XElement Signature(int largeur, string libelle, bool gras = false, string? nom = null) => Cellule(
            new CaseTableau(largeur, marges, Vertical: "bottom"),
            Paragraphe(new Para(Interligne: 44)),
            Paragraphe(new Para("center", TraitHaut: trait, EcartTrait: 3),
                Texte(libelle, gras ? new Typo(10.67, Gras: true, Couleur: EncreDouce) : pale)),
            string.IsNullOrEmpty(nom) ? null : Paragraphe(new Para("center"), Texte(nom, pale)));

        return Table(grille, new Cadre(),
        [
            Rangee(null,
                Signature(grille[0], "Le Secrétariat"),
                Signature(grille[1], signatures.Fonction, gras: true, nom: signatures.Nom),
                Signature(grille[2], "Parent ou tuteur")),
        ]);
    }

    // =====================================================================================================
    // Le certificat de scolarité
    // =====================================================================================================

    private static IReadOnlyList<XElement> PageCertificat(DocumentCertificat certificat, Contexte contexte)
    {
        var blocs = new List<XElement>
        {
            Entete(certificat.Entete, contexte),
            Espace(48),
            Paragraphe(new Para("center"), Texte(certificat.Titre, new Typo(22, Gras: true, Couleur: SaugeFonce, Espacement: 4.4))),
        };

        if (certificat.AUnSousTitre)
        {
            blocs.Add(Paragraphe(new Para("center", Avant: 6), Texte(certificat.SousTitre, new Typo(12.67, Couleur: EncrePale, Espacement: 0.6))));
        }

        blocs.Add(Espace(36));
        foreach (var paragraphe in certificat.Paragraphes)
        {
            blocs.Add(Paragraphe(new Para(Interligne: 27, Apres: 14),
                paragraphe.Segments.Select(s => Texte(s.Texte, new Typo(15, Gras: s.Gras))).ToArray()));
        }

        blocs.Add(Espace(40));
        blocs.Add(SignatureCertificat(certificat, contexte));
        return blocs;
    }

    /// <summary>Le cachet de l'établissement (son image, ou son emplacement) à gauche ; la fonction, la ligne de signature et le nom du signataire à droite.</summary>
    private static XElement SignatureCertificat(DocumentCertificat certificat, Contexte contexte)
    {
        var grille = Grille(Reste, 240);
        var cachet = contexte.Cachet is { } image
            ? Paragraphe(new Para(), Image(image, 140, 140, contexte.ProchainIdentifiant(), "Cachet de l'établissement"))
            : Paragraphe(new Para(), Texte("CACHET de l'établissement", new Typo(8.8, Gras: true, Couleur: Pointille, Espacement: 1.41)));

        return Table(grille, new Cadre(),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille[0], Marges.Aucune, Vertical: "bottom"), cachet),
                Cellule(new CaseTableau(grille[1], Marges.Aucune, Vertical: "bottom"),
                    Paragraphe(new Para("center", Apres: 64), Texte(certificat.Fonction, new Typo(13, Gras: true))),
                    Paragraphe(new Para("center", TraitHaut: new Bord(Encre, 0.8), EcartTrait: 3),
                        Texte(certificat.Nom, new Typo(12.67, Couleur: EncreDouce))))),
        ]);
    }
}

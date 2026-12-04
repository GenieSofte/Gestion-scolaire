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
        // Deux moitiés de hauteur fixe (au moins la moitié du corps) : la ligne de découpe tombe au milieu de la feuille, comme à l'écran.
        var grille = Grille(Reste);
        var moitie = (HauteurCorps - Securite) / 2;
        XElement Moitie(ExemplaireRecu exemplaire) => Rangee(moitie,
            Cellule(new CaseTableau(grille[0], Marges.Aucune, Vertical: "top"), [.. MoitieRecu(exemplaire, contexte), Paragraphe(new Para())]));

        return
        [
            Table(grille, new Cadre(),
            [
                Moitie(recu.Exemplaires[0]),
                Rangee(null, Cellule(new CaseTableau(grille[0], Marges.Aucune, Vertical: "center"),
                    Paragraphe(new Para("center"), Texte("- - - - - - - - - - - - - - - - - -   DÉCOUPER ICI   - - - - - - - - - - - - - - - - - -",
                        new Typo(8.5, Couleur: EncrePale, Espacement: 1.5))))),
                Moitie(recu.Exemplaires[1]),
            ]),
        ];
    }

    /// <summary>Une moitié : en-tête, exemplaire, titre, élève, montant, somme en lettres et signature du comptable.</summary>
    private static IEnumerable<XElement> MoitieRecu(ExemplaireRecu exemplaire, Contexte contexte)
    {
        var recu = exemplaire.Document;
        yield return Entete(recu.Entete, contexte);
        yield return Paragraphe(new Para("right", Avant: 4),
            Texte(exemplaire.Libelle, new Typo(9.5, Gras: true, Couleur: SaugeFonce, Espacement: 1)));
        yield return Paragraphe(new Para(Apres: recu.Annule ? 4 : 8),
            Texte(recu.Titre, new Typo(16, Gras: true, Couleur: SaugeFonce, Espacement: 3)),
            Texte("    " + recu.SousTitre, new Typo(11, Couleur: EncreDouce)));
        if (recu.Annule)
        {
            yield return Paragraphe(new Para("center", Apres: 8),
                Texte("REÇU ANNULÉ — ce reçu n'a plus de valeur.", new Typo(12, Gras: true, Couleur: Alerte)));
            if (recu.MentionAnnulation is { } mention)
                yield return Paragraphe(new Para("center", Apres: 8), Texte(mention, new Typo(10.5, Couleur: Alerte)));
        }

        yield return IdentiteRecu(recu.Identite);
        yield return Espace(9);
        yield return TableauRecu(recu);
        yield return Espace(9);
        yield return SignatureRecu(recu);
    }

    /// <summary>L'élève, son matricule, sa classe et le mode de paiement : quatre colonnes alignées dans un cadre.</summary>
    private static XElement IdentiteRecu(IdentiteDocumentRecu identite)
    {
        var grille = Grille(Reste, 130, 130, 150);
        var marges = new Marges(10, 7, 10, 7);
        var libelle = new Typo(10.67, Couleur: EncrePale);
        var valeur = new Typo(12.67, Gras: true);

        XElement Case(int largeur, string nom, string texte, Typo typo) => Cellule(
            new CaseTableau(largeur, marges, Vertical: "top"),
            Paragraphe(new Para(Apres: 1), Texte(nom, libelle)),
            Paragraphe(new Para(), Texte(texte, typo)));

        return Table(grille, Cadre.Tout(CadreEpais),
        [
            Rangee(null,
                Case(grille[0], "Élève", identite.NomEleve, new Typo(13, Gras: true)),
                Case(grille[1], "Matricule", identite.Matricule, valeur),
                Case(grille[2], "Classe", identite.Classe, valeur),
                Case(grille[3], "Mode de paiement", identite.ModePaiement, valeur)),
        ]);
    }

    /// <summary>Travail 16 : une ligne par frais (désignation, dû, payé, reste), puis le total réglé sur fond clair.</summary>
    private static XElement TableauRecu(DocumentRecu recu)
    {
        var grille = Grille(Reste, 110, 110, 110);
        var tete = new Marges(11.3, 6, 11.3, 6);
        var ligne = new Marges(11.3, 8, 11.3, 8);
        var total = new Marges(11.3, 8, 11.3, 8);
        var titre = new Typo(9.6, Gras: true, Espacement: 0.58);
        var normal = new Typo(12);
        var pale = new Typo(12, Couleur: EncreDouce);

        XElement Tete(int i, string texte, string? aligne = null) =>
            Cellule(new CaseTableau(grille[i], tete, Fond: SaugeTeinte, Bas: CadreEpais), Paragraphe(aligne is null ? new Para() : new Para(aligne), Texte(texte, titre)));
        XElement Case(int i, string texte, Typo typo, string? aligne = "right") =>
            Cellule(new CaseTableau(grille[i], ligne, Bas: TraitFin), Paragraphe(aligne is null ? new Para() : new Para(aligne), Texte(texte, typo)));

        var rangees = new List<XElement> { Rangee(null, Tete(0, "DÉSIGNATION"), Tete(1, "DÛ", "right"), Tete(2, "PAYÉ", "right"), Tete(3, "RESTE", "right")) };
        rangees.AddRange(recu.Lignes.Select(l => Rangee(null,
            Case(0, l.Designation, normal, null), Case(1, l.Du, pale), Case(2, l.Paye, new Typo(12, Gras: true)), Case(3, l.Reste, pale))));
        rangees.Add(Rangee(null,
            Cellule(new CaseTableau(grille[0] + grille[1] + grille[2], total, Colonnes: 3, Fond: Creux), Paragraphe(new Para(), Texte("TOTAL RÉGLÉ", new Typo(11, Gras: true, Espacement: 0.59)))),
            Cellule(new CaseTableau(grille[3], total, Fond: Creux), Paragraphe(new Para("right"), Texte(recu.Montant, new Typo(14, Gras: true))))));
        return Table(grille, Cadre.Tout(CadreEpais), rangees);
    }

    /// <summary>À gauche la somme en lettres et le reste à payer ; à droite la seule signature, celle du comptable.</summary>
    private static XElement SignatureRecu(DocumentRecu recu)
    {
        var grille = Grille(Reste, 190);
        var pale = new Typo(11, Couleur: EncrePale);
        return Table(grille, new Cadre(),
        [
            Rangee(null,
                Cellule(new CaseTableau(grille[0], new Marges(0, 0, 24, 0), Vertical: "top"),
                    Paragraphe(new Para(Apres: 5), Texte("Arrêté à la somme de : ", pale), Texte(recu.MontantEnLettres, new Typo(11, Gras: true))),
                    Paragraphe(new Para(), Texte("Reste à payer sur l'année : ", pale), Texte(recu.SoldeRestant, new Typo(11, Gras: true)))),
                Cellule(new CaseTableau(grille[1], Marges.Aucune, Vertical: "top"),
                    Paragraphe(new Para("center"), Texte(DocumentRecu.Signataire, new Typo(10.67, Gras: true, Couleur: EncreDouce))),
                    Paragraphe(new Para(Interligne: 44)),
                    Paragraphe(new Para("center", TraitHaut: new Bord(Encre, 0.8), EcartTrait: 3), Texte("Signature et cachet", new Typo(9.5, Couleur: EncrePale))))),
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

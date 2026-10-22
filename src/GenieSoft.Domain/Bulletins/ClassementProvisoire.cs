using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Bulletins;

/// <summary>Catégorie d'une évaluation et nature d'une matière, telles que le moteur les utilise TANT QU'ELLES NE SONT PAS
/// ENREGISTRÉES (RAPPORT.md §116 ; elles le seront au lot 2 du §114, avec un écran pour les corriger). La même déduction
/// sert au serveur (<c>GenererSynthesesPeriodeHandler</c>) et au poste (aperçu du bulletin) : les deux calculent donc
/// exactement la même chose.
/// Prudence voulue : un type qu'on ne reconnaît pas compte dans les notes de classe, comme avant ; aucune note ne cesse
/// de compter à cause de cette déduction.</summary>
public static class ClassementProvisoire
{
    /// <summary>D'après le code, puis le libellé du type (« COMP » ou « Composition » → Composition, « EXA » → Examen…) ;
    /// un type non reconnu est un devoir (notes de classe).</summary>
    public static CategorieEvaluation Categorie(string? codeType, string? libelleType)
    {
        var parCode = ReglesTypeEvaluation.SuggererCategorie(codeType);
        if (parCode != CategorieEvaluation.Autre)
        {
            return parCode;
        }

        var parLibelle = ReglesTypeEvaluation.SuggererCategorie(TexteNormalise.Cle(libelleType));
        return parLibelle != CategorieEvaluation.Autre ? parLibelle : CategorieEvaluation.Devoir;
    }

    /// <summary>« Conduite » → conduite (notée directement, sans composantes) ; « EPS » ou « Éducation physique… » → EPS ;
    /// sinon matière ordinaire.</summary>
    public static NatureMatiere Nature(string? nomMatiere)
    {
        var cle = TexteNormalise.Cle(nomMatiere);
        if (cle == "CONDUITE")
        {
            return NatureMatiere.Conduite;
        }

        return cle == "EPS" || cle.StartsWith("EDUCATIONPHYSIQUE", StringComparison.Ordinal) ? NatureMatiere.Eps : NatureMatiere.Normale;
    }
}

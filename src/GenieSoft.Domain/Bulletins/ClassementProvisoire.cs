using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Bulletins;

/// <summary>Catégorie d'une évaluation et nature d'une matière telles que le moteur les utilise (RAPPORT.md §116, §119). Depuis
/// le lot 2 du §114, l'une et l'autre sont ENREGISTRÉES (type d'évaluation, matière) et se corrigent dans Paramètres ; la
/// déduction par le nom ne sert plus que lorsque la valeur enregistrée est « Autre » (catégorie) ou « Normale » (nature),
/// c'est-à-dire « à préciser ». La même règle sert au serveur (<c>GenererSynthesesPeriodeHandler</c>) et au poste (aperçu du
/// bulletin) : les deux calculent donc exactement la même chose.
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

    /// <summary>La catégorie enregistrée du type, sinon (« Autre » = à préciser) la déduction par le code puis le libellé.</summary>
    public static CategorieEvaluation Categorie(CategorieEvaluation enregistree, string? codeType, string? libelleType) =>
        enregistree != CategorieEvaluation.Autre ? enregistree : Categorie(codeType, libelleType);

    /// <summary>La nature enregistrée de la matière, sinon (« Normale » = non précisée) la déduction par son nom.</summary>
    public static NatureMatiere Nature(NatureMatiere enregistree, string? nomMatiere) =>
        enregistree != NatureMatiere.Normale ? enregistree : Nature(nomMatiere);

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

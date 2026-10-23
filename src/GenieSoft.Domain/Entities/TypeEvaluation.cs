using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class TypeEvaluation : EntiteBase, IEntiteHybrideEtablissement
{
    public string Code { get; private set; } = null!;
    public string Libelle { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    /// <summary>Famille du type (RAPPORT.md §114.6.2) : c'est elle qui rattache ses évaluations à une composante du modèle
    /// de bulletin. « Autre » = à préciser (une évaluation « Autre » ne compte dans aucune composante, et le bulletin le signale).</summary>
    public CategorieEvaluation Categorie { get; private set; }

    private TypeEvaluation()
    {
    }

    public TypeEvaluation(
        string code, string libelle, bool systeme, Guid? etablissementId, CategorieEvaluation categorie = CategorieEvaluation.Autre)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du type d'évaluation est obligatoire.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé du type d'évaluation est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un type d'évaluation système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un type d'évaluation personnalisé doit appartenir à un établissement.");
        Garde.Longueur(code, 50, "Le code du type d'évaluation");
        Garde.Longueur(libelle, 100, "Le libellé du type d'évaluation");

        Id = Guid.NewGuid();
        Code = code;
        Libelle = libelle;
        Systeme = systeme;
        EtablissementId = etablissementId;
        Categorie = categorie;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Modifie le code/libellé. Réservé aux types propres à un établissement :
    /// les types système (fournis par GénieSchool) ne sont jamais modifiables.</summary>
    public void Modifier(string code, string libelle, DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException("Un type d'évaluation système ne peut pas être modifié.");
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du type d'évaluation est obligatoire.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé du type d'évaluation est obligatoire.");

        Code = code;
        Libelle = libelle;
        MarquerModifie(maintenant);
    }

    /// <summary>Change la catégorie. Comme le libellé, réservé aux types propres à un établissement.</summary>
    public void DefinirCategorie(CategorieEvaluation categorie, DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException("Un type d'évaluation système ne peut pas être modifié.");

        Categorie = categorie;
        MarquerModifie(maintenant);
    }
}

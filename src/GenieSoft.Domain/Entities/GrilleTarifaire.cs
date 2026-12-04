using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class GrilleTarifaire : EntiteEtablissement
{
    public Guid TypeFraisId { get; private set; }
    public Guid PeriodeFraisId { get; private set; }
    public Secteur Secteur { get; private set; }
    public TypeEnseignement TypeEnseignement { get; private set; }

    /// <summary>Niveau de classe auquel cette grille s'applique spécifiquement
    /// (ex. "Terminale" à un tarif différent de "6ème"), ou <see langword="null"/>
    /// pour le tarif générique de la combinaison secteur × type d'enseignement
    /// (RAPPORT.md §74, retour utilisateur : les établissements privés tarifient
    /// réellement par niveau, pas seulement par secteur/type). Une grille à niveau
    /// prime sur la grille générique pour ce même niveau — voir
    /// ResoudreMontantGrilleTarifaireHandler (Application) pour la résolution.
    /// Jamais modifiable après création (même raison que Secteur/TypeEnseignement
    /// ci-dessus : le changer ferait de cette grille une autre grille).</summary>
    public Guid? NiveauClasseId { get; private set; }

    public decimal Montant { get; private set; }

    /// <summary>Travail 12c : année du tarif ; null = tarif valable pour toutes les années (tarifs saisis avant le rattachement).</summary>
    public Guid? AnneeScolaireId { get; private set; }

    public void RattacherAnnee(Guid? anneeScolaireId) => AnneeScolaireId = anneeScolaireId;

    private GrilleTarifaire()
    {
    }

    public GrilleTarifaire(
        Guid etablissementId, Guid typeFraisId, Guid periodeFraisId, Secteur secteur, TypeEnseignement typeEnseignement,
        decimal montant, Guid? niveauClasseId = null)
    {
        if (typeFraisId == Guid.Empty)
            throw new DomainException("Le type de frais est obligatoire.");
        if (periodeFraisId == Guid.Empty)
            throw new DomainException("La période de frais est obligatoire.");
        if (niveauClasseId == Guid.Empty)
            throw new DomainException("Le niveau de classe est invalide.");
        if (montant <= 0)
            throw new DomainException("Le montant doit être strictement positif.");
        Garde.Montant(montant, 12, 2, "Le montant");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        TypeFraisId = typeFraisId;
        PeriodeFraisId = periodeFraisId;
        Secteur = secteur;
        TypeEnseignement = typeEnseignement;
        NiveauClasseId = niveauClasseId;
        Montant = montant;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Modifie le montant. La combinaison type de frais × période × secteur ×
    /// type d'enseignement × niveau définit l'identité de la grille (contrainte
    /// d'unicité à la création) : la changer ferait de cette grille une autre
    /// grille, pas une modification — seul le montant est donc modifiable ici.</summary>
    public void Modifier(decimal montant, DateTime maintenant)
    {
        if (montant <= 0)
            throw new DomainException("Le montant doit être strictement positif.");
        Garde.Montant(montant, 12, 2, "Le montant");

        Montant = montant;
        MarquerModifie(maintenant);
    }
}

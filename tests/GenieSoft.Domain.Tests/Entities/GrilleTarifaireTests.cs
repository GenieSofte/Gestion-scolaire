using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class GrilleTarifaireTests
{
    [Fact]
    public void Constructeur_cree_une_grille_tarifaire_valide()
    {
        var etablissementId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeFraisId = Guid.NewGuid();

        var grille = new GrilleTarifaire(etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, 25000m);

        Assert.NotEqual(Guid.Empty, grille.Id);
        Assert.Equal(etablissementId, grille.EtablissementId);
        Assert.Equal(typeFraisId, grille.TypeFraisId);
        Assert.Equal(periodeFraisId, grille.PeriodeFraisId);
        Assert.Equal(Secteur.Prive, grille.Secteur);
        Assert.Equal(TypeEnseignement.General, grille.TypeEnseignement);
        Assert.Equal(25000m, grille.Montant);
    }

    [Fact]
    public void Constructeur_refuse_un_montant_negatif_ou_nul()
    {
        Assert.Throws<DomainException>(() => new GrilleTarifaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 0m));
        Assert.Throws<DomainException>(() => new GrilleTarifaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, -1m));
    }

    /// <summary>RAPPORT.md §74 : borne manquante jusqu'ici (contrairement à
    /// TypeFrais.MontantDefaut, qui l'a toujours eue) — un montant dépassant la colonne
    /// decimal(12,2) doit être refusé dans le domaine, pas remonter comme une exception
    /// technique EF/SQLite au moment d'enregistrer.</summary>
    [Fact]
    public void Constructeur_refuse_un_montant_qui_depasse_la_borne_decimal_12_2()
    {
        Assert.Throws<DomainException>(() => new GrilleTarifaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 10_000_000_000m));
    }

    /// <summary>RAPPORT.md §74 : un niveau de classe optionnel rend cette grille spécifique à
    /// ce niveau (prioritaire sur la grille générique de la même combinaison) — voir
    /// ResoudreMontantGrilleTarifaireHandler.</summary>
    [Fact]
    public void Constructeur_accepte_un_niveau_de_classe_optionnel()
    {
        var niveauClasseId = Guid.NewGuid();

        var grille = new GrilleTarifaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 150000m, niveauClasseId);

        Assert.Equal(niveauClasseId, grille.NiveauClasseId);
    }

    [Fact]
    public void Constructeur_refuse_un_niveau_de_classe_vide()
    {
        Assert.Throws<DomainException>(() => new GrilleTarifaire(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 1000m, Guid.Empty));
    }

    [Fact]
    public void Constructeur_refuse_un_type_de_frais_ou_une_periode_vide()
    {
        Assert.Throws<DomainException>(() => new GrilleTarifaire(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 1000m));
        Assert.Throws<DomainException>(() => new GrilleTarifaire(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Secteur.Prive, TypeEnseignement.General, 1000m));
    }

    [Fact]
    public void Modifier_met_a_jour_le_montant_sans_toucher_la_combinaison()
    {
        var typeFraisId = Guid.NewGuid();
        var periodeFraisId = Guid.NewGuid();
        var grille = new GrilleTarifaire(Guid.NewGuid(), typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, 25000m);
        var maintenant = DateTime.UtcNow;

        grille.Modifier(30000m, maintenant);

        Assert.Equal(30000m, grille.Montant);
        Assert.Equal(typeFraisId, grille.TypeFraisId);
        Assert.Equal(periodeFraisId, grille.PeriodeFraisId);
        Assert.Equal(maintenant, grille.DateModification);
    }

    [Fact]
    public void Modifier_refuse_un_montant_negatif_ou_nul()
    {
        var grille = new GrilleTarifaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 25000m);

        Assert.Throws<DomainException>(() => grille.Modifier(0m, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => grille.Modifier(-500m, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_un_montant_qui_depasse_la_borne_decimal_12_2()
    {
        var grille = new GrilleTarifaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 25000m);

        Assert.Throws<DomainException>(() => grille.Modifier(10_000_000_000m, DateTime.UtcNow));
    }

    [Fact]
    public void MarquerSupprime_archive_la_grille()
    {
        var grille = new GrilleTarifaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 25000m);
        var utilisateurId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        grille.MarquerSupprime(utilisateurId, maintenant);

        Assert.True(grille.EstSupprime);
        Assert.Equal(maintenant, grille.SupprimeLe);
        Assert.Equal(utilisateurId, grille.SupprimeParId);
    }
}

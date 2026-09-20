using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class EtablissementTests
{
    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        Assert.Throws<DomainException>(() =>
            new Etablissement(Guid.NewGuid(), "", Secteur.Public));
    }

    [Fact]
    public void Constructeur_refuse_un_pays_vide()
    {
        Assert.Throws<DomainException>(() =>
            new Etablissement(Guid.Empty, "Complexe Scolaire Le Sahel", Secteur.Prive));
    }

    [Fact]
    public void Constructeur_cree_un_etablissement_actif()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);

        Assert.True(etablissement.Actif);
        Assert.Equal(Secteur.Prive, etablissement.Secteur);
        Assert.Equal(1, etablissement.Version);
    }

    [Fact]
    public void ModifierIdentite_refuse_un_nom_vide()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);

        Assert.Throws<DomainException>(() =>
            etablissement.ModifierIdentite("", null, null, null, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void ModifierIdentite_met_a_jour_les_champs_et_la_date_de_modification()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);
        var maintenant = new DateTime(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

        etablissement.ModifierIdentite(
            "CS Le Sahel — Site Niamey", "Niamey", "Niamey", "+22790000000", "contact@sahel.ne",
            "https://cdn.example/logo.png", "Amadou Sahel", "Directeur", "AG-2026-001", maintenant);

        Assert.Equal("CS Le Sahel — Site Niamey", etablissement.Nom);
        Assert.Equal("Niamey", etablissement.Ville);
        Assert.Equal("https://cdn.example/logo.png", etablissement.LogoUrl);
        Assert.Equal("Amadou Sahel", etablissement.NomSignataire);
        Assert.Equal("Directeur", etablissement.FonctionSignataire);
        Assert.Equal("AG-2026-001", etablissement.NumeroAgrement);
        Assert.Equal(maintenant, etablissement.DateModification);
    }

    [Fact]
    public void ModifierIdentite_ne_change_jamais_le_secteur()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Public);

        etablissement.ModifierIdentite("Nouveau nom", null, null, null, null, null, null, null, null, DateTime.UtcNow);

        Assert.Equal(Secteur.Public, etablissement.Secteur);
    }
}

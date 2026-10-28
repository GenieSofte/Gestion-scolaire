using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Numérotation automatique des matricules (RAPPORT.md §139) : modèle, validation, compteur, verrou du retour au manuel.</summary>
public class ReglesMatriculeTests
{
    private static FormatMatricule Format(string? prefixe = "UDO-", AnneeDansMatricule annee = AnneeDansMatricule.QuatreChiffres,
        int chiffres = 4, int depart = 1, bool remise = false) => new(prefixe, annee, chiffres, depart, remise);

    [Theory]
    [InlineData("UDO-", AnneeDansMatricule.QuatreChiffres, 4, 42, "UDO-2026-0042")]
    [InlineData("UDO-", AnneeDansMatricule.Aucune, 4, 42, "UDO-0042")]
    [InlineData("lsa/", AnneeDansMatricule.DeuxChiffres, 3, 7, "LSA/26-007")]
    [InlineData(null, AnneeDansMatricule.Aucune, 4, 12345, "12345")] // le compteur continue au-delà de 9999
    public void Le_matricule_suit_le_modele(string? prefixe, AnneeDansMatricule annee, int chiffres, long numero, string attendu) =>
        Assert.Equal(attendu, ReglesMatricule.Formater(Format(prefixe, annee, chiffres), 2026, numero));

    [Theory]
    [InlineData("UDO-ECOLE-26", ReglesMatricule.ChampPrefixe, "Le préfixe ne doit pas dépasser 10 caractères.")]
    [InlineData("UDO É", ReglesMatricule.ChampPrefixe, "Le préfixe ne peut contenir que des lettres sans accent, des chiffres, « - » et « / ».")]
    public void Un_prefixe_invalide_est_refuse_avec_son_message(string prefixe, string champ, string message) =>
        Assert.Equal(message, ReglesMatricule.Valider(Format(prefixe)).Erreur(champ));

    [Fact]
    public void Les_bornes_du_compteur_et_du_premier_numero_sont_controlees()
    {
        Assert.Equal("Le compteur doit avoir entre 3 et 6 chiffres.", ReglesMatricule.Valider(Format(chiffres: 7)).Erreur(ReglesMatricule.ChampChiffres));
        Assert.Equal("Le premier numéro doit être un nombre entier entre 1 et 999 999.", ReglesMatricule.Valider(Format(depart: 0)).Erreur(ReglesMatricule.ChampDepart));
        Assert.True(ReglesMatricule.Valider(Format()).EstValide);
    }

    [Fact]
    public void La_remise_annuelle_exige_l_annee_dans_le_matricule_sinon_doublons()
    {
        Assert.NotNull(ReglesMatricule.Valider(Format(annee: AnneeDansMatricule.Aucune, remise: true)).Erreur(ReglesMatricule.ChampRemise));
        Assert.Equal("2026", ReglesMatricule.Cle(Format(remise: true), 2026));
        Assert.Equal(ReglesMatricule.CleGlobale, ReglesMatricule.Cle(Format(remise: false), 2026));
    }

    [Fact]
    public void Une_nouvelle_ecole_est_en_saisie_manuelle()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École", Secteur.Prive);

        Assert.False(etablissement.GenerationMatriculeAutomatique);
        Assert.False(etablissement.MatriculeAutomatiqueVerrouille);
    }

    [Fact]
    public void Le_retour_au_manuel_est_permis_avant_le_premier_numero_puis_interdit()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École", Secteur.Prive);
        etablissement.DefinirNumerotationMatricule(true, Format(" udo- "), DateTime.UtcNow);
        Assert.Equal("UDO-", etablissement.MatriculePrefixe);

        etablissement.DefinirNumerotationMatricule(false, Format(), DateTime.UtcNow);
        Assert.False(etablissement.GenerationMatriculeAutomatique);

        etablissement.DefinirNumerotationMatricule(true, Format(), DateTime.UtcNow);
        Assert.True(etablissement.VerrouillerMatriculeAutomatique(DateTime.UtcNow));
        Assert.False(etablissement.VerrouillerMatriculeAutomatique(DateTime.UtcNow));

        var ex = Assert.Throws<DomainException>(() => etablissement.DefinirNumerotationMatricule(false, Format(), DateTime.UtcNow));
        Assert.Equal(ReglesMatricule.MessageRetourManuelInterdit, ex.Message);
        Assert.Throws<DomainException>(() => etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow));

        // Le modèle reste modifiable pour les élèves suivants.
        etablissement.DefinirNumerotationMatricule(true, Format("LSA-", chiffres: 5), DateTime.UtcNow);
        Assert.Equal(5, etablissement.MatriculeChiffres);
    }
}

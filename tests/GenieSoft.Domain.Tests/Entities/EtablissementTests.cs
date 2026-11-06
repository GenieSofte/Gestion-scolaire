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

    private static Etablissement Etablissement() =>
        new(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_200_caracteres()
    {
        var nom = new string('a', 200);
        var etablissement = new Etablissement(Guid.NewGuid(), nom, Secteur.Prive);
        Assert.Equal(nom, etablissement.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_201_caracteres()
    {
        var nom = new string('a', 201);
        Assert.Throws<DomainException>(() => new Etablissement(Guid.NewGuid(), nom, Secteur.Prive));
    }

    [Fact]
    public void ModifierIdentite_accepte_un_nom_de_exactement_200_caracteres()
    {
        var etablissement = Etablissement();
        var nom = new string('a', 200);
        etablissement.ModifierIdentite(nom, null, null, null, null, null, null, null, null, DateTime.UtcNow);
        Assert.Equal(nom, etablissement.Nom);
    }

    [Fact]
    public void ModifierIdentite_refuse_un_nom_de_201_caracteres()
    {
        var etablissement = Etablissement();
        var nom = new string('a', 201);
        Assert.Throws<DomainException>(() =>
            etablissement.ModifierIdentite(nom, null, null, null, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void ModifierIdentite_accepte_une_ville_de_exactement_100_caracteres()
    {
        var etablissement = Etablissement();
        var ville = new string('a', 100);
        etablissement.ModifierIdentite("CS Le Sahel", ville, null, null, null, null, null, null, null, DateTime.UtcNow);
        Assert.Equal(ville, etablissement.Ville);
    }

    [Fact]
    public void ModifierIdentite_refuse_une_ville_de_101_caracteres()
    {
        var etablissement = Etablissement();
        var ville = new string('a', 101);
        Assert.Throws<DomainException>(() =>
            etablissement.ModifierIdentite("CS Le Sahel", ville, null, null, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void ModifierIdentite_accepte_une_region_de_exactement_100_caracteres()
    {
        var etablissement = Etablissement();
        var region = new string('a', 100);
        etablissement.ModifierIdentite("CS Le Sahel", null, region, null, null, null, null, null, null, DateTime.UtcNow);
        Assert.Equal(region, etablissement.Region);
    }

    [Fact]
    public void ModifierIdentite_refuse_une_region_de_101_caracteres()
    {
        var etablissement = Etablissement();
        var region = new string('a', 101);
        Assert.Throws<DomainException>(() =>
            etablissement.ModifierIdentite("CS Le Sahel", null, region, null, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void ModifierIdentite_accepte_un_telephone_de_exactement_30_caracteres()
    {
        var etablissement = Etablissement();
        var telephone = new string('9', 30);
        etablissement.ModifierIdentite("CS Le Sahel", null, null, telephone, null, null, null, null, null, DateTime.UtcNow);
        Assert.Equal(telephone, etablissement.Telephone);
    }

    [Fact]
    public void ModifierIdentite_refuse_un_telephone_de_31_caracteres()
    {
        var etablissement = Etablissement();
        var telephone = new string('9', 31);
        Assert.Throws<DomainException>(() =>
            etablissement.ModifierIdentite("CS Le Sahel", null, null, telephone, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void ModifierIdentite_accepte_un_email_de_exactement_200_caracteres()
    {
        var etablissement = Etablissement();
        var email = new string('a', 200);
        etablissement.ModifierIdentite("CS Le Sahel", null, null, null, email, null, null, null, null, DateTime.UtcNow);
        Assert.Equal(email, etablissement.Email);
    }

    [Fact]
    public void ModifierIdentite_refuse_un_email_de_201_caracteres()
    {
        var etablissement = Etablissement();
        var email = new string('a', 201);
        Assert.Throws<DomainException>(() =>
            etablissement.ModifierIdentite("CS Le Sahel", null, null, null, email, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void ModifierIdentite_accepte_de_definir_le_numero_dagrement_la_premiere_fois()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);

        etablissement.ModifierIdentite("CS Le Sahel", null, null, null, null, null, null, null, "AG-2026-001", DateTime.UtcNow);

        Assert.Equal("AG-2026-001", etablissement.NumeroAgrement);
    }

    [Fact]
    public void ModifierIdentite_refuse_de_changer_un_numero_dagrement_deja_defini()
    {
        // Corrige un vrai trou signalé par l'utilisateur (2026-09-30) : le
        // numéro d'agrément est une référence légale/officielle — le changer
        // après coup rendrait incohérents tous les documents déjà émis
        // (bulletins, reçus, certificats) qui s'y réfèrent implicitement.
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);
        etablissement.ModifierIdentite("CS Le Sahel", null, null, null, null, null, null, null, "AG-2026-001", DateTime.UtcNow);

        Assert.Throws<DomainException>(() =>
            etablissement.ModifierIdentite("CS Le Sahel", null, null, null, null, null, null, null, "AG-2027-999", DateTime.UtcNow));

        Assert.Equal("AG-2026-001", etablissement.NumeroAgrement);
    }

    [Fact]
    public void ModifierIdentite_accepte_de_renvoyer_le_meme_numero_dagrement_deja_defini()
    {
        // Le formulaire de Paramètres renvoie systématiquement la valeur déjà
        // chargée pour les champs non touchés par l'utilisateur — resoumettre
        // la même valeur ne doit jamais être bloqué, seul un vrai changement
        // doit l'être.
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);
        etablissement.ModifierIdentite("CS Le Sahel", null, null, null, null, null, null, null, "AG-2026-001", DateTime.UtcNow);

        etablissement.ModifierIdentite("Nouveau nom", null, null, null, null, null, null, null, "AG-2026-001", DateTime.UtcNow);

        Assert.Equal("Nouveau nom", etablissement.Nom);
        Assert.Equal("AG-2026-001", etablissement.NumeroAgrement);
    }

    [Fact]
    public void ModifierIdentite_ne_change_jamais_le_secteur()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Public);

        etablissement.ModifierIdentite("Nouveau nom", null, null, null, null, null, null, null, null, DateTime.UtcNow);

        Assert.Equal(Secteur.Public, etablissement.Secteur);
    }

    [Fact]
    public void ModifierParametresAcademiques_met_a_jour_les_champs()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);
        var maintenant = new DateTime(2026, 9, 21, 10, 0, 0, DateTimeKind.Utc);

        etablissement.ModifierParametresAcademiques(12m, 7, 45, false, false, maintenant);

        Assert.Equal(12m, etablissement.SeuilMoyennePassage);
        Assert.Equal(7, etablissement.DelaiJustificationAbsenceJours);
        Assert.Equal(45, etablissement.CapaciteMaxClasse);
        Assert.False(etablissement.BlocageBulletinSiImpaye);
        Assert.False(etablissement.GenerationMatriculeAutomatique);
        Assert.Equal(maintenant, etablissement.DateModification);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(21)]
    public void ModifierParametresAcademiques_refuse_un_seuil_hors_de_0_a_20(decimal seuilInvalide)
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);

        Assert.Throws<DomainException>(() =>
            etablissement.ModifierParametresAcademiques(seuilInvalide, 5, 60, true, true, DateTime.UtcNow));
    }

    [Fact]
    public void ModifierParametresAcademiques_refuse_un_delai_superieur_a_un_an_et_une_capacite_superieure_a_500()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);

        var delai = Assert.Throws<DomainException>(() =>
            etablissement.ModifierParametresAcademiques(10m, 366, 60, true, true, DateTime.UtcNow));
        var capacite = Assert.Throws<DomainException>(() =>
            etablissement.ModifierParametresAcademiques(10m, 5, 501, true, true, DateTime.UtcNow));

        Assert.Equal("Le délai de justification d'une absence ne peut pas dépasser 365 jours.", delai.Message);
        Assert.Equal("La capacité maximale d'une classe ne peut pas dépasser 500 élèves.", capacite.Message);
    }

    [Fact]
    public void ModifierParametresAcademiques_refuse_une_capacite_de_classe_nulle_ou_negative()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);

        Assert.Throws<DomainException>(() =>
            etablissement.ModifierParametresAcademiques(10m, 5, 0, true, true, DateTime.UtcNow));
    }

    [Fact]
    public void Suspendre_pose_le_statut_le_motif_et_la_date()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        var maintenant = DateTime.UtcNow;
        var versionAvant = etablissement.Version;

        etablissement.Suspendre("Impayé", maintenant);

        Assert.True(etablissement.EstSuspendu);
        Assert.Equal("Impayé", etablissement.MotifSuspension);
        Assert.Equal(maintenant, etablissement.DateSuspension);
        Assert.Equal(versionAvant + 1, etablissement.Version);
    }

    [Fact]
    public void Suspendre_refuse_un_motif_vide()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        Assert.Throws<DomainException>(() => etablissement.Suspendre("", DateTime.UtcNow));
        Assert.Throws<DomainException>(() => etablissement.Suspendre("   ", DateTime.UtcNow));
        Assert.Throws<DomainException>(() => etablissement.Suspendre(null!, DateTime.UtcNow));
    }

    [Fact]
    public void Suspendre_refuse_un_motif_de_501_caracteres()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        var motif = new string('a', 501);
        Assert.Throws<DomainException>(() => etablissement.Suspendre(motif, DateTime.UtcNow));
    }

    [Fact]
    public void Suspendre_accepte_un_motif_de_exactement_500_caracteres()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        var motif = new string('a', 500);
        etablissement.Suspendre(motif, DateTime.UtcNow);
        Assert.Equal(motif, etablissement.MotifSuspension);
    }

    [Fact]
    public void Reactiver_efface_le_statut_le_motif_et_la_date()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        var maintenant = DateTime.UtcNow;
        etablissement.Suspendre("Impayé", maintenant);
        var versionApresSuspension = etablissement.Version;

        etablissement.Reactiver(maintenant.AddDays(1));

        Assert.False(etablissement.EstSuspendu);
        Assert.Null(etablissement.MotifSuspension);
        Assert.Null(etablissement.DateSuspension);
        Assert.Equal(versionApresSuspension + 1, etablissement.Version);
    }

    [Fact]
    public void Constructeur_initialise_est_suspendu_a_faux()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        Assert.False(etablissement.EstSuspendu);
        Assert.Null(etablissement.MotifSuspension);
        Assert.Null(etablissement.DateSuspension);
    }

    [Fact]
    public void La_note_de_conduite_par_defaut_est_facultative_et_bornee()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École", Secteur.Prive);

        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m);
        Assert.Equal(18m, etablissement.NoteConduiteParDefaut);

        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, null);
        Assert.Null(etablissement.NoteConduiteParDefaut);

        Assert.Equal("La note de conduite par défaut doit être comprise entre 0 et 20.",
            Assert.Throws<DomainException>(() => etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 21m)).Message);
    }

    [Fact]
    public void Le_coefficient_de_la_conduite_est_strictement_positif_et_au_plus_20()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École", Secteur.Prive);

        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m, 2m);
        Assert.Equal(2m, etablissement.CoefficientConduite);

        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m, null);
        Assert.Null(etablissement.CoefficientConduite);

        Assert.Equal("Le coefficient de la conduite doit être supérieur à 0 et ne peut pas dépasser 20.",
            Assert.Throws<DomainException>(() => etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m, 0m)).Message);
        Assert.Equal("Le coefficient de la conduite doit être supérieur à 0 et ne peut pas dépasser 20.",
            Assert.Throws<DomainException>(() => etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m, 21m)).Message);
        Assert.Equal("Le coefficient de la conduite a deux décimales au plus.",
            Assert.Throws<DomainException>(() => etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m, 1.555m)).Message);
    }
}

using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class UtilisateurTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

    private static Utilisateur CreerUtilisateur() =>
        new(Guid.NewGuid(), "a.souley", "hash-fictif", "Aminata Souleymane");

    [Fact]
    public void Constructeur_refuse_un_nom_utilisateur_vide()
    {
        Assert.Throws<DomainException>(() =>
            new Utilisateur(Guid.NewGuid(), "", "hash", "Nom Complet"));
    }

    [Fact]
    public void Constructeur_refuse_un_nom_utilisateur_de_plus_de_100_caracteres()
    {
        var nomUtilisateurTropLong = new string('a', 101);

        Assert.Throws<DomainException>(() =>
            new Utilisateur(Guid.NewGuid(), nomUtilisateurTropLong, "hash", "Nom Complet"));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_utilisateur_de_exactement_100_caracteres()
    {
        var nomUtilisateurLimite = new string('a', 100);

        var utilisateur = new Utilisateur(Guid.NewGuid(), nomUtilisateurLimite, "hash", "Nom Complet");

        Assert.Equal(nomUtilisateurLimite, utilisateur.NomUtilisateur);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_complet_de_plus_de_200_caracteres()
    {
        var nomCompletTropLong = new string('a', 201);

        Assert.Throws<DomainException>(() =>
            new Utilisateur(Guid.NewGuid(), "a.souley", "hash", nomCompletTropLong));
    }

    [Fact]
    public void Constructeur_initialise_un_compte_actif_sans_tentative_echouee()
    {
        var utilisateur = CreerUtilisateur();

        Assert.True(utilisateur.Actif);
        Assert.Equal(0, utilisateur.TentativesEchec);
        Assert.Null(utilisateur.VerrouilleJusquA);
    }

    [Fact]
    public void EnregistrerConnexionReussie_reinitialise_les_tentatives_echouees()
    {
        var utilisateur = CreerUtilisateur();
        utilisateur.EnregistrerEchecConnexion(Maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

        utilisateur.EnregistrerConnexionReussie(Maintenant);

        Assert.Equal(0, utilisateur.TentativesEchec);
        Assert.Null(utilisateur.VerrouilleJusquA);
        Assert.Equal(Maintenant, utilisateur.DerniereConnexion);
    }

    [Fact]
    public void EnregistrerEchecConnexion_ne_verrouille_pas_avant_le_seuil()
    {
        var utilisateur = CreerUtilisateur();

        for (var i = 0; i < 4; i++)
            utilisateur.EnregistrerEchecConnexion(Maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

        Assert.False(utilisateur.EstVerrouille(Maintenant));
        Assert.Equal(4, utilisateur.TentativesEchec);
    }

    [Fact]
    public void EnregistrerEchecConnexion_verrouille_exactement_au_seuil()
    {
        var utilisateur = CreerUtilisateur();

        for (var i = 0; i < 5; i++)
            utilisateur.EnregistrerEchecConnexion(Maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

        Assert.True(utilisateur.EstVerrouille(Maintenant));
        Assert.Equal(Maintenant.AddMinutes(15), utilisateur.VerrouilleJusquA);
    }

    [Fact]
    public void EnregistrerEchecConnexion_pendant_le_verrouillage_prolonge_le_verrouillage()
    {
        var utilisateur = CreerUtilisateur();
        for (var i = 0; i < 5; i++)
            utilisateur.EnregistrerEchecConnexion(Maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

        var uneMinutePlusTard = Maintenant.AddMinutes(1);
        utilisateur.EnregistrerEchecConnexion(uneMinutePlusTard, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

        Assert.True(utilisateur.EstVerrouille(uneMinutePlusTard));
        Assert.Equal(uneMinutePlusTard.AddMinutes(15), utilisateur.VerrouilleJusquA);
    }

    [Fact]
    public void EstVerrouille_redevient_faux_apres_expiration_du_delai()
    {
        var utilisateur = CreerUtilisateur();
        for (var i = 0; i < 5; i++)
            utilisateur.EnregistrerEchecConnexion(Maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

        var apresExpiration = Maintenant.AddMinutes(16);

        Assert.False(utilisateur.EstVerrouille(apresExpiration));
    }

    [Fact]
    public void Un_nouvel_utilisateur_n_a_pas_a_changer_son_mot_de_passe()
    {
        Assert.False(CreerUtilisateur().DoitChangerMotDePasse);
    }

    [Fact]
    public void ChangerMotDePasse_remet_a_zero_les_echecs_et_le_verrou()
    {
        var utilisateur = CreerUtilisateur();
        for (var i = 0; i < 4; i++)
            utilisateur.EnregistrerEchecConnexion(Maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

        utilisateur.ChangerMotDePasse("nouveau-hash", Maintenant);

        Assert.Equal(0, utilisateur.TentativesEchec);
        Assert.Null(utilisateur.VerrouilleJusquA);
    }

    [Fact]
    public void ChangerMotDePasse_remplace_le_hash_et_leve_l_obligation()
    {
        var utilisateur = CreerUtilisateur();
        utilisateur.ReinitialiserMotDePasse("hash-temporaire", Maintenant);
        var version = utilisateur.Version;

        utilisateur.ChangerMotDePasse("nouveau-hash", Maintenant.AddMinutes(1));

        Assert.Equal("nouveau-hash", utilisateur.MotDePasseHash);
        Assert.False(utilisateur.DoitChangerMotDePasse);
        Assert.Equal(version + 1, utilisateur.Version);
        Assert.Equal(Maintenant.AddMinutes(1), utilisateur.DateModification);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ChangerMotDePasse_refuse_un_hash_vide(string? hash)
    {
        Assert.Throws<DomainException>(() => CreerUtilisateur().ChangerMotDePasse(hash!, Maintenant));
    }

    [Fact]
    public void ChangerMotDePasse_refuse_le_meme_hash_que_l_actuel()
    {
        Assert.Throws<DomainException>(() => CreerUtilisateur().ChangerMotDePasse("hash-fictif", Maintenant));
    }

    [Fact]
    public void ReinitialiserMotDePasse_impose_le_changement_et_deverrouille_le_compte()
    {
        var utilisateur = CreerUtilisateur();
        for (var i = 0; i < 5; i++)
            utilisateur.EnregistrerEchecConnexion(Maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));
        var version = utilisateur.Version;

        utilisateur.ReinitialiserMotDePasse("hash-temporaire", Maintenant);

        Assert.Equal("hash-temporaire", utilisateur.MotDePasseHash);
        Assert.True(utilisateur.DoitChangerMotDePasse);
        Assert.Equal(0, utilisateur.TentativesEchec);
        Assert.Null(utilisateur.VerrouilleJusquA);
        Assert.False(utilisateur.EstVerrouille(Maintenant));
        Assert.Equal(version + 1, utilisateur.Version);
        Assert.Equal(Maintenant, utilisateur.DateModification);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void ReinitialiserMotDePasse_refuse_un_hash_vide(string? hash)
    {
        Assert.Throws<DomainException>(() => CreerUtilisateur().ReinitialiserMotDePasse(hash!, Maintenant));
    }

    [Fact]
    public void Desactiver_puis_Activer_bascule_correctement_le_statut()
    {
        var utilisateur = CreerUtilisateur();

        utilisateur.Desactiver(Maintenant);
        Assert.False(utilisateur.Actif);

        utilisateur.Activer(Maintenant);
        Assert.True(utilisateur.Actif);
    }

    [Fact]
    public void Constructeur_sans_telephone_ni_email_ni_doitChanger_garde_le_comportement_par_defaut()
    {
        var utilisateur = CreerUtilisateur();

        Assert.Null(utilisateur.Telephone);
        Assert.Null(utilisateur.Email);
        Assert.False(utilisateur.DoitChangerMotDePasse);
    }

    [Fact]
    public void Constructeur_accepte_telephone_email_et_doitChangerMotDePasse()
    {
        var utilisateur = new Utilisateur(
            Guid.NewGuid(), "a.souley", "hash-fictif", "Aminata Souleymane",
            telephone: "+227 90000000", email: "a.souley@ecole.ne", doitChangerMotDePasse: true);

        Assert.Equal("+227 90000000", utilisateur.Telephone);
        Assert.Equal("a.souley@ecole.ne", utilisateur.Email);
        Assert.True(utilisateur.DoitChangerMotDePasse);
    }
}

using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class AppareilTests
{
    [Fact]
    public void Constructeur_cree_un_appareil_valide()
    {
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(etablissementId, "Tablette Direction", "android");

        Assert.NotEqual(Guid.Empty, appareil.Id);
        Assert.Equal("Tablette Direction", appareil.NomAppareil);
        Assert.Equal("android", appareil.TypeAppareil);
        Assert.Null(appareil.DerniereSync);
    }

    [Fact]
    public void Constructeur_refuse_nom_vide()
    {
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), "", "android"));
    }

    [Fact]
    public void Constructeur_refuse_type_vide()
    {
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), "Tablette", ""));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_appareil_de_exactement_150_caracteres()
    {
        var nom = new string('a', 150);
        var appareil = new Appareil(Guid.NewGuid(), nom, "android");
        Assert.Equal(nom, appareil.NomAppareil);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_appareil_de_151_caracteres()
    {
        var nom = new string('a', 151);
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), nom, "android"));
    }

    [Fact]
    public void Constructeur_accepte_un_type_appareil_de_exactement_50_caracteres()
    {
        var type = new string('a', 50);
        var appareil = new Appareil(Guid.NewGuid(), "Tablette", type);
        Assert.Equal(type, appareil.TypeAppareil);
    }

    [Fact]
    public void Constructeur_refuse_un_type_appareil_de_51_caracteres()
    {
        var type = new string('a', 51);
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), "Tablette", type));
    }

    [Fact]
    public void MarquerSynchronise_met_a_jour_derniere_sync()
    {
        var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
        var dateSync = DateTime.UtcNow;

        appareil.MarquerSynchronise(dateSync, dateSync);

        Assert.Equal(dateSync, appareil.DerniereSync);
        Assert.NotNull(appareil.DateModification);
    }

    /// <summary>Le client desktop génère et possède déjà son propre identifiant d'appareil
    /// (GestionnaireAppareil, utilisé pour le push/pull et le tag des conflits) — l'enregistrement
    /// côté serveur doit réutiliser ce MÊME identifiant plutôt qu'en générer un second, pour qu'un
    /// appareil n'ait jamais deux identités différentes dans les données.</summary>
    [Fact]
    public void Constructeur_avec_id_fourni_utilise_cet_id_plutot_que_d_en_generer_un()
    {
        var idFourni = Guid.NewGuid();
        var appareil = new Appareil(idFourni, Guid.NewGuid(), "Tablette Direction", "android");

        Assert.Equal(idFourni, appareil.Id);
        Assert.Equal("Tablette Direction", appareil.NomAppareil);
        Assert.Equal("android", appareil.TypeAppareil);
    }

    [Fact]
    public void Constructeur_avec_id_fourni_refuse_un_id_vide()
    {
        Assert.Throws<DomainException>(() => new Appareil(Guid.Empty, Guid.NewGuid(), "Tablette", "android"));
    }

    [Fact]
    public void Constructeur_avec_id_fourni_applique_les_memes_validations_que_l_autre_constructeur()
    {
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), Guid.NewGuid(), "", "android"));
    }

[Fact]
public void Constructeur_initialise_le_statut_de_licence_a_EnAttente()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    Assert.Equal(StatutLicenceAppareil.EnAttente, appareil.StatutLicence);
    Assert.NotNull(appareil.DateDebutAttente);
    Assert.Null(appareil.EmpreinteMaterielle);
}

[Fact]
public void EnregistrerContact_memorise_lempreinte_au_premier_contact_sans_toucher_au_statut()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var maintenant = DateTime.UtcNow;

    appareil.EnregistrerContact("empreinte-abc", maintenant);

    Assert.Equal("empreinte-abc", appareil.EmpreinteMaterielle);
    Assert.Equal(StatutLicenceAppareil.EnAttente, appareil.StatutLicence);
}

[Fact]
public void EnregistrerContact_repasse_en_attente_si_lempreinte_change()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var premierContact = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", premierContact);
    appareil.Valider(premierContact);
    Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);

    var deuxiemeContact = premierContact.AddDays(1);
    appareil.EnregistrerContact("empreinte-xyz-differente", deuxiemeContact);

    Assert.Equal(StatutLicenceAppareil.EnAttente, appareil.StatutLicence);
    Assert.Equal(deuxiemeContact, appareil.DateDebutAttente);
    Assert.Equal("empreinte-xyz-differente", appareil.EmpreinteMaterielle);
}

[Fact]
public void EnregistrerContact_ne_fait_rien_si_lempreinte_est_vide()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    appareil.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
    appareil.Valider(DateTime.UtcNow);

    appareil.EnregistrerContact("", DateTime.UtcNow.AddDays(1));
    appareil.EnregistrerContact(null!, DateTime.UtcNow.AddDays(1));

    Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
    Assert.Equal("empreinte-abc", appareil.EmpreinteMaterielle);
}

[Fact]
public void Valider_passe_au_statut_Autorise_et_memorise_la_date()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var maintenant = DateTime.UtcNow;

    appareil.Valider(maintenant);

    Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
    Assert.Equal(maintenant, appareil.DateValidation);
}

[Fact]
public void Refuser_passe_au_statut_Refuse()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    appareil.Refuser(DateTime.UtcNow);
    Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutLicence);
}

[Fact]
public void EstBloque_est_faux_si_autorise_peu_importe_le_temps_ecoule()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var maintenant = DateTime.UtcNow;
    appareil.Valider(maintenant);

    Assert.False(appareil.EstBloque(maintenant.AddYears(1), TimeSpan.FromHours(72)));
}

[Fact]
public void EstBloque_est_vrai_immediatement_si_refuse()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var maintenant = DateTime.UtcNow;
    appareil.Refuser(maintenant);

    Assert.True(appareil.EstBloque(maintenant, TimeSpan.FromHours(72)));
}

[Fact]
public void EstBloque_est_faux_en_attente_avant_le_delai_de_grace_et_vrai_apres()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var creation = DateTime.UtcNow;
    var delai = TimeSpan.FromHours(72);

    Assert.False(appareil.EstBloque(creation.Add(delai).AddMinutes(-1), delai));
    Assert.True(appareil.EstBloque(creation.Add(delai).AddMinutes(1), delai));
}
}

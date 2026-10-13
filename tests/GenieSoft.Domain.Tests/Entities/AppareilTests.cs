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
public void EnregistrerContact_une_empreinte_differente_ne_touche_pas_le_poste_principal()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var premierContact = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", premierContact);
    appareil.Valider(premierContact);

    var deuxiemeContact = premierContact.AddDays(1);
    appareil.EnregistrerContact("empreinte-xyz-differente", deuxiemeContact);

    Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
    Assert.Equal("empreinte-abc", appareil.EmpreinteMaterielle);
    Assert.Equal(premierContact, appareil.DateValidation);
    Assert.Equal("empreinte-xyz-differente", appareil.EmpreinteSecondaire);
    Assert.Equal(StatutLicenceAppareil.EnAttente, appareil.StatutSecondaire);
    Assert.Equal(deuxiemeContact, appareil.DateDebutAttenteSecondaire);
}

[Fact]
public void EnregistrerContact_la_meme_empreinte_secondaire_ne_reinitialise_pas_son_delai()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var t0 = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", t0);
    appareil.Valider(t0);

    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(1));
    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(50));

    Assert.Equal(t0.AddHours(1), appareil.DateDebutAttenteSecondaire);
}

[Fact]
public void EnregistrerContact_refuse_est_permanent_meme_avec_une_nouvelle_empreinte()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var t0 = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", t0);
    appareil.Refuser(t0);

    appareil.EnregistrerContact("empreinte-xyz", t0.AddDays(1));

    Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutLicence);
}

[Fact]
public void EnregistrerContact_une_empreinte_secondaire_refusee_reste_refusee_si_elle_revient()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var t0 = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", t0);
    appareil.Valider(t0);
    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(1));
    appareil.RefuserSecondaire(t0.AddHours(2));

    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(3));

    Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutSecondaire);
}

[Fact]
public void EnregistrerContact_une_troisieme_empreinte_ne_evince_pas_lemplacement_secondaire_refuse()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var t0 = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", t0);
    appareil.Valider(t0);
    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(1));
    appareil.RefuserSecondaire(t0.AddHours(2));

    appareil.EnregistrerContact("empreinte-evil", t0.AddHours(3));

    Assert.Equal("empreinte-copie", appareil.EmpreinteSecondaire);
    Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutSecondaire);

    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(4));
    Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutSecondaire);
}

[Fact]
public void ValiderSecondaire_promeut_lempreinte_secondaire_en_principale()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var t0 = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", t0);
    appareil.Valider(t0);
    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(1));

    appareil.ValiderSecondaire(t0.AddHours(2));

    Assert.Equal("empreinte-copie", appareil.EmpreinteMaterielle);
    Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
    Assert.Equal(t0.AddHours(2), appareil.DateValidation);
    Assert.Null(appareil.EmpreinteSecondaire);
}

[Fact]
public void ValiderSecondaire_refuse_sans_empreinte_secondaire_en_attente()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    Assert.Throws<DomainException>(() => appareil.ValiderSecondaire(DateTime.UtcNow));
}

[Fact]
public void EvaluerLicencePour_empreinte_principale_utilise_les_regles_historiques()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var t0 = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", t0);
    appareil.Valider(t0);

    var (statut, bloque) = appareil.EvaluerLicencePour("empreinte-abc", t0.AddYears(1), TimeSpan.FromHours(72));

    Assert.Equal(StatutLicenceAppareil.Autorise, statut);
    Assert.False(bloque);
}

[Fact]
public void EvaluerLicencePour_empreinte_secondaire_en_attente_se_bloque_apres_le_delai()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var t0 = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", t0);
    appareil.Valider(t0);
    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(1));
    var delai = TimeSpan.FromHours(72);

    var (_, pasEncoreBloque) = appareil.EvaluerLicencePour("empreinte-copie", t0.AddHours(1).Add(delai).AddMinutes(-1), delai);
    var (_, bloqueApres) = appareil.EvaluerLicencePour("empreinte-copie", t0.AddHours(1).Add(delai).AddMinutes(1), delai);

    Assert.False(pasEncoreBloque);
    Assert.True(bloqueApres);
}

[Fact]
public void EvaluerLicencePour_une_troisieme_empreinte_inconnue_est_bloquee_immediatement()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var t0 = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", t0);
    appareil.Valider(t0);
    appareil.EnregistrerContact("empreinte-copie", t0.AddHours(1));

    var (statut, bloque) = appareil.EvaluerLicencePour("empreinte-inconnue", t0.AddHours(2), TimeSpan.FromHours(72));

    Assert.Equal(StatutLicenceAppareil.EnAttente, statut);
    Assert.True(bloque);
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

[Fact]
public void EstBloque_en_attente_sans_date_debut_utilise_la_date_de_creation()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    typeof(GenieSoft.Domain.Common.EntiteBase).GetProperty("DateDebutAttenteInterne");
    // DateDebutAttente est déjà posé par le constructeur (ligne existante) ; ce test
    // couvre le cas d'une ligne reconstruite sans ce champ (push générique, voir Task 17) :
    // on simule directement via la réflexion, comme FusionChampsHelper le ferait.
    typeof(Appareil).GetProperty(nameof(Appareil.DateDebutAttente))!.SetValue(appareil, null);

    var delai = TimeSpan.FromHours(72);
    var creation = appareil.DateCreation;

    Assert.False(appareil.EstBloque(creation.Add(delai).AddMinutes(-1), delai));
    Assert.True(appareil.EstBloque(creation.Add(delai).AddMinutes(1), delai));
}
}

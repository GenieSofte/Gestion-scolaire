using GenieSoft.Domain.Entities;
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
}

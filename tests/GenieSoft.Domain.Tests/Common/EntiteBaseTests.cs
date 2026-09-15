using GenieSoft.Domain.Common;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class EntiteBaseTests
{
    [Fact]
    public void MarquerModifie_renseigne_la_date_de_modification()
    {
        var entite = new EntiteDeTest();
        var maintenant = new DateTime(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

        entite.Modifier(maintenant);

        Assert.Equal(maintenant, entite.DateModification);
    }

    [Fact]
    public void DateModification_est_nulle_par_defaut()
    {
        var entite = new EntiteDeTest();

        Assert.Null(entite.DateModification);
    }

    [Fact]
    public void HorodatagesChamps_vaut_un_objet_JSON_vide_par_defaut()
    {
        var entite = new EntiteDeTest();

        Assert.Equal("{}", entite.HorodatagesChamps);
    }

    [Fact]
    public void MarquerSupprime_renseigne_les_3_champs()
    {
        var entite = new EntiteDeTest();
        var supprimePar = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        entite.MarquerSupprime(supprimePar, maintenant);

        Assert.True(entite.EstSupprime);
        Assert.Equal(maintenant, entite.SupprimeLe);
        Assert.Equal(supprimePar, entite.SupprimeParId);
        Assert.NotNull(entite.DateModification);
    }

    [Fact]
    public void MarquerSupprime_est_idempotent()
    {
        var entite = new EntiteDeTest();
        var premiereSuppression = DateTime.UtcNow;
        entite.MarquerSupprime(Guid.NewGuid(), premiereSuppression);

        entite.MarquerSupprime(Guid.NewGuid(), DateTime.UtcNow.AddMinutes(5));

        Assert.Equal(premiereSuppression, entite.SupprimeLe);
    }

    [Fact]
    public void DefinirHorodatagesChamps_puis_ObtenirHorodatagesChamps_fait_un_aller_retour_fidele()
    {
        var entite = new EntiteDeTest();
        var horodatage = new DateTime(2026, 9, 11, 10, 0, 0, DateTimeKind.Utc);
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = horodatage };

        entite.DefinirHorodatagesChamps(horodatages);
        var relu = entite.ObtenirHorodatagesChamps();

        Assert.Single(relu);
        Assert.Equal(horodatage, relu["Nom"]);
    }
}

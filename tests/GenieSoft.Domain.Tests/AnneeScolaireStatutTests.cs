using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests;

/// <summary>Travail 12a : cycle de vie d'une année scolaire.</summary>
public class AnneeScolaireStatutTests
{
    private static AnneeScolaire Nouvelle() => new(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 31));

    [Fact]
    public void Une_nouvelle_annee_est_en_preparation_puis_s_ouvre_et_se_cloture()
    {
        var a = Nouvelle();
        Assert.Equal(StatutAnneeScolaire.EnPreparation, a.Statut);
        a.Ouvrir(autreEnCours: false, DateTime.UtcNow);
        Assert.Equal(StatutAnneeScolaire.EnCours, a.Statut);
        a.Cloturer(DateTime.UtcNow);
        Assert.True(a.EstCloturee);
    }

    [Fact]
    public void Une_seule_annee_en_cours_a_la_fois() =>
        Assert.Throws<DomainException>(() => Nouvelle().Ouvrir(autreEnCours: true, DateTime.UtcNow));

    [Fact]
    public void Une_annee_jamais_ouverte_ne_se_cloture_pas() =>
        Assert.Throws<DomainException>(() => Nouvelle().Cloturer(DateTime.UtcNow));

    [Fact]
    public void Une_annee_cloturee_ne_se_modifie_plus_et_ne_se_rouvre_qu_avec_un_motif()
    {
        var a = Nouvelle();
        a.Ouvrir(false, DateTime.UtcNow);
        a.Cloturer(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => a.Modifier("X", a.DateDebut, a.DateFin, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => a.Rouvrir("  ", false, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => a.Ouvrir(false, DateTime.UtcNow));

        a.Rouvrir("Erreur de note au 3e trimestre", false, DateTime.UtcNow);
        Assert.Equal(StatutAnneeScolaire.EnCours, a.Statut);
    }
}

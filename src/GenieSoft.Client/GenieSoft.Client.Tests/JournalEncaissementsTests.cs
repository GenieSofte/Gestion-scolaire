using Xunit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Finances;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 17b : onglet Encaissements (tri, regroupement, reçu annulé hors total, périodes, dates).</summary>
public sealed class JournalEncaissementsTests
{
    private static readonly DateTime Aujourdhui = new(2026, 12, 6, 15, 0, 0);

    private static LigneEncaissement Ligne(DateTime date, decimal montant, bool annule = false, string mode = "Espèces", string eleve = "Awa Diallo", string numero = "REC-1") =>
        new(Guid.NewGuid(), date, numero, eleve, "6e A", mode, montant, annule);

    [Fact]
    public void Grouper_met_le_plus_recent_en_haut_avec_un_sous_total_par_jour_puis_par_mois()
    {
        var lignes = new[]
        {
            Ligne(new DateTime(2026, 11, 3, 9, 0, 0), 10000),
            Ligne(new DateTime(2026, 12, 6, 8, 15, 0), 100000),
            Ligne(new DateTime(2026, 12, 6, 9, 42, 0), 45000),
            Ligne(new DateTime(2026, 12, 5, 10, 0, 0), 20000, annule: true),
            Ligne(new DateTime(2026, 11, 20, 10, 0, 0), 5000),
        };

        var groupes = JournalEncaissements.Grouper(lignes, Aujourdhui, recentEnHaut: true);

        Assert.Equal(["Aujourd'hui", "Hier", "Novembre 2026"], groupes.Select(g => g.Titre));
        Assert.Equal(145000m, groupes[0].SousTotal);
        Assert.Equal(new DateTime(2026, 12, 6, 9, 42, 0), groupes[0].Lignes[0].Date);
        Assert.Equal(0m, groupes[1].SousTotal); // reçu annulé : visible, hors total
        Assert.Equal(15000m, groupes[2].SousTotal);
        Assert.Equal(160000m, JournalEncaissements.Total(lignes));
    }

    [Fact]
    public void Grouper_peut_mettre_le_plus_ancien_en_haut()
    {
        var groupes = JournalEncaissements.Grouper([Ligne(Aujourdhui, 1), Ligne(new DateTime(2026, 10, 1), 2)], Aujourdhui, recentEnHaut: false);
        Assert.Equal("Octobre 2026", groupes[0].Titre);
    }

    [Fact]
    public void Bornes_du_mois_precis_et_de_la_semaine()
    {
        var debutAnnee = new DateTime(2026, 9, 1); var finAnnee = new DateTime(2027, 7, 31);
        Assert.Equal((new DateTime(2026, 11, 1), new DateTime(2026, 11, 30)),
            JournalEncaissements.Bornes(PeriodeEncaissements.MoisPrecis, Aujourdhui, new DateTime(2026, 11, 15), debutAnnee, finAnnee, null, null));
        // Dimanche 6 décembre : la semaine commence le lundi 30 novembre.
        Assert.Equal((new DateTime(2026, 11, 30), new DateTime(2026, 12, 6)),
            JournalEncaissements.Bornes(PeriodeEncaissements.Semaine, Aujourdhui, Aujourdhui, debutAnnee, finAnnee, null, null));
    }

    [Fact]
    public void Filtrer_par_dates_mode_et_recherche()
    {
        var lignes = new[]
        {
            Ligne(new DateTime(2026, 11, 10), 1, mode: "Espèces", eleve: "Awa Diallo", numero: "REC-0001"),
            Ligne(new DateTime(2026, 11, 12), 2, mode: "Mobile Money", eleve: "Moussa Koné", numero: "REC-0002"),
            Ligne(new DateTime(2026, 12, 1), 3, mode: "Espèces", eleve: "Moussa Koné", numero: "REC-0003"),
        };
        var novembre = JournalEncaissements.Filtrer(lignes, new DateTime(2026, 11, 1), new DateTime(2026, 11, 30), null, null).ToList();
        Assert.Equal(2, novembre.Count);
        Assert.Single(JournalEncaissements.Filtrer(lignes, new DateTime(2026, 11, 1), new DateTime(2026, 12, 31), "Mobile Money", null));
        Assert.Single(JournalEncaissements.Filtrer(lignes, new DateTime(2026, 11, 1), new DateTime(2026, 12, 31), null, "rec-0003"));
    }

    [Fact]
    public void VerifierDates_donne_un_message_clair()
    {
        var debutAnnee = new DateTime(2026, 9, 1); var finAnnee = new DateTime(2027, 7, 31);
        Assert.Null(JournalEncaissements.VerifierDates(new DateTime(2026, 10, 1), new DateTime(2026, 10, 31), debutAnnee, finAnnee));
        Assert.Equal("La date de début doit être avant la date de fin.",
            JournalEncaissements.VerifierDates(new DateTime(2026, 11, 1), new DateTime(2026, 10, 1), debutAnnee, finAnnee));
        Assert.StartsWith("Choisissez des dates dans l'année scolaire",
            JournalEncaissements.VerifierDates(new DateTime(2026, 8, 1), new DateTime(2026, 10, 1), debutAnnee, finAnnee));
        Assert.NotNull(JournalEncaissements.VerifierDates(null, new DateTime(2026, 10, 1), debutAnnee, finAnnee));
    }

    [Fact]
    public void Construire_prend_le_mode_des_paiements_du_recu()
    {
        var especes = Guid.NewGuid(); var mobile = Guid.NewGuid(); var eleve = Guid.NewGuid();
        var r1 = new RecuApiDto(Guid.NewGuid(), "REC-1", eleve, null, 30000, null, new DateTime(2026, 12, 1), null, false, null);
        var r2 = new RecuApiDto(Guid.NewGuid(), "REC-2", eleve, null, 10000, null, new DateTime(2026, 12, 2), null, true, "Erreur");
        PaiementApiDto[] paiements =
        [
            new(Guid.NewGuid(), eleve, Guid.NewGuid(), 20000, new DateTime(2026, 12, 1), especes, null, r1.Id, null),
            new(Guid.NewGuid(), eleve, Guid.NewGuid(), 10000, new DateTime(2026, 12, 1), mobile, null, r1.Id, null),
            new(Guid.NewGuid(), eleve, Guid.NewGuid(), 10000, new DateTime(2026, 12, 2), especes, null, r2.Id, null),
        ];
        var modes = new Dictionary<Guid, string> { [especes] = "Espèces", [mobile] = "Mobile Money" };

        var lignes = JournalEncaissements.Construire([r1, r2], paiements, modes, _ => ("Awa Diallo", "6e A"));

        Assert.Equal("Plusieurs modes", lignes[0].Mode);
        Assert.Equal("Espèces", lignes[1].Mode);
        Assert.True(lignes[1].Annule);
        Assert.Equal("30 000 FCFA", lignes[0].TexteMontant);
    }
}

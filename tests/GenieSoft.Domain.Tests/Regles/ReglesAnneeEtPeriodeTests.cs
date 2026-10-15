using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

public class ReglesAnneeEtPeriodeTests
{
    private static readonly DateTime Debut = new(2026, 9, 1);
    private static readonly DateTime Fin = new(2027, 6, 30);

    private static AnneeExistante Annee(string libelle, DateTime debut, DateTime fin) => new(Guid.NewGuid(), libelle, debut, fin);

    // ---------- Année ----------

    [Fact]
    public void Une_annee_valide_ne_donne_ni_erreur_ni_avertissement()
    {
        var resultat = ReglesAnneeScolaire.Valider("2026-2027", Debut, Fin, []);

        Assert.True(resultat.EstValide);
        Assert.Empty(resultat.Avertissements);
    }

    [Fact]
    public void Un_libelle_vide_est_refuse_avec_un_exemple()
    {
        var resultat = ReglesAnneeScolaire.Valider("  ", Debut, Fin, []);

        Assert.Equal("Le libellé est obligatoire (ex. « 2027-2028 »).", resultat.Erreur(ReglesAnneeScolaire.ChampLibelle));
    }

    [Fact]
    public void Un_libelle_trop_long_ou_avec_un_chevron_est_refuse()
    {
        Assert.Equal("Le libellé ne peut pas dépasser 50 caractères.", ReglesAnneeScolaire.Valider(new string('a', 51), Debut, Fin, []).Erreur("Libelle"));
        Assert.StartsWith("Le libellé contient des caractères non autorisés", ReglesAnneeScolaire.Valider("<b>2026</b>", Debut, Fin, []).Erreur("Libelle"));
    }

    [Fact]
    public void Un_libelle_deja_pris_est_refuse_sans_tenir_compte_de_la_casse_des_accents_ni_des_espaces()
    {
        var existantes = new[] { Annee("Année 2026", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)) };

        var resultat = ReglesAnneeScolaire.Valider("annee2026", Debut, Fin, existantes);

        Assert.Equal("Une année nommée Année 2026 existe déjà.", resultat.Erreur("Libelle"));
    }

    [Fact]
    public void Modifier_une_annee_ne_la_compare_pas_a_elle_meme()
    {
        var existante = Annee("2026-2027", Debut, Fin);

        var resultat = ReglesAnneeScolaire.Valider("2026-2027", Debut, Fin, [existante], ignorerId: existante.Id);

        Assert.True(resultat.EstValide);
    }

    [Fact]
    public void Les_dates_obligatoires_et_leur_ordre_sont_controles()
    {
        var sansDates = ReglesAnneeScolaire.Valider("2026-2027", null, null, []);
        var inversees = ReglesAnneeScolaire.Valider("2026-2027", Fin, Debut, []);

        Assert.Equal("La date de début est obligatoire.", sansDates.Erreur("DateDebut"));
        Assert.Equal("La date de fin est obligatoire.", sansDates.Erreur("DateFin"));
        Assert.Equal("La date de fin doit être postérieure à la date de début.", inversees.Erreur("DateFin"));
    }

    [Fact]
    public void Une_date_hors_de_2000_2100_est_une_faute_de_frappe_probable()
    {
        var debutTropAncien = ReglesAnneeScolaire.Valider("X", new DateTime(1999, 9, 1), new DateTime(2000, 6, 30), []);
        var finTropLointaine = ReglesAnneeScolaire.Valider("X", new DateTime(2100, 9, 1), new DateTime(2101, 6, 30), []);

        Assert.Equal("La date de début doit se situer entre 2000 et 2100.", debutTropAncien.Erreur("DateDebut"));
        Assert.Equal("La date de fin doit se situer entre 2000 et 2100.", finTropLointaine.Erreur("DateFin"));
    }

    [Fact]
    public void Une_duree_inferieure_a_un_mois_ou_superieure_a_dix_huit_mois_est_refusee()
    {
        var trop_courte = ReglesAnneeScolaire.Valider("X", Debut, Debut.AddDays(10), []);
        var trop_longue = ReglesAnneeScolaire.Valider("X", Debut, Debut.AddMonths(20), []);

        Assert.Equal("Une année scolaire dure au moins un mois : vérifiez les dates.", trop_courte.Erreur("DateFin"));
        Assert.Equal("Une année scolaire ne peut pas dépasser 18 mois : vérifiez les dates.", trop_longue.Erreur("DateFin"));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(15)]
    public void Une_duree_inhabituelle_donne_un_avertissement_sans_bloquer(int mois)
    {
        var resultat = ReglesAnneeScolaire.Valider("2026-2027", Debut, Debut.AddMonths(mois), []);

        Assert.True(resultat.EstValide);
        Assert.Contains("inhabituel", resultat.Avertissement("DateFin"));
    }

    [Fact]
    public void Deux_annees_ne_peuvent_pas_se_chevaucher_et_le_message_nomme_l_autre()
    {
        var existantes = new[] { Annee("2026-2027", Debut, Fin) };

        var resultat = ReglesAnneeScolaire.Valider("2027", new DateTime(2027, 3, 1), new DateTime(2027, 12, 31), existantes);

        Assert.Equal("Ces dates chevauchent celles de l'année 2026-2027 (01/09/2026 – 30/06/2027). Corrigez les dates.", resultat.Erreur("DateFin"));
    }

    [Fact]
    public void Une_annee_qui_commence_le_lendemain_de_la_precedente_ne_chevauche_pas()
    {
        var existantes = new[] { Annee("2026-2027", Debut, Fin) };

        var resultat = ReglesAnneeScolaire.Valider("2027-2028", Fin.AddDays(1), Fin.AddDays(1).AddMonths(10), existantes);

        Assert.True(resultat.EstValide);
    }

    [Fact]
    public void Un_libelle_en_forme_d_annees_qui_ne_correspond_pas_aux_dates_donne_un_avertissement()
    {
        var resultat = ReglesAnneeScolaire.Valider("2025-2026", Debut, Fin, []);

        Assert.True(resultat.EstValide);
        Assert.Equal("Le libellé 2025-2026 ne correspond pas aux dates saisies (2026 → 2027). Vérifiez l'un ou l'autre.", resultat.Avertissement("Libelle"));
    }

    [Fact]
    public void Reduire_une_annee_sous_une_de_ses_periodes_est_refuse()
    {
        var periodes = new[]
        {
            new PeriodeExistante(Guid.NewGuid(), "Trimestre 1", Debut, new DateTime(2026, 12, 20)),
            new PeriodeExistante(Guid.NewGuid(), "Trimestre 3", new DateTime(2027, 4, 1), Fin),
        };

        var finReduite = ReglesAnneeScolaire.Valider("2026-2027", Debut, new DateTime(2027, 5, 31), [], periodesDeLAnnee: periodes);
        var debutRetarde = ReglesAnneeScolaire.Valider("2026-2027", new DateTime(2026, 10, 1), Fin, [], periodesDeLAnnee: periodes);

        Assert.StartsWith("La période « Trimestre 3 »", finReduite.Erreur("DateFin"));
        Assert.Contains("dépasserait la fin de l'année", finReduite.Erreur("DateFin"));
        Assert.StartsWith("La période « Trimestre 1 »", debutRetarde.Erreur("DateDebut"));
        Assert.Contains("commencerait avant l'année", debutRetarde.Erreur("DateDebut"));
    }

    [Fact]
    public void SuggererLibelle_propose_deux_annees_ou_une_annee_civile()
    {
        Assert.Equal("2026-2027", ReglesAnneeScolaire.SuggererLibelle(Debut, Fin));
        Assert.Equal("2026", ReglesAnneeScolaire.SuggererLibelle(new DateTime(2026, 1, 5), new DateTime(2026, 12, 15)));
    }

    [Fact]
    public void LeverSiInvalide_leve_le_premier_message()
    {
        var resultat = ReglesAnneeScolaire.Valider("", null, null, []);

        var erreur = Assert.Throws<DomainException>(resultat.LeverSiInvalide);
        Assert.Equal("Le libellé est obligatoire (ex. « 2027-2028 »).", erreur.Message);
    }

    // ---------- Période ----------

    private static readonly BornesAnnee Bornes = new("2026-2027", Debut, Fin);

    [Fact]
    public void Une_periode_valide_dans_son_annee_est_acceptee()
    {
        var resultat = ReglesPeriodeNotation.Valider("Trimestre 1", Debut, new DateTime(2026, 11, 30), Bornes, []);

        Assert.True(resultat.EstValide);
    }

    [Fact]
    public void Une_periode_qui_depasse_son_annee_est_refusee_avec_les_dates_de_l_annee()
    {
        var avant = ReglesPeriodeNotation.Valider("T1", new DateTime(2026, 8, 1), new DateTime(2026, 11, 30), Bornes, []);
        var apres = ReglesPeriodeNotation.Valider("T3", new DateTime(2027, 4, 1), new DateTime(2027, 8, 30), Bornes, []);

        Assert.Equal("Cette période dépasse les dates de l'année 2026-2027 (01/09/2026 – 30/06/2027).", avant.Erreur("DateDebut"));
        Assert.Equal("Cette période dépasse les dates de l'année 2026-2027 (01/09/2026 – 30/06/2027).", apres.Erreur("DateFin"));
    }

    [Fact]
    public void Deux_periodes_ne_se_chevauchent_pas()
    {
        var autres = new[] { new PeriodeExistante(Guid.NewGuid(), "Trimestre 1", Debut, new DateTime(2026, 12, 20)) };

        var resultat = ReglesPeriodeNotation.Valider("Trimestre 2", new DateTime(2026, 12, 1), new DateTime(2027, 3, 1), Bornes, autres);

        Assert.Equal("Cette période chevauche « Trimestre 1 » (01/09/2026 – 20/12/2026).", resultat.Erreur("DateFin"));
    }

    [Fact]
    public void Un_nom_deja_pris_dans_l_annee_est_refuse()
    {
        var autres = new[] { new PeriodeExistante(Guid.NewGuid(), "Trimestre 1", Debut, new DateTime(2026, 12, 20)) };

        var resultat = ReglesPeriodeNotation.Valider("TRIMESTRE 1", new DateTime(2027, 1, 5), new DateTime(2027, 3, 31), Bornes, autres);

        Assert.Equal("Une période nommée Trimestre 1 existe déjà dans cette année scolaire.", resultat.Erreur("Nom"));
    }

    [Fact]
    public void Un_grand_trou_entre_deux_periodes_donne_un_avertissement()
    {
        var autres = new[] { new PeriodeExistante(Guid.NewGuid(), "Trimestre 1", Debut, new DateTime(2026, 10, 31)) };

        var resultat = ReglesPeriodeNotation.Valider("Trimestre 2", new DateTime(2027, 1, 15), new DateTime(2027, 3, 31), Bornes, autres);

        Assert.True(resultat.EstValide);
        Assert.Contains("jours entre « Trimestre 1 » et cette période", resultat.Avertissement("DateDebut"));
    }

    [Fact]
    public void Les_conges_habituels_entre_deux_periodes_ne_donnent_pas_d_avertissement()
    {
        var autres = new[] { new PeriodeExistante(Guid.NewGuid(), "Trimestre 1", Debut, new DateTime(2026, 12, 20)) };

        var resultat = ReglesPeriodeNotation.Valider("Trimestre 2", new DateTime(2027, 1, 5), new DateTime(2027, 3, 31), Bornes, autres);

        Assert.True(resultat.EstValide);
        Assert.Empty(resultat.Avertissements);
    }

    [Fact]
    public void Modifier_une_periode_ne_la_compare_pas_a_elle_meme()
    {
        var existante = new PeriodeExistante(Guid.NewGuid(), "Trimestre 1", Debut, new DateTime(2026, 12, 20));

        var resultat = ReglesPeriodeNotation.Valider("Trimestre 1", Debut, new DateTime(2026, 12, 25), Bornes, [existante], ignorerId: existante.Id);

        Assert.True(resultat.EstValide);
    }
}

using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 17a-c : bloc « Année » lisible, menu trié et coché, message après changement, statut inconnu signalé.</summary>
public class Travail17AnneeTests
{
    private static readonly AnneeScolaireApiDto Ancienne = new(Guid.NewGuid(), "2025-2026", new(2025, 9, 1), new(2026, 7, 31), "Cloturee");
    private static readonly AnneeScolaireApiDto Courante = new(Guid.NewGuid(), "2026-2027", new(2026, 9, 1), new(2027, 7, 31), "EnCours");
    private static readonly AnneeScolaireApiDto Suivante = new(Guid.NewGuid(), "2027-2028", new(2027, 9, 1), new(2028, 7, 31), "EnPreparation");

    [Theory]
    [InlineData("2026-2027", "26-27")]
    [InlineData("2026/2027", "26-27")]
    [InlineData(" 2026 - 2027 ", "26-27")]
    [InlineData("Année pilote", "Année pilote")]
    public void Le_libelle_court_tient_dans_la_barre_repliee(string libelle, string attendu) =>
        Assert.Equal(attendu, AppShell.LibelleCourt(libelle));

    [Fact]
    public void Le_menu_va_de_la_plus_recente_a_la_plus_ancienne_et_coche_l_annee_affichee()
    {
        var choix = AppShell.ConstruireChoix([Ancienne, Suivante, Courante], Courante.Id);

        Assert.Equal(["2027-2028", "2026-2027", "2025-2026"], choix.Select(c => c.Libelle));
        Assert.Equal([false, true, false], choix.Select(c => c.EstSelectionnee));
        Assert.Equal(["En préparation", "En cours", "Clôturée · lecture seule"], choix.Select(c => c.StatutTexte));
    }

    [Fact]
    public void Un_statut_inconnu_ne_se_fait_plus_passer_pour_en_cours()
    {
        Assert.Equal("Statut à vérifier", AppShell.TexteStatutAnnee("Bizarre"));
        Assert.Equal("Statut à vérifier", AppShell.TexteStatutAnnee(""));
    }

    [Fact]
    public void Le_message_dit_quelle_annee_on_consulte_et_si_elle_se_modifie()
    {
        Assert.Equal("Vous consultez 2025-2026 : année clôturée, lecture seule.", AppShell.MessageChangementAnnee(Ancienne));
        Assert.Equal("Vous consultez 2026-2027, l'année en cours.", AppShell.MessageChangementAnnee(Courante));
        Assert.Equal("Vous consultez 2027-2028 : année en préparation.", AppShell.MessageChangementAnnee(Suivante));
    }
}

/// <summary>Travail 17d-e : le voyant dit la vraie cause ; le rouge seulement quand quelqu'un doit agir.</summary>
public class Travail17SynchroTests
{
    private static readonly DateTime Maintenant = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Hors_ligne_n_est_jamais_rouge_et_rappelle_doucement_au_dela_de_7_jours()
    {
        var (v1, t1) = AppShell.EtatVoyantSynchro(152, Maintenant.AddDays(-3), Maintenant, CauseEchecSynchro.HorsLigne);
        Assert.Equal("horsligne", v1);
        Assert.Equal("Hors ligne · 152 saisies gardées sur ce poste. Elles partiront dès la reconnexion.", t1);

        var (v2, t2) = AppShell.EtatVoyantSynchro(152, Maintenant.AddDays(-33), Maintenant, CauseEchecSynchro.HorsLigne);
        Assert.Equal("horsligne", v2);
        Assert.Contains("Hors ligne depuis 33 jours", t2);
        Assert.DoesNotContain("administrateur", t2);
    }

    [Fact]
    public void Session_et_version_sont_rouges_tout_de_suite_avec_l_action_a_faire()
    {
        var (v1, t1) = AppShell.EtatVoyantSynchro(1, Maintenant.AddHours(-1), Maintenant, CauseEchecSynchro.Session);
        Assert.Equal("bloque", v1);
        Assert.Contains("Reconnectez-vous en ligne pour reprendre l'envoi de 1 saisie", t1);

        var (v2, t2) = AppShell.EtatVoyantSynchro(4, Maintenant.AddHours(-1), Maintenant, CauseEchecSynchro.PosteTropAncien);
        Assert.Equal("bloque", v2);
        Assert.Contains("doit être mis à jour", t2);
    }

    [Fact]
    public void Un_refus_du_serveur_devient_rouge_apres_2_jours_seulement()
    {
        Assert.Equal("attente", AppShell.EtatVoyantSynchro(3, Maintenant.AddDays(-1), Maintenant, CauseEchecSynchro.Refus).Voyant);
        var (v, t) = AppShell.EtatVoyantSynchro(3, Maintenant.AddDays(-5), Maintenant, CauseEchecSynchro.Refus);
        Assert.Equal("bloque", v);
        Assert.Contains("refuse l'envoi depuis 5 jours", t);
    }

    [Fact]
    public void Sans_echec_connu_on_attend_simplement()
    {
        Assert.Equal("attente", AppShell.EtatVoyantSynchro(3, Maintenant.AddDays(-30), Maintenant, null).Voyant);
        Assert.Equal("ok", AppShell.EtatVoyantSynchro(0, Maintenant.AddDays(-30), Maintenant, CauseEchecSynchro.Refus).Voyant);
    }

    [Theory]
    [InlineData(null, CauseEchecSynchro.HorsLigne)]
    [InlineData(System.Net.HttpStatusCode.ServiceUnavailable, CauseEchecSynchro.HorsLigne)]
    [InlineData(System.Net.HttpStatusCode.BadGateway, CauseEchecSynchro.HorsLigne)]
    [InlineData(System.Net.HttpStatusCode.TooManyRequests, CauseEchecSynchro.HorsLigne)]
    [InlineData(System.Net.HttpStatusCode.Unauthorized, CauseEchecSynchro.Session)]
    [InlineData(System.Net.HttpStatusCode.BadRequest, CauseEchecSynchro.Refus)]
    [InlineData(System.Net.HttpStatusCode.Conflict, CauseEchecSynchro.Refus)]
    public void La_cause_reseau_est_bien_classee(System.Net.HttpStatusCode? statut, CauseEchecSynchro attendue) =>
        Assert.Equal(attendue, ServiceSynchronisationArrierePlan.CauseReseau(statut));

    [Theory]
    [InlineData(152, 0, "Synchronisation réussie. 152 saisies envoyées.")]
    [InlineData(1, 0, "Synchronisation réussie. 1 saisie envoyée.")]
    [InlineData(0, 0, "Synchronisation réussie. Tout est à jour.")]
    [InlineData(10, 4, "Synchronisation réussie. 6 saisies envoyées. 4 en cours d'envoi.")]
    public void Le_message_de_reussite_dit_ce_qui_est_parti(int avant, int apres, string attendu) =>
        Assert.Equal(attendu, AppShell.MessageSynchroReussie(avant, apres));
}

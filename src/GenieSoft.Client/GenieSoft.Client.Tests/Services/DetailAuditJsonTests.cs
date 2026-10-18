using System;
using System.Text.Json;
using System.Text.RegularExpressions;
using GenieSoft.Client.ViewModels.JournalAudit;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Le détail du journal d'audit ne montre JAMAIS de JSON brut, d'échappement (« é ») ni d'identifiant (RAPPORT.md §104). Le journal contient deux formats : « Clé=Valeur »
/// (services locaux) et du JSON écrit par les gestionnaires du serveur. Les charges utiles ci-dessous sont fabriquées avec le MÊME <see cref="JsonSerializer"/> et les mêmes
/// objets anonymes que ces gestionnaires (CreerPaiement, CreerDepense, AnnulerRecu, CreerUtilisateur, ReinitialiserMotDePasse, PousserChangements), pas écrites à la main.</summary>
public class DetailAuditJsonTests
{
    private static string F(decimal montant) => MontantsFcfa.Formater(montant);

    private static readonly Regex Technique = new(@"[{}\[\]""]|\\u[0-9A-Fa-f]{4}|[0-9a-f]{8}-[0-9a-f]{4}-", RegexOptions.IgnoreCase);

    private static void AssertLisible(string detail) =>
        Assert.False(Technique.IsMatch(detail), $"Le détail montre un élément technique : {detail}");

    [Fact]
    public void Un_paiement_enregistre_par_le_serveur_montre_le_montant_et_aucun_identifiant()
    {
        var json = JsonSerializer.Serialize(new { Montant = 45000m, EleveId = Guid.NewGuid(), EcheancierId = Guid.NewGuid() });

        var detail = LibellesAudit.Detail(null, json);

        Assert.Equal($"Montant : {F(45000m)}", detail);
        AssertLisible(detail);
    }

    [Fact]
    public void Un_paiement_pousse_par_la_synchronisation_sans_montant_ne_montre_rien_de_technique()
    {
        var sansMontant = JsonSerializer.Serialize(new { Montant = (decimal?)null, EleveId = (Guid?)Guid.NewGuid() });
        var avecMontant = JsonSerializer.Serialize(new { Montant = (decimal?)12500.50m, EleveId = (Guid?)Guid.NewGuid() });

        Assert.Equal("—", LibellesAudit.Detail(null, sansMontant));
        Assert.Equal($"Montant : {F(12500.50m)}", LibellesAudit.Detail(null, avecMontant));
    }

    [Fact]
    public void Un_motif_d_annulation_accentue_est_decode()
    {
        var json = JsonSerializer.Serialize(new { MotifAnnulation = "Erreur de saisie : montant réglé à l'économat" });
        Assert.Contains("\\u00E9", json); // c'est bien ce que la base contient

        var detail = LibellesAudit.Detail(null, json);

        Assert.Equal("Motif d'annulation : Erreur de saisie : montant réglé à l'économat", detail);
        AssertLisible(detail);
    }

    [Fact]
    public void La_creation_d_un_compte_par_le_serveur_se_lit_comme_celle_du_poste()
    {
        var json = JsonSerializer.Serialize(new { NomUtilisateur = "mtraore", NomComplet = "Moussa Traoré" });

        Assert.Equal("Compte : mtraore · Nom : Moussa Traoré", LibellesAudit.Detail(null, json));
    }

    [Fact]
    public void Un_drapeau_interne_n_est_pas_montre()
    {
        Assert.Equal("—", LibellesAudit.Detail(null, JsonSerializer.Serialize(new { reinitialisation = true })));
    }

    [Fact]
    public void Une_depense_montre_le_montant_et_le_fournisseur_sans_la_categorie_en_identifiant()
    {
        var json = JsonSerializer.Serialize(new { Montant = 80000m, CategorieDepenseId = Guid.NewGuid(), Fournisseur = "Société Générale d'Équipement" });

        var detail = LibellesAudit.Detail(null, json);

        Assert.Equal($"Montant : {F(80000m)} · Fournisseur : Société Générale d'Équipement", detail);
        AssertLisible(detail);
    }

    [Fact]
    public void Un_montant_json_avec_decimales_inutiles_se_lit_sans_elles()
    {
        Assert.Equal($"Montant : {F(45000m)}", LibellesAudit.Detail(null, "{\"Montant\":45000.00}"));
        Assert.Equal($"Montant : {F(45000m)}", LibellesAudit.Detail(null, "{\"Montant\":4.5E4}"));
    }

    [Fact]
    public void Un_json_modifie_montre_l_ancien_puis_le_nouveau()
    {
        var detail = LibellesAudit.Detail("{\"Montant\":45000,\"Fournisseur\":\"Dépôt\"}", "{\"Montant\":50000,\"Fournisseur\":\"Dépôt\"}");

        Assert.Equal($"Fournisseur : Dépôt · Montant : {F(45000m)} → {F(50000m)}", detail);
    }

    [Fact]
    public void Un_objet_imbrique_un_tableau_un_booleen_et_un_nul_se_lisent_sans_symbole()
    {
        var detail = LibellesAudit.Detail(null, "{\"Role\":{\"Nom\":\"Comptable\"},\"Classes\":[\"6ème\",\"5ème\"],\"Actif\":true,\"Vide\":null}");

        Assert.Equal("Nom : Comptable · Classes : 6ème, 5ème · Actif : Oui", detail);
        AssertLisible(detail);
    }

    [Theory]
    [InlineData("{\"Montant\":45000")]
    [InlineData("{Montant:45000,\"Nom\":\"Cantine\"}")]
    [InlineData("[1,2")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("{\"\":\"\"}")]
    public void Un_json_incomplet_ou_vide_ne_leve_pas_et_ne_montre_ni_accolade_ni_guillemet(string brut)
    {
        var detail = LibellesAudit.Detail(null, brut);

        AssertLisible(detail);
    }

    [Fact]
    public void Un_echappement_unicode_reste_dans_un_texte_libre_est_decode()
    {
        Assert.Equal("Nom : Réunion", LibellesAudit.Detail(null, "Nom=R\\u00E9union"));
    }

    [Fact]
    public void Les_caracteres_invisibles_ou_de_remplacement_et_les_retours_a_la_ligne_ne_sont_pas_montres()
    {
        var detail = LibellesAudit.Detail(null, "Nom=Cantine� ​\n  du\tmatin\u0000");

        Assert.Equal("Nom : Cantine du matin", detail);
    }

    [Fact]
    public void Une_valeur_demesuree_est_tronquee_avec_des_points_de_suspension()
    {
        var detail = LibellesAudit.Detail(null, "Nom=" + new string('a', 500));

        Assert.StartsWith("Nom : aaa", detail);
        Assert.EndsWith("…", detail);
        Assert.True(detail.Length <= "Nom : ".Length + 160, $"Longueur {detail.Length}");
    }

    [Theory]
    [InlineData("Cycle=College", "Cycle : Collège")]
    [InlineData("Cycle=Lycee", "Cycle : Lycée")]
    [InlineData("Cycle=Prescolaire", "Cycle : Préscolaire")]
    [InlineData("Examen=aucun", "Examen : Aucun")]
    [InlineData("Examen=Baccalaureat", "Examen : Baccalauréat")]
    [InlineData("Examen=BacPro", "Examen : Bac Pro")]
    [InlineData("Seuil=10.5", "Seuil de passage : 10,5")]
    public void Les_valeurs_enumerees_et_le_seuil_se_lisent_en_francais(string brut, string attendu)
    {
        Assert.Equal(attendu, LibellesAudit.Detail(null, brut));
    }

    [Fact]
    public void Un_nom_de_type_de_frais_n_est_jamais_traduit_comme_une_valeur_enumeree()
    {
        // « Cap », « College » dans un NOM saisi par l'utilisateur : seules les clés Cycle/Examen sont traduites.
        Assert.Equal("Nom : College", LibellesAudit.Detail(null, "Nom=College"));
        Assert.Equal("Type : Cap", LibellesAudit.Detail(null, "Type=Cap"));
    }

    [Fact]
    public void Un_identifiant_dans_le_format_cle_valeur_est_aussi_ecarte()
    {
        Assert.Equal("Nom : Cantine", LibellesAudit.Detail(null, $"Nom=Cantine;NiveauId={Guid.NewGuid()}"));
    }

    [Theory]
    [InlineData("2026-09-01", "01/09/2026")]
    [InlineData("2026-09-01T00:00:00Z", "01/09/2026")]
    [InlineData("2026-09-01T00:00:00", "01/09/2026")]
    public void Une_date_iso_se_lit_jour_mois_annee(string brut, string attendu)
    {
        Assert.Equal($"Début : {attendu}", LibellesAudit.Detail(null, $"DateDebut={brut}"));
    }

    [Fact]
    public void Une_date_iso_avec_heure_est_ramenee_a_l_heure_du_poste()
    {
        var utc = new DateTime(2026, 9, 1, 14, 30, 0, DateTimeKind.Utc);

        var detail = LibellesAudit.Detail(null, $"DateDebut={utc:yyyy-MM-ddTHH:mm:ssZ}");

        Assert.Equal($"Début : {utc.ToLocalTime():dd/MM/yyyy HH:mm}", detail);
    }

    [Fact]
    public void Une_date_deja_formatee_par_les_services_locaux_reste_inchangee()
    {
        Assert.Equal("Libellé : 2026-2027 · Début : 01/09/2026 · Fin : 30/06/2027", LibellesAudit.Detail(null, "Libelle=2026-2027;DateDebut=01/09/2026;DateFin=30/06/2027"));
    }
}

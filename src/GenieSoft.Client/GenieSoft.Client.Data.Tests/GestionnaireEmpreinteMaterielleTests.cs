using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class GestionnaireEmpreinteMaterielleTests
{
    [Fact]
    public void Calculer_renvoie_toujours_la_meme_valeur_sur_le_meme_poste()
    {
        var premier = GestionnaireEmpreinteMaterielle.Calculer();
        var second = GestionnaireEmpreinteMaterielle.Calculer();

        Assert.Equal(premier, second);
    }

    /// <summary>Important #1 (2e revue finale du 2026-10-13) : sur CE poste de
    /// développement/CI (Linux avec /etc/machine-id présent), Calculer() suit toujours la
    /// branche source-stable trouvée, donc non vide et hashée en 64 caractères — cette
    /// assertion ne couvre PAS le vrai repli "aucune source stable" (macOS, ou
    /// Windows/Linux sans accès au registre/à machine-id), qui ne peut pas être forcé
    /// depuis un test unitaire sans mocker le système de fichiers/le registre (hors de
    /// portée de cette classe statique). Voir
    /// Calculer_repli_sans_source_stable_renvoie_une_chaine_vide_ci_dessous pour ce que le
    /// repli DOIT faire, documenté plutôt que testé directement.</summary>
    [Fact]
    public void Calculer_renvoie_une_chaine_non_vide_quand_une_source_stable_existe()
    {
        Assert.False(string.IsNullOrWhiteSpace(GestionnaireEmpreinteMaterielle.Calculer()));
    }

    [Fact]
    public void Calculer_renvoie_un_hash_hexadecimal_de_64_caracteres_quand_une_source_stable_existe()
    {
        // SHA-256 en hexadécimal minuscule : toujours 64 caractères quand une source stable
        // est trouvée (registre Windows, /etc/machine-id) — PAS le cas du repli "aucune
        // source stable", voir le test suivant.
        var empreinte = GestionnaireEmpreinteMaterielle.Calculer();
        Assert.Equal(64, empreinte.Length);
        Assert.Matches("^[0-9a-f]{64}$", empreinte);
    }

    // ---- Important #1 (2e revue finale du 2026-10-13) : CalculerDepuisSource est la partie
    // pure de Calculer(), extraite pour être testable directement sans dépendre de
    // l'OS/du registre — LireSourceStable() ne peut pas être forcée sur sa branche
    // "aucune source stable" depuis un test unitaire, mais ce qu'elle produit DANS ce cas
    // (string.Empty) peut, lui, être injecté directement. ----

    /// <summary>Le défaut corrigé : avant, CalculerDepuisSource(string.Empty) (alors le
    /// corps même de Calculer()) hashait inconditionnellement sa source, y compris déjà
    /// vide — produisant le hash CONSTANT de la chaîne vide (une valeur réelle, non vide,
    /// 64 caractères), jamais une empreinte réellement vide. Cela annulait tout l'effet du
    /// repli "aucune source stable" (Task 16) : Appareil.EnregistrerContact ne traite comme
    /// "rien à communiquer" qu'une empreinte IsNullOrWhiteSpace, jamais déclenchée par un
    /// hash non-vide.</summary>
    [Fact]
    public void CalculerDepuisSource_avec_une_source_vide_renvoie_une_chaine_vide()
    {
        Assert.Equal(string.Empty, GestionnaireEmpreinteMaterielle.CalculerDepuisSource(string.Empty));
    }

    [Fact]
    public void CalculerDepuisSource_avec_une_source_non_vide_renvoie_son_hash_sha256()
    {
        var empreinte = GestionnaireEmpreinteMaterielle.CalculerDepuisSource("source-stable-de-test");

        Assert.Equal(64, empreinte.Length);
        Assert.Matches("^[0-9a-f]{64}$", empreinte);
        // Déterministe : même source, même hash, toujours.
        Assert.Equal(empreinte, GestionnaireEmpreinteMaterielle.CalculerDepuisSource("source-stable-de-test"));
    }
}

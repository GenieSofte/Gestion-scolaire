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

    [Fact]
    public void Calculer_renvoie_une_chaine_non_vide()
    {
        Assert.False(string.IsNullOrWhiteSpace(GestionnaireEmpreinteMaterielle.Calculer()));
    }

    [Fact]
    public void Calculer_renvoie_un_hash_hexadecimal_de_64_caracteres()
    {
        // SHA-256 en hexadécimal minuscule : toujours 64 caractères, quelle que soit
        // la plateforme/le repli utilisé (registre Windows, /etc/machine-id, GUID de repli).
        var empreinte = GestionnaireEmpreinteMaterielle.Calculer();
        Assert.Equal(64, empreinte.Length);
        Assert.Matches("^[0-9a-f]{64}$", empreinte);
    }
}

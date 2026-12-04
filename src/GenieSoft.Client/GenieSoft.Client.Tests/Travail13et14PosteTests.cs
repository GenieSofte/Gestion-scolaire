using System;
using System.IO;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travaux 13b et 14b : voyant de synchronisation et mise à jour automatique du poste.</summary>
public class Travail13et14PosteTests
{
    private static readonly DateTime Maintenant = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Voyant_vert_sans_attente_orange_avec_attente_rouge_au_dela_de_2_jours()
    {
        Assert.Equal(("ok", null), AppShell.EtatVoyantSynchro(0, null, Maintenant));
        Assert.Equal("attente", AppShell.EtatVoyantSynchro(12, Maintenant.AddHours(-30), Maintenant).Voyant);
        var (voyant, texte) = AppShell.EtatVoyantSynchro(12, Maintenant.AddDays(-3), Maintenant);
        Assert.Equal("bloque", voyant);
        Assert.Contains("bloquée depuis 3 jours", texte);
        Assert.Contains("contactez l'administrateur", texte);
    }

    [Theory]
    [InlineData("1.4.0", "1.3.9", true)]
    [InlineData("1.4.0", "1.4.0", false)]
    [InlineData("1.3.0", "1.4.0", false)] // jamais une version plus ancienne
    [InlineData("pas-une-version", "1.0.0", false)]
    public void Seule_une_version_plus_recente_est_proposee(string annoncee, string actuelle, bool attendu) =>
        Assert.Equal(attendu, MiseAJourPoste.EstPlusRecente(annoncee, actuelle));

    [Theory]
    [InlineData("https://exemple.org/GenieSchool.exe", true)]
    [InlineData("http://exemple.org/GenieSchool.exe", false)]
    [InlineData("", false)]
    public void L_installateur_ne_se_telecharge_qu_en_https(string adresse, bool attendu) =>
        Assert.Equal(attendu, MiseAJourPoste.AdresseAcceptable(adresse));

    [Fact]
    public void Un_fichier_dont_l_empreinte_ne_correspond_pas_est_refuse()
    {
        var chemin = Path.GetTempFileName();
        try
        {
            File.WriteAllText(chemin, "abc");
            const string sha = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"; // SHA-256 de « abc »
            Assert.True(MiseAJourPoste.EmpreinteCorrespond(chemin, sha));
            Assert.True(MiseAJourPoste.EmpreinteCorrespond(chemin, sha.ToUpperInvariant()));
            Assert.False(MiseAJourPoste.EmpreinteCorrespond(chemin, sha.Replace('b', 'c')));
            Assert.False(MiseAJourPoste.EmpreinteCorrespond(chemin, ""));
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void Le_bandeau_annonce_la_version_puis_l_installation_a_la_fermeture()
    {
        var prete = new MiseAJourPrete("1.4.0", "x.exe", "Bulletins plus rapides.");
        Assert.Null(AppShell.TexteMiseAJour(null, false, null));
        Assert.Equal("Nouvelle version 1.4.0 prête. Bulletins plus rapides.", AppShell.TexteMiseAJour(prete, false, null));
        Assert.Equal("La version 1.4.0 s'installera quand vous fermerez GénieSchool.", AppShell.TexteMiseAJour(prete, true, null));
        Assert.Equal("Échec", AppShell.TexteMiseAJour(prete, false, "Échec"));
    }
}

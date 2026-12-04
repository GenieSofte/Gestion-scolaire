using GenieSoft.MiseAJour.Service;

namespace GenieSoft.MiseAJour.Service.Tests;

/// <summary>Travail 14c : le service n'installe que ce que le logiciel a téléchargé à l'endroit prévu.</summary>
public class RegleDemandeTests
{
    [Fact]
    public void Une_demande_du_logiciel_est_acceptee_avec_sa_version()
    {
        var d = RegleDemande.Lire(@"RELANCER|C:\Users\Secretariat\AppData\Local\GenieSoft\mises-a-jour\GenieSchool-Installation-1.4.0.exe");
        Assert.Equal("1.4.0", d?.Version);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(@"FORMATER|C:\Users\a\AppData\Local\GenieSoft\mises-a-jour\GenieSchool-Installation-1.4.0.exe")]
    [InlineData(@"SIMPLE|C:\Windows\System32\cmd.exe")]
    [InlineData(@"SIMPLE|C:\Users\a\AppData\Local\GenieSoft\mises-a-jour\..\..\..\Temp\GenieSchool-Installation-1.4.0.exe")]
    [InlineData(@"SIMPLE|\\serveur\partage\GenieSchool-Installation-1.4.0.exe")]
    [InlineData(@"SIMPLE|C:\Users\a\AppData\Local\GenieSoft\mises-a-jour\autre.exe")]
    public void Toute_autre_demande_est_refusee(string? ligne) => Assert.Null(RegleDemande.Lire(ligne));

    [Theory]
    [InlineData("1.4.0", "1.3.0", true)]
    [InlineData("1.4.0", "1.4.0", false)]
    [InlineData("1.3.0", "1.4.0", false)]
    [InlineData("1.4.0", null, true)]
    public void Jamais_de_retour_a_une_version_plus_ancienne(string annoncee, string? installee, bool attendu) =>
        Assert.Equal(attendu, RegleDemande.EstPlusRecente(annoncee, installee));
}

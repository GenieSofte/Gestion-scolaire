using System;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Permission par écran (RAPPORT.md §148) : un écran ne s'ouvre qu'avec sa permission de consultation, et un écran non déclaré reste fermé.</summary>
[Collection("État applicatif statique séquentiel")]
public class AccesEcransTests : IDisposable
{
    private static readonly string[] PermissionsComptable =
        ["eleve.consulter", "classe.consulter", "enseignant.consulter", "paiement.consulter", "depense.consulter", "recu.consulter"];

    public AccesEcransTests() => SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Compta", PermissionsComptable);

    public void Dispose() => SessionUtilisateur.Fermer();

    [Theory]
    [InlineData("tableau-de-bord")]
    [InlineData("statistiques")]
    [InlineData("finances")]
    [InlineData("parametres")]
    [InlineData("eleves")]
    [InlineData("eleves-fiche")]
    [InlineData("enseignants-fiche")]
    [InlineData("classes")]
    public void Le_comptable_ouvre_ses_ecrans(string cle) => Assert.True(AccesEcrans.EstAutorisee(cle));

    [Theory]
    [InlineData("notes")]
    [InlineData("bulletin")]
    [InlineData("presences")]
    [InlineData("emploi-du-temps")]
    [InlineData("examens")]
    [InlineData("matieres")]
    [InlineData("stages")]
    [InlineData("documents")]
    [InlineData("eleves-nouveau")]
    [InlineData("eleves-inscription")]
    [InlineData("classes-nouveau")]
    [InlineData("enseignants-nouveau")]
    [InlineData("utilisateurs")]
    public void Le_comptable_ne_peut_pas_ouvrir_le_reste(string cle) => Assert.False(AccesEcrans.EstAutorisee(cle));

    [Fact]
    public void Un_ecran_non_declare_reste_ferme() => Assert.False(AccesEcrans.EstAutorisee("ecran-inconnu"));
}

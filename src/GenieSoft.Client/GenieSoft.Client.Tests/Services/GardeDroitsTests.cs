using System;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class GardeDroitsTests : IDisposable
{
    public GardeDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    [Fact]
    public void AutoriseUnDe_est_vrai_sans_session_ouverte()
    {
        Assert.True(GardeDroits.AutoriseUnDe("etablissement.consulter", "utilisateur.consulter"));
    }

    [Fact]
    public void AutoriseUnDe_est_vrai_si_la_session_possede_au_moins_un_des_codes()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["paiement.consulter"]);

        Assert.True(GardeDroits.AutoriseUnDe("paiement.consulter", "depense.consulter"));
    }

    [Fact]
    public void AutoriseUnDe_est_faux_si_la_session_ne_possede_aucun_des_codes()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);

        Assert.False(GardeDroits.AutoriseUnDe("paiement.consulter", "depense.consulter"));
    }

    [Fact]
    public void AutoriseUnDe_est_faux_pour_une_liste_vide_avec_une_session_ouverte()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);

        Assert.False(GardeDroits.AutoriseUnDe());
    }
}

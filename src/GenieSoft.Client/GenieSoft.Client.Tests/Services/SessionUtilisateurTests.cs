using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class SessionUtilisateurTests
{
    [Fact]
    public void EstConnecte_est_vrai_apres_lecture_ouverte_sans_jeton()
    {
        SessionUtilisateur.Fermer();

        SessionUtilisateur.Ouvrir(jeton: null, Guid.NewGuid(), "Test Local", ["eleve.consulter"]);

        try
        {
            Assert.True(SessionUtilisateur.EstConnecte);
            Assert.Null(SessionUtilisateur.Jeton);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void EstConnecte_est_faux_apres_fermeture()
    {
        SessionUtilisateur.Ouvrir("un-jeton", Guid.NewGuid(), "Test", []);
        SessionUtilisateur.Fermer();

        Assert.False(SessionUtilisateur.EstConnecte);
    }

    [Fact]
    public void DoitChangerMotDePasse_est_vrai_quand_ouvert_avec_le_flag()
    {
        SessionUtilisateur.Ouvrir("un-jeton", Guid.NewGuid(), "Test", [], doitChangerMotDePasse: true);

        try
        {
            Assert.True(SessionUtilisateur.DoitChangerMotDePasse);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void DoitChangerMotDePasse_reste_faux_quand_omis()
    {
        SessionUtilisateur.Ouvrir("un-jeton", Guid.NewGuid(), "Test", []);

        try
        {
            Assert.False(SessionUtilisateur.DoitChangerMotDePasse);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}

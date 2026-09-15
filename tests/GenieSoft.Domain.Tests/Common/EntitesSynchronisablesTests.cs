using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class EntitesSynchronisablesTests
{
    [Theory]
    [InlineData("eleve", typeof(Eleve))]
    [InlineData("utilisateur", typeof(Utilisateur))]
    [InlineData("role", typeof(Role))]
    [InlineData("permission", typeof(Permission))]
    [InlineData("utilisateurrole", typeof(UtilisateurRole))]
    [InlineData("rolepermission", typeof(RolePermission))]
    public void ObtenirType_retrouve_le_type_a_partir_du_nom_derive_par_l_outbox(string nomTable, Type typeAttendu)
    {
        Assert.Equal(typeAttendu, EntitesSynchronisables.ObtenirType(nomTable));
    }

    [Fact]
    public void ObtenirType_retourne_null_pour_une_table_non_synchronisable()
    {
        Assert.Null(EntitesSynchronisables.ObtenirType("classe"));
    }
}

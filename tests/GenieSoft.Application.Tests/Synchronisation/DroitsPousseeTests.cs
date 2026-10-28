using GenieSoft.Application.Synchronisation.Commands.PousserChangements;

namespace GenieSoft.Application.Tests.Synchronisation;

public class DroitsPousseeTests
{
    [Theory]
    [InlineData("classe", "Creation", NatureDecisionPoussee.ParDroits)]
    [InlineData("classe", "Modification", NatureDecisionPoussee.ParDroits)]
    [InlineData("role", "Creation", NatureDecisionPoussee.Refusee)]
    [InlineData("utilisateur", "Modification", NatureDecisionPoussee.Refusee)]
    [InlineData("paiement", "Creation", NatureDecisionPoussee.ParDroits)]
    [InlineData("paiement", "Modification", NatureDecisionPoussee.Refusee)]
    public void Decision_d_une_table_deja_controlee(string table, string operation, NatureDecisionPoussee attendue) =>
        Assert.Equal(attendue, DroitsPoussee.Decision(table, operation).Nature);

    [Fact]
    public void Un_seul_des_droits_suffit()
    {
        DroitsPoussee.Exiger(["classe.archiver"], "classe", "Modification");

        Assert.Throws<GenieSoft.Domain.Exceptions.DomainException>(() => DroitsPoussee.Exiger(["note.creer"], "classe", "Modification"));
    }
}

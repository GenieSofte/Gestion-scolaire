using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Domain.Common;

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
    [InlineData("documenteleve", "Creation", NatureDecisionPoussee.ParDroits)]
    [InlineData("documenteleve", "Modification", NatureDecisionPoussee.ParDroits)]
    [InlineData("typedocument", "Modification", NatureDecisionPoussee.ParDroits)]
    public void Decision_d_une_table_deja_controlee(string table, string operation, NatureDecisionPoussee attendue) =>
        Assert.Equal(attendue, DroitsPoussee.Decision(table, operation).Nature);

    [Fact]
    public void Un_seul_des_droits_suffit()
    {
        DroitsPoussee.Exiger(["classe.archiver"], "classe", "Modification");

        Assert.Throws<GenieSoft.Domain.Exceptions.DomainException>(() => DroitsPoussee.Exiger(["note.creer"], "classe", "Modification"));
    }

    /// <summary>Filet de sécurité de la poussée fermée par défaut : chaque table synchronisée a une décision écrite pour chaque opération.
    /// Une table ajoutée à EntitesSynchronisables sans décision fait échouer ce test au lieu d'être ouverte à tout compte.</summary>
    [Theory]
    [InlineData("Creation")]
    [InlineData("Modification")]
    public void Chaque_table_synchronisee_a_une_decision_ecrite(string operation)
    {
        var sansDecision = EntitesSynchronisables.NomsDeTables.Except(DroitsPoussee.TablesDecidees(operation)).Order().ToArray();

        Assert.True(sansDecision.Length == 0, $"{sansDecision.Length} table(s) sans décision en {operation} : {string.Join(", ", sansDecision)}");
    }
}

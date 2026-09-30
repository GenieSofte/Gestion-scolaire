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
        // ChangementServeur est l'infrastructure du mécanisme de synchronisation
        // lui-même (le journal append-only servant de source à /api/sync/pull) —
        // contrairement aux entités de structure scolaire (ex. Classe, ajoutée au
        // registre par 87ce4dd), elle ne deviendra jamais une entité
        // synchronisable au sens de ce registre.
        Assert.Null(EntitesSynchronisables.ObtenirType("changementserveur"));
    }

    [Fact]
    public void EntitesSynchronisables_contient_Stage()
    {
        Assert.NotNull(EntitesSynchronisables.ObtenirType("stage"));
    }

    [Fact]
    public void EntitesSynchronisables_contient_EtablissementTypeEnseignementActif()
    {
        Assert.NotNull(EntitesSynchronisables.ObtenirType("etablissementtypeenseignementactif"));
    }

    [Fact]
    public void EntitesSynchronisables_contient_GrilleTarifaire()
    {
        Assert.NotNull(EntitesSynchronisables.ObtenirType("grilletarifaire"));
    }

    [Fact]
    public void EntitesSynchronisables_contient_Etablissement()
    {
        Assert.NotNull(EntitesSynchronisables.ObtenirType("etablissement"));
    }

    [Fact]
    public void EntitesSynchronisables_contient_SessionExamen()
    {
        Assert.NotNull(EntitesSynchronisables.ObtenirType("sessionexamen"));
    }

    [Fact]
    public void EntitesSynchronisables_contient_CandidatExamen()
    {
        Assert.NotNull(EntitesSynchronisables.ObtenirType("candidatexamen"));
    }

    [Fact]
    public void ObtenirOrdre_place_Recu_avant_Paiement_qui_le_reference_par_RecuId()
    {
        Assert.True(EntitesSynchronisables.ObtenirOrdre("recu") < EntitesSynchronisables.ObtenirOrdre("paiement"));
    }

    [Fact]
    public void ObtenirOrdre_place_Etablissement_avant_toute_entite_qui_le_reference()
    {
        // Etablissement est le tenant racine (EntiteEtablissement.EtablissementId) —
        // aucune autre entité de la liste ne le référence en amont. Un amorçage
        // offline (AmorcerEtablissementHandler) crée Etablissement + Utilisateur +
        // UtilisateurRole dans un même SaveChanges : Etablissement doit sortir en tête.
        var ordreEtablissement = EntitesSynchronisables.ObtenirOrdre("etablissement");
        Assert.True(ordreEtablissement < EntitesSynchronisables.ObtenirOrdre("utilisateur"));
        Assert.True(ordreEtablissement < EntitesSynchronisables.ObtenirOrdre("utilisateurrole"));
        Assert.True(ordreEtablissement < EntitesSynchronisables.ObtenirOrdre("anneescolaire"));
    }

    [Fact]
    public void ObtenirOrdre_place_TypeDocument_avant_DocumentEleve_qui_le_reference()
    {
        Assert.True(EntitesSynchronisables.ObtenirOrdre("typedocument") < EntitesSynchronisables.ObtenirOrdre("documenteleve"));
    }

    [Fact]
    public void ObtenirOrdre_place_Appareil_avant_JournalSynchronisation_et_JournalConflit_qui_le_referencent()
    {
        var ordreAppareil = EntitesSynchronisables.ObtenirOrdre("appareil");
        Assert.True(ordreAppareil < EntitesSynchronisables.ObtenirOrdre("journalsynchronisation"));
        Assert.True(ordreAppareil < EntitesSynchronisables.ObtenirOrdre("journalconflit"));
    }

    [Fact]
    public void ObtenirOrdre_retourne_int_MaxValue_pour_une_table_non_synchronisable()
    {
        Assert.Equal(int.MaxValue, EntitesSynchronisables.ObtenirOrdre("changementserveur"));
    }
}

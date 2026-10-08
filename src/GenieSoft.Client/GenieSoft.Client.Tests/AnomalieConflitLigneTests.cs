using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre la table de correspondance nom_table -> libellé français
/// (LibellesTablesConflit) et les propriétés calculées d'AnomalieConflitLigne
/// — nouvel écran "Anomalies de synchronisation", voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md.</summary>
public class LibellesTablesConflitTests
{
    [Theory]
    [InlineData("eleve", "Élève")]
    [InlineData("note", "Note")]
    [InlineData("presence", "Présence")]
    [InlineData("inscription", "Inscription")]
    [InlineData("classe", "Classe")]
    public void ObtenirLibelle_traduit_les_tables_connues(string nomTable, string libelleAttendu)
    {
        Assert.Equal(libelleAttendu, LibellesTablesConflit.ObtenirLibelle(nomTable));
    }

    /// <summary>"appareil" est une vraie table synchronisable (voir
    /// GenieSoft.Domain.Common.EntitesSynchronisables) mais volontairement
    /// absente de la table de correspondance : collapse honnête, elle doit
    /// s'afficher telle quelle plutôt que de lever une exception ou
    /// d'afficher un texte générique inventé.</summary>
    [Fact]
    public void ObtenirLibelle_retourne_le_nom_tel_quel_pour_une_table_absente_de_la_table_de_correspondance()
    {
        Assert.Equal("appareil", LibellesTablesConflit.ObtenirLibelle("appareil"));
    }
}

public class AnomalieConflitLigneTests
{
    private static AnomalieConflitLigne CreerLigne(StatutConflitApi statut) => new(
        Guid.NewGuid(), "Élève", "a1b2c3d4…", Guid.NewGuid().ToString(), statut, "Aujourd'hui, 10:00", null);

    [Theory]
    [InlineData(StatutConflitApi.Detecte, true)]
    [InlineData(StatutConflitApi.EnAnalyse, true)]
    [InlineData(StatutConflitApi.Resolu, false)]
    [InlineData(StatutConflitApi.Ignore, false)]
    public void ActionsVisibles_seulement_pour_detecte_ou_en_analyse(StatutConflitApi statut, bool attenduVisible)
    {
        Assert.Equal(attenduVisible, CreerLigne(statut).ActionsVisibles);
    }

    [Fact]
    public void StatutAffiche_traduit_chaque_valeur_en_francais()
    {
        Assert.Equal("Détecté", CreerLigne(StatutConflitApi.Detecte).StatutAffiche);
        Assert.Equal("En analyse", CreerLigne(StatutConflitApi.EnAnalyse).StatutAffiche);
        Assert.Equal("Résolu", CreerLigne(StatutConflitApi.Resolu).StatutAffiche);
        Assert.Equal("Ignoré", CreerLigne(StatutConflitApi.Ignore).StatutAffiche);
    }

    [Fact]
    public void Changer_Statut_met_a_jour_StatutAffiche_et_ActionsVisibles()
    {
        var ligne = CreerLigne(StatutConflitApi.Detecte);
        Assert.True(ligne.ActionsVisibles);

        ligne.Statut = StatutConflitApi.Resolu;

        Assert.Equal("Résolu", ligne.StatutAffiche);
        Assert.False(ligne.ActionsVisibles);
        Assert.True(ligne.EstResolu);
        Assert.False(ligne.EstDetecte);
    }
}

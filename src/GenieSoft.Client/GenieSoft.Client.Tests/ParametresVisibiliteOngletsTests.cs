using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre AccesRefuseMessage sur les deux facades Paramètres qui n'ont pas de méthode de
/// chargement centralisée à garder — leurs sous-ViewModels se chargent déjà eux-mêmes dans leur
/// propre constructeur (2026-10-17, sous-projet 1 du masquage d'écrans sensibles ; voir la "Note
/// de portée" de cette tâche dans le plan). Réutilise les Faux* déjà écrits pour les tests de vue
/// de ces deux onglets : aucun nouveau double de test ici.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresVisibiliteOngletsTests : IDisposable
{
    public ParametresVisibiliteOngletsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static ParametresAcademiqueViewModel CreerAcademique()
    {
        var etab = new FauxEtablissement();
        var typesEnseignement = new FauxTypesEnseignement();
        var cycles = new FauxCycles();
        var structure = new ParametresStructureViewModel(etab, typesEnseignement, cycles, new FauxReverification(), new FauxServiceModal());
        var dependants = new FauxDependants();
        var modal = new FauxServiceModal();

        return new ParametresAcademiqueViewModel(
            new AnneesScolairesViewModel(new FauxAnnees(), new FauxPeriodes(), dependants, modal),
            new ReglesAcademiquesViewModel(etab),
            new NiveauxFilieresViewModel(new FauxNiveaux(), cycles, new FauxTypesFilieres(), new FauxFilieres(), structure, dependants, modal),
            new TypesEvaluationViewModel(new FauxTypesEvaluation(), dependants, modal),
            new StatutsElevesViewModel(new FauxStatutsEleves()),
            new StatutsEnseignantsViewModel(new FauxStatutsEnseignants()));
    }

    private static ParametresFraisViewModel CreerFrais()
    {
        var types = new FauxTypesFrais();
        var periodes = new FauxPeriodesFrais();
        var niveaux = new FauxNiveaux();

        return new ParametresFraisViewModel(
            types, periodes, new FauxGrilles(types, periodes, niveaux), niveaux,
            new FauxEtablissement(), new FauxTypesEnseignement());
    }

    [Fact]
    public void Sans_permission_academique_la_facade_pose_un_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = CreerAcademique();

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Avec_permission_academique_la_facade_naffiche_aucun_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.AnneeScolaireConsulter]);
        try
        {
            var vm = CreerAcademique();

            Assert.Null(vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Sans_permission_frais_la_facade_pose_un_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = CreerFrais();

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Avec_permission_frais_la_facade_naffiche_aucun_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.TypeFraisConsulter]);
        try
        {
            var vm = CreerFrais();

            Assert.Null(vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Matieres;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la revue d'équipe du 2026-10-05 (RAPPORT.md §53) : "Code" n'est
/// plus traité comme obligatoire (le domaine/serveur/la base le traitent
/// tous comme facultatif — exiger une valeur bloquait la modification
/// légitime d'une matière sans code), et la validation devient vivante
/// (bornes 100/30, alignées sur ModifierMatiereValidator) au lieu de n'être
/// calculée qu'au clic "Enregistrer".
/// </summary>
public class ModifierMatiereViewModelTests
{
    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public ModifierMatiereApiRequest? DerniereRequete;

        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
        {
            DerniereRequete = requete;
            return Task.CompletedTask;
        }

        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static MatiereLigne Matiere(string nom = "Mathématiques", string? code = "MATH") =>
        new(Guid.NewGuid(), nom, code, "Non configuré", "—", 0, 0);

    [Fact]
    public void UneMatiereSansCodeNEstPasUneErreur()
    {
        var vm = new ModifierMatiereViewModel(Matiere(code: null), new FakeMatiereRepository());

        Assert.Null(vm.CodeErreur);
    }

    [Fact]
    public void ViderLeCodeNeDeclencheAucuneErreur()
    {
        var vm = new ModifierMatiereViewModel(Matiere(), new FakeMatiereRepository());

        vm.Code = string.Empty;

        Assert.Null(vm.CodeErreur);
    }

    [Fact]
    public void UnCodeDePlusDe30CaracteresEstRefuse()
    {
        var vm = new ModifierMatiereViewModel(Matiere(), new FakeMatiereRepository());

        vm.Code = new string('A', 31);

        Assert.Equal("Le code ne doit pas dépasser 30 caractères.", vm.CodeErreur);
    }

    [Fact]
    public void UnNomVideEstRefuseEtEmpecheLEnregistrement()
    {
        var fake = new FakeMatiereRepository();
        var vm = new ModifierMatiereViewModel(Matiere(), fake);

        vm.Nom = "   ";

        Assert.Equal("Le nom de la matière est obligatoire.", vm.NomErreur);
    }

    [Fact]
    public async Task EnregistrerAvecUnCodeVideEnvoieNullALApi()
    {
        var fake = new FakeMatiereRepository();
        var vm = new ModifierMatiereViewModel(Matiere(), fake);
        vm.Code = "   ";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereRequete?.Code);
    }

    [Fact]
    public async Task EnregistrerAvecUnNomTropLongNAppelleJamaisLApi()
    {
        var fake = new FakeMatiereRepository();
        var vm = new ModifierMatiereViewModel(Matiere(), fake);
        vm.Nom = new string('A', 101);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereRequete);
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Écran « Vérifier une carte » (RAPPORT.md §127.7, lot 6) : la douchette, la saisie à la main, la photo enregistrée, le champ remis à zéro.</summary>
public class VerificationCarteViewModelTests
{
    private const string Cle = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";
    private const string Numero = "CSB-0142 · 26 · 1";
    private static readonly AnneeScolaireApiDto Annee = new(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));
    private static readonly EleveApiDto Eleve = ConstructeurCarteScolaireTests.Aichatou();

    private sealed class FauxEleves : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>([Eleve]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxInscriptions : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxClasses : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxAnnees : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([Annee]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxCartes : IServiceCartesScolaires
    {
        public Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CarteScolaireLigne>>([
                new CarteScolaireLigne(Guid.NewGuid(), Eleve.Id, Annee.Id, 1, Numero, StatutCarteScolaire.Valable, new DateTime(2026, 10, 1), null, null, null)]);

        public Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesEleveAsync(Guid eleveId, CancellationToken ct) => ObtenirCartesAsync(ct);
        public Task<CarteScolaireLigne> EmettreAsync(Guid eleveId, Guid inscriptionId, Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
        public Task<CarteScolaireLigne> RemplacerAsync(Guid carteId, string? motif, CancellationToken ct) => throw new NotSupportedException();
        public Task DeclarerPerdueAsync(Guid carteId, string? motif, CancellationToken ct) => throw new NotSupportedException();
        public Task ConsignerReimpressionAsync(Guid carteId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static VerificationCarteViewModel Ecran() => new(
        new FauxEleves(), new FauxInscriptions(), new FauxClasses(), new FauxAnnees(),
        new FauxEtablissement { Etablissement = ConstructeurCarteScolaireTests.Babari() with { CleVerificationCarte = Cle } },
        new FauxCartes(), new FauxServicePhotos(id => id == Eleve.Id ? "data:image/jpeg;base64,AA==" : null), () => new DateTime(2026, 10, 27));

    [Fact]
    public async Task La_douchette_verifie_montre_la_photo_et_remet_le_champ_a_zero()
    {
        var vm = Ecran();
        vm.SaisieQr = CodeVerificationCarte.ContenuQr(Cle, Numero);

        await vm.VerifierQrCommand.ExecuteAsync(null);

        Assert.Equal(EtatVerification.Valable, vm.Verdict!.Etat);
        Assert.Equal("data:image/jpeg;base64,AA==", vm.Photo);
        Assert.Equal(ConstructeurCarteScolaire.NomEleve(Eleve), vm.NomEleve);
        Assert.Equal(string.Empty, vm.SaisieQr);
    }

    [Fact]
    public async Task Une_carte_fausse_ne_montre_aucune_photo()
    {
        var vm = Ecran();
        vm.NumeroSaisi = Numero;
        vm.CodeSaisi = "ABCD-EFGH";

        await vm.VerifierSaisieCommand.ExecuteAsync(null);

        Assert.Equal(EtatVerification.Fausse, vm.Verdict!.Etat);
        Assert.Null(vm.Photo);
        Assert.False(vm.AUnEleve);
    }

    [Fact]
    public async Task Un_champ_vide_ne_lance_rien()
    {
        var vm = Ecran();

        await vm.VerifierQrCommand.ExecuteAsync(null);

        Assert.False(vm.AUnVerdict);
    }
}

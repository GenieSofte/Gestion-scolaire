using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Carte « Numérotation des matricules » (RAPPORT.md §139) : aperçu à la frappe, erreurs par champ, confirmation avant d'activer,
/// pas de retour au manuel une fois verrouillé, messages de succès et d'échec propres à chaque action.</summary>
[Collection("État applicatif statique séquentiel")]
public class NumerotationMatriculeViewModelTests : IDisposable
{
    public NumerotationMatriculeViewModelTests() =>
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Direction", [CodesPermission.EtablissementModifier]);

    public void Dispose() => SessionUtilisateur.Fermer();

    private sealed class FauxMatricules : IServiceMatricules
    {
        public EtatNumerotationMatricule Etat { get; set; } = new(false, FormatMatricule.ParDefaut, false, 2026, null, 0);
        public Exception? Echec { get; set; }
        public List<(bool Automatique, FormatMatricule Format)> Definitions { get; } = [];

        public Task<EtatNumerotationMatricule> ObtenirEtatAsync(CancellationToken ct) => Task.FromResult(Etat);

        public Task DefinirNumerotationAsync(bool automatique, FormatMatricule format, CancellationToken ct)
        {
            if (Echec is { } e) return Task.FromException(e);
            Definitions.Add((automatique, format));
            Etat = Etat with { Automatique = automatique, Format = format with { Prefixe = ReglesMatricule.NormaliserPrefixe(format.Prefixe) } };
            return Task.CompletedTask;
        }
    }

    private static async Task<(NumerotationMatriculeViewModel Vm, FauxMatricules Service)> CreerAsync(Action<FauxMatricules>? preparer = null)
    {
        var service = new FauxMatricules();
        preparer?.Invoke(service);
        var vm = new NumerotationMatriculeViewModel(service);
        await vm.ChargerAsync();
        return (vm, service);
    }

    [Fact]
    public async Task L_apercu_suit_la_saisie_et_chaque_champ_a_son_message()
    {
        var (vm, _) = await CreerAsync();

        vm.AutomatiqueChoisi = true;
        vm.Prefixe = "udo-";
        vm.AnneeIndex = 1;
        Assert.Equal("Exemple : UDO-2026-0001, puis UDO-2026-0002…", vm.Apercu);

        vm.Prefixe = "UDO É";
        Assert.Equal("Le préfixe ne peut contenir que des lettres sans accent, des chiffres, « - » et « / ».", vm.PrefixeErreur);
        Assert.Empty(vm.Apercu);

        vm.Prefixe = "UDO-";
        vm.NumeroDepart = null;
        Assert.Equal("Indiquez le premier numéro (un nombre entier entre 1 et 999 999).", vm.DepartErreur);
    }

    [Fact]
    public async Task Sans_annee_la_remise_annuelle_est_retiree()
    {
        var (vm, _) = await CreerAsync();
        vm.AutomatiqueChoisi = true;
        vm.AnneeIndex = 1;
        vm.RemiseAnnuelle = true;

        vm.AnneeIndex = 0;

        Assert.False(vm.RemiseAnnuelle);
        Assert.False(vm.RemiseAnnuellePossible);
    }

    [Fact]
    public async Task Activer_l_automatique_demande_une_confirmation_puis_enregistre()
    {
        var (vm, service) = await CreerAsync();
        vm.AutomatiqueChoisi = true;
        vm.Prefixe = "UDO-";
        vm.AnneeIndex = 1;

        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.Empty(service.Definitions);
        Assert.Contains("vous ne pourrez plus revenir à la saisie manuelle", vm.ConfirmationDemandee);

        await vm.ConfirmerCommand.ExecuteAsync(null);

        var (automatique, format) = Assert.Single(service.Definitions);
        Assert.True(automatique);
        Assert.Equal("UDO-", format.Prefixe);
        Assert.Equal("La numérotation automatique est activée : le prochain élève recevra UDO-2026-0001. Les numéros arrivent sur chaque poste à sa prochaine synchronisation.",
            vm.MessageSucces);
        Assert.True(vm.EstAutomatiqueEnregistre);
    }

    [Fact]
    public async Task Une_fois_verrouille_le_retour_au_manuel_n_est_plus_propose()
    {
        var (vm, _) = await CreerAsync(s => s.Etat = new(true, FormatMatricule.ParDefaut, true, 2026, "0007", 44));

        Assert.False(vm.PeutRevenirAuManuel);
        Assert.False(vm.RevenirAuManuelCommand.CanExecute(null));
        Assert.Equal("Sur ce poste, le prochain élève recevra 0007 (44 numéro(s) en réserve).", vm.TexteReserve);
    }

    [Fact]
    public async Task Avant_le_premier_numero_on_peut_revenir_au_manuel()
    {
        var (vm, service) = await CreerAsync(s => s.Etat = new(true, FormatMatricule.ParDefaut, false, 2026, null, 0));

        await vm.RevenirAuManuelCommand.ExecuteAsync(null);

        Assert.False(Assert.Single(service.Definitions).Automatique);
        Assert.Equal("La saisie manuelle est rétablie : le matricule de chaque élève sera saisi à l'inscription.", vm.MessageSucces);
    }

    [Fact]
    public async Task Un_refus_metier_est_cite_et_une_panne_technique_jamais()
    {
        var (vm, service) = await CreerAsync(s => s.Etat = new(true, FormatMatricule.ParDefaut, false, 2026, null, 0));

        service.Echec = new DomainException(ReglesMatricule.MessageRetourManuelInterdit);
        await vm.RevenirAuManuelCommand.ExecuteAsync(null);
        Assert.StartsWith("La numérotation n'a pas été enregistrée : La numérotation automatique est définitive", vm.MessageErreur);

        service.Echec = new InvalidOperationException("SQLITE_BUSY");
        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.Equal("La numérotation des matricules n'a pas pu être enregistrée sur ce poste. Votre saisie est conservée : vous pouvez réessayer.", vm.MessageErreur);
    }
}

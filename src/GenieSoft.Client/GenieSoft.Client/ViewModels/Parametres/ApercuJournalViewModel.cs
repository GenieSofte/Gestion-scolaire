using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.JournalAudit;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Carte « Journal d'audit » de l'onglet Compte et sécurité (RAPPORT.md §102, lot 1C) : un aperçu des dernières entrées, lisibles, et le chemin vers le journal complet.
/// Visible seulement pour qui détient <c>journal_audit.consulter</c> (le bouton « Consulter » était offert à tous) ; sans ce droit, une phrase l'explique.</summary>
public sealed partial class ApercuJournalViewModel : SectionParametresViewModelBase
{
    /// <summary>Nombre d'entrées de l'aperçu.</summary>
    public const int NombreEntrees = 5;

    private const string EchecChargementTexte = "Le journal n'a pas pu être chargé. Réessayez.";

    private readonly IJournalAuditRepository _service;
    private readonly SemaphoreSlim _verrou = new(1, 1);

    public ApercuJournalViewModel(IJournalAuditRepository service) => _service = service;

    public ObservableCollection<EntreeJournalLigne> Entrees { get; } = [];

    /// <summary>Vrai si l'utilisateur peut consulter le journal ; relu à chaque chargement (la session peut changer).</summary>
    [ObservableProperty]
    public partial bool PeutConsulter { get; set; }

    [ObservableProperty]
    public partial bool EstVide { get; set; }

    /// <summary>Demande l'écran du journal complet (le conteneur la relaie à l'écran Paramètres, qui sait naviguer).</summary>
    public event EventHandler? VoirToutDemande;

    public override async Task ChargerAsync()
    {
        await _verrou.WaitAsync();
        try
        {
            await ChargerAvecVerrouAsync(async () =>
            {
                PeutConsulter = GardeDroits.Autorise(CodesPermission.JournalAuditConsulter);
                Entrees.Clear();
                EstVide = false;
                if (!PeutConsulter)
                {
                    return;
                }

                var page = await _service.ObtenirPageAsync(new FiltreJournal(), 1, NombreEntrees, CancellationToken.None);
                var maintenant = DateTime.Now;
                foreach (var entree in page.Entrees)
                {
                    Entrees.Add(EntreeJournalLigne.Depuis(entree, maintenant));
                }

                EstVide = Entrees.Count == 0;
            }, EchecChargementTexte);
        }
        finally
        {
            _verrou.Release();
        }
    }

    protected override void SurChargementTermine()
    {
        if (ChargementEchoue)
        {
            EstVide = false;
        }
    }

    [RelayCommand]
    private void VoirTout() => VoirToutDemande?.Invoke(this, EventArgs.Empty);
}

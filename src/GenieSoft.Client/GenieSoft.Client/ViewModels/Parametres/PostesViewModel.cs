using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Bloc « Postes de l'établissement » de l'onglet Compte et sécurité (RAPPORT.md §102, lot 1B). La liste était lue UNE fois à l'ouverture, sans état de chargement, sans bouton
/// Actualiser, sans dire lequel est ce poste ni si un poste est autorisé, en attente ou refusé (le cœur de l'incident du §98), et tout utilisateur connecté la voyait en entier.
/// Lecture seule : aucune action n'est proposée (la licence d'un poste est gérée par le serveur).</summary>
public sealed partial class PostesViewModel : SectionParametresViewModelBase
{
    private const string EchecChargementTexte = "Les postes n'ont pas pu être chargés. Vos données restent sur ce poste ; réessayez.";

    private const string AideComplete =
        "Les postes de l'établissement dont ce poste a connaissance, et la dernière fois où ils se sont synchronisés. Un poste bloqué ou en attente se règle auprès du support GénieSchool.";

    private const string AideRestreinte = "Vous voyez uniquement ce poste. La liste de tous les postes est réservée aux administrateurs.";

    private readonly IAppareilRepository _service;
    private readonly SemaphoreSlim _verrou = new(1, 1);

    public PostesViewModel(IAppareilRepository service) => _service = service;

    public ObservableCollection<LignePoste> Lignes { get; } = [];

    [ObservableProperty]
    public partial string AideTexte { get; set; } = AideComplete;

    /// <summary>Vrai quand le chargement a réussi et qu'aucun poste n'est connu : l'état vide ne s'affiche ni pendant le chargement ni après un échec.</summary>
    [ObservableProperty]
    public partial bool EstVide { get; set; }

    public override async Task ChargerAsync()
    {
        // Chargements simultanés (ouverture de l'onglet + « Actualiser ») : un seul à la fois, sans quoi la liste pourrait se remplir deux fois.
        await _verrou.WaitAsync();
        try
        {
            await ChargerAvecVerrouAsync(async () =>
            {
                var postes = await _service.ObtenirAppareilsAsync(CancellationToken.None);
                var maintenant = DateTime.UtcNow;

                Lignes.Clear();
                foreach (var poste in postes)
                {
                    Lignes.Add(LignePoste.Depuis(poste, maintenant));
                }

                EstVide = Lignes.Count == 0;
                // JournalAuditConsulter, pas AppareilConsulter (2026-10-18) : AppareilConsulter est
                // devenu une permission "socle" accordée à tous les rôles pour la synchro (voir
                // PermissionsSocleSynchronisation, RolePermissionConfiguration.cs) — elle ne
                // distingue plus un compte admin d'un compte ordinaire. JournalAuditConsulter reste
                // exclusif à l'Administrateur.
                AideTexte = GardeDroits.Autorise(CodesPermission.JournalAuditConsulter) ? AideComplete : AideRestreinte;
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
    private Task ActualiserAsync() => ChargerAsync();
}

using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Carte « Codes de secours » de l'onglet Compte et sécurité (mot de passe oublié, lot 2) : combien de codes restent, et une nouvelle série
/// à générer (mot de passe exigé, codes montrés une seule fois, à imprimer ou recopier). Réservée aux administrateurs ; pour les autres, une phrase dit
/// à qui s'adresser en cas d'oubli. En ligne seulement : le serveur seul connaît les codes.</summary>
public sealed partial class CodesSecoursViewModel : SectionParametresViewModelBase
{
    /// <summary>À partir de ce nombre (ou moins), la carte invite à générer une nouvelle série.</summary>
    public const int SeuilRestantsBas = 3;

    private readonly IServiceCodesSecours _service;
    private readonly Func<GenererCodesSecoursViewModel, Task<bool>> _ouvrirModale;
    private readonly SemaphoreSlim _verrou = new(1, 1);

    public CodesSecoursViewModel(IServiceCodesSecours service, Func<GenererCodesSecoursViewModel, Task<bool>>? ouvrirModale = null)
    {
        _service = service;
        _ouvrirModale = ouvrirModale ?? (vm => ServiceModal.Instance.OuvrirAsync(vm));
    }

    /// <summary>Identifiant et établissement du compte connecté (posés par l'onglet d'après « Mon compte »), repris sur la feuille imprimée.</summary>
    public string? Identifiant { get; set; }

    public string? NomEtablissement { get; set; }

    [ObservableProperty]
    public partial bool PeutGerer { get; set; }

    [ObservableProperty]
    public partial int Restants { get; set; }

    /// <summary>Phrase d'état : « 8 codes restants sur 10, générés le … », « Aucun code de secours… ».</summary>
    [ObservableProperty]
    public partial string? EtatTexte { get; set; }

    /// <summary>Vrai s'il n'y a plus assez de codes : la carte le signale en avertissement.</summary>
    [ObservableProperty]
    public partial bool EstAlerte { get; set; }

    public override async Task ChargerAsync()
    {
        await _verrou.WaitAsync();
        try
        {
            await ChargerAvecVerrouAsync(async () =>
            {
                PeutGerer = GardeDroits.Autorise(CodesPermission.UtilisateurModifier);
                EtatTexte = null;
                if (!PeutGerer) return;

                var etat = await _service.ObtenirEtatAsync(CancellationToken.None);
                AppliquerEtat(etat);
            }, "L'état de vos codes de secours n'a pas pu être lu. Cette carte nécessite une connexion Internet : réessayez une fois le poste connecté.");
        }
        finally
        {
            _verrou.Release();
        }
    }

    private void AppliquerEtat(EtatCodesSecoursApiDto etat)
    {
        Restants = etat.Restants;
        var date = etat.GenereLe is { } d ? $" (série du {d.ToLocalTime():dd/MM/yyyy})" : string.Empty;
        EtatTexte = (etat.Restants, etat.GenereLe) switch
        {
            (_, null) => "Aucun code de secours. Générez-en dès maintenant : sans eux, un mot de passe oublié ne peut être récupéré que par le support GénieSchool.",
            (0, _) => $"Tous vos codes ont été utilisés{date}. Générez une nouvelle série.",
            (1, _) => $"Il vous reste 1 code de secours sur 10{date}.",
            _ => $"Il vous reste {etat.Restants} codes de secours sur 10{date}.",
        };
        EstAlerte = etat.GenereLe is null || etat.Restants <= SeuilRestantsBas;
    }

    [RelayCommand]
    private async Task GenererAsync()
    {
        EffacerMessages();
        var modale = new GenererCodesSecoursViewModel(_service, Identifiant, NomEtablissement);
        var termine = await _ouvrirModale(modale);
        if (termine)
        {
            Reussir("Nouvelle série générée. Les anciens codes ne fonctionnent plus.");
            await ChargerAsync();
        }
    }
}

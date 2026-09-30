using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Alimente TableauDeBordView. Deux sections sont réellement branchées sur
/// l'Api — "Élèves inscrits" (GET /api/eleves) et la répartition des
/// paiements (GET /api/syntheses-financieres) — parce que ce sont les seules
/// pour lesquelles une donnée réelle existe. Tout le reste (présence du
/// jour, paiements en retard, bulletins générés, courbe d'évolution des
/// inscriptions, "Attention requise", "Activité récente") reste EN DUR,
/// exactement comme avant : aucun endpoint ne fournit ces données
/// aujourd'hui (voir Points/ConstruirePoints ci-dessous, inchangés).
///
/// La répartition des paiements affiche les 4 VRAIS statuts du calcul
/// backend (SyntheseFinanciereCalculateur : AJour/Partiel/EnRetard/Solde),
/// pas les 3 catégories de la maquette d'origine (à jour/en retard/impayé) —
/// les deux taxonomies ne correspondent pas terme à terme, les forcer
/// aurait donné une fausse impression de fidélité. "EnRetard" n'est
/// actuellement jamais produit par ce calcul (aucune comparaison de date
/// d'échéance) : il apparaîtra à 0 tant que ça reste vrai côté backend.
/// </summary>
public partial class TableauDeBordViewModel : ViewModelBase
{
    private readonly IEleveRepository _serviceEleves;
    private readonly ISyntheseFinanciereRepository _serviceSynthesesFinancieres;

    [ObservableProperty]
    public partial string TexteElevesInscrits { get; set; } = "…";

    [ObservableProperty]
    public partial IReadOnlyList<SegmentDonut> Segments { get; set; } = [];

    [ObservableProperty]
    public partial string TexteCentreDonut { get; set; } = "…";

    [ObservableProperty]
    public partial string LibelleCentreDonut { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int NombreAJour { get; set; }

    [ObservableProperty]
    public partial int NombrePartiel { get; set; }

    [ObservableProperty]
    public partial int NombreEnRetard { get; set; }

    [ObservableProperty]
    public partial int NombreSolde { get; set; }

    /// <summary>Les 6 points exacts de tableau-de-bord.html:139 (d= du path
    /// et points de la polyline), coordonnées du viewBox 520×170 — aucune
    /// série temporelle des inscriptions n'existe côté Api, ce graphique
    /// reste en dur.</summary>
    public IReadOnlyList<Point> Points { get; } =
    [
        new(0, 130),
        new(104, 112.4),
        new(208, 91.3),
        new(312, 68.2),
        new(416, 32.2),
        new(520, 20),
    ];

    public TableauDeBordViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ISyntheseFinanciereRepository>())
    {
    }

    public TableauDeBordViewModel(IEleveRepository serviceEleves, ISyntheseFinanciereRepository serviceSynthesesFinancieres)
    {
        _serviceEleves = serviceEleves;
        _serviceSynthesesFinancieres = serviceSynthesesFinancieres;
        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        if (!SessionUtilisateur.EstConnecte)
        {
            TexteElevesInscrits = "—";
            TexteCentreDonut = "—";
            return;
        }

        try
        {
            var eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            TexteElevesInscrits = eleves.Count.ToString("N0");
        }
        catch (AppelApiEchoueException)
        {
            TexteElevesInscrits = "—";
        }
        catch (DomainException)
        {
            TexteElevesInscrits = "—";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            TexteElevesInscrits = "—";
        }

        try
        {
            var syntheses = await _serviceSynthesesFinancieres.ObtenirSynthesesFinancieresAsync(CancellationToken.None);

            NombreAJour = syntheses.Count(s => s.StatutPaiement == StatutPaiementEleveApi.AJour);
            NombrePartiel = syntheses.Count(s => s.StatutPaiement == StatutPaiementEleveApi.Partiel);
            NombreEnRetard = syntheses.Count(s => s.StatutPaiement == StatutPaiementEleveApi.EnRetard);
            NombreSolde = syntheses.Count(s => s.StatutPaiement == StatutPaiementEleveApi.Solde);

            var total = syntheses.Count;
            Segments = total == 0
                ? []
                :
                [
                    new SegmentDonut(NombreAJour * 100d / total, Pinceau("SuccessBrush")),
                    new SegmentDonut(NombrePartiel * 100d / total, Pinceau("InfoBrush")),
                    new SegmentDonut(NombreEnRetard * 100d / total, Pinceau("WarnBrush")),
                    new SegmentDonut(NombreSolde * 100d / total, Pinceau("Sage600Brush")),
                ];

            TexteCentreDonut = total == 0 ? "—" : $"{NombreAJour * 100d / total:0} %";
            LibelleCentreDonut = "à jour";
        }
        catch (AppelApiEchoueException)
        {
            TexteCentreDonut = "—";
        }
        catch (DomainException)
        {
            TexteCentreDonut = "—";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            TexteCentreDonut = "—";
        }
    }

    /// <summary>Même mécanisme de résolution que le converter RessourceEnPinceau
    /// (Converters/RessourceConverters.cs) et que PrimitivesGraphiquesDemoViewModel :
    /// SegmentDonut.Couleur veut un IBrush déjà résolu, pas une clé de ressource
    /// à résoudre plus tard dans le gabarit.</summary>
    private static IBrush Pinceau(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is IBrush pinceau
            ? pinceau
            : Brushes.Transparent;
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Finances;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Finances, Travail 3c : remplace « Assigner des frais ». On choisit un frais facultatif ; le montant vient du tarif du niveau,
/// l'aperçu annonce exactement ce que « Appliquer » facture. Les obligatoires, eux, s'appliquent seuls.</summary>
public sealed partial class AjouterFraisFacultatifViewModel : ModalViewModelBase<bool>
{
    public static readonly ChoixFrais TouteEcole = new(Guid.Empty, "Tous les élèves inscrits");

    private readonly IServiceFraisFacultatifs _service;
    private readonly IReadOnlyCollection<Guid>? _eleveIds;
    private int _versionApercu;

    /// <param name="eleveIds">Les élèves visés ; null pour choisir une classe ou toute l'école.</param>
    public AjouterFraisFacultatifViewModel(IServiceFraisFacultatifs service, IReadOnlyCollection<Guid>? eleveIds, string? nomEleve)
    {
        _service = service;
        _eleveIds = eleveIds;
        Titre = nomEleve is null ? "Ajouter un frais facultatif" : $"Ajouter un frais facultatif à {nomEleve}";
    }

    public string Titre { get; }

    public bool ChoixClasseVisible => _eleveIds is null;

    public bool PeutAjouter { get; } = GardeDroits.Autorise(CodesPermission.FraisParametrer);

    public ObservableCollection<ChoixFrais> Types { get; } = [];

    public ObservableCollection<ChoixFrais> Classes { get; } = [];

    [ObservableProperty]
    public partial ChoixFrais? TypeChoisi { get; set; }

    [ObservableProperty]
    public partial ChoixFrais? ClasseChoisie { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalTexte))]
    [NotifyCanExecuteChangedFor(nameof(AppliquerCommand))]
    public partial ApercuFraisFacultatif? Apercu { get; set; }

    [ObservableProperty]
    public partial string? ApercuTexte { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AppliquerCommand))]
    public partial bool EstEnCours { get; set; }

    /// <summary>Le message de réussite, lu par l'écran qui a ouvert la fenêtre.</summary>
    public string? Resultat { get; private set; }

    public string TotalTexte => SalaireLigne.Fcfa(Apercu?.Total ?? 0);

    public bool SansType => Types.Count == 0;

    partial void OnTypeChoisiChanged(ChoixFrais? value) => _ = ChangerTypeAsync(value);

    private List<ChoixFrais> _toutesClasses = [];

    /// <summary>Travail 23 : dit pourquoi aucune classe n'est proposée pour ce frais.</summary>
    [ObservableProperty]
    public partial string? AideClasse { get; set; }

    /// <summary>Travail 23 : type de frais → classe. Seules les classes qui ont un tarif pour ce frais (et n'en sont pas exclues) restent ;
    /// « Toute l'école » reste en tête et ne facture que celles-là. Une classe devenue incompatible est remise sur « Toute l'école ».</summary>
    private async Task ChangerTypeAsync(ChoixFrais? type)
    {
        if (type is not null && ChoixClasseVisible)
        {
            try
            {
                var concernees = await _service.ClassesConcerneesAsync(type.Id, CancellationToken.None);
                if (TypeChoisi != type) return; // un autre frais a été choisi entre-temps
                var options = new List<ChoixFrais> { TouteEcole };
                options.AddRange(_toutesClasses.Where(c => concernees.Contains(c.Id)));
                var garde = ClasseChoisie?.Id;
                ClasseChoisie = ListeEnCascade.Remplir(Classes, options, c => c.Id == garde) ?? TouteEcole;
                AideClasse = options.Count == 1 ? $"Aucune classe n'a de tarif pour « {type.Nom} ». Ajoutez-le dans Finances › Tarifs." : null;
            }
            catch (Exception)
            {
                AideClasse = null; // la liste reste complète : l'aperçu et l'enregistrement disent ce qui sera facturé
            }
        }

        await CalculerApercuAsync();
    }

    partial void OnClasseChoisieChanged(ChoixFrais? value) => _ = CalculerApercuAsync();

    public async Task ChargerAsync()
    {
        try
        {
            var (types, classes) = await _service.ChargerAsync(CancellationToken.None);
            foreach (var t in types) Types.Add(t);
            Classes.Add(TouteEcole);
            _toutesClasses = classes.ToList();
            foreach (var c in classes) Classes.Add(c);
            ClasseChoisie = TouteEcole;
            if (Types.Count == 1) TypeChoisi = Types[0];
        }
        catch (Exception)
        {
            MessageErreur = "Les frais facultatifs n'ont pas pu être chargés sur ce poste.";
        }

        OnPropertyChanged(nameof(SansType));
    }

    private Guid? ClasseId => ClasseChoisie is { } c && c.Id != Guid.Empty ? c.Id : null;

    public async Task CalculerApercuAsync()
    {
        if (TypeChoisi is not { } type) return;
        var version = ++_versionApercu; // un autre choix fait entre-temps l'emporte sur un aperçu en retard
        MessageErreur = null;
        try
        {
            var apercu = await _service.ApercuAsync(type.Id, _eleveIds, ClasseId, CancellationToken.None);
            if (version != _versionApercu) return;
            Apercu = apercu;
            ApercuTexte = apercu.Factures == 0
                ? "Aucun élève ne sera facturé : il a déjà ce frais, ou sa classe n'a pas de tarif pour lui. Ajoutez le tarif dans Paramètres › Frais."
                : $"{Eleves(apercu.Factures)} {(apercu.Factures > 1 ? "seront facturés" : "sera facturé")}"
                  + (apercu.Ignores > 0 ? $", {Eleves(apercu.Ignores)} {(apercu.Ignores > 1 ? "ignorés" : "ignoré")} (déjà facturé ou sans tarif)." : ".");
        }
        catch (Exception)
        {
            if (version != _versionApercu) return;
            Apercu = null;
            ApercuTexte = null;
            MessageErreur = "L'aperçu n'a pas pu être calculé. Rien n'a été facturé.";
        }
    }

    private bool PeutAppliquer() => PeutAjouter && !EstEnCours && Apercu is { Factures: > 0 };

    [RelayCommand(CanExecute = nameof(PeutAppliquer))]
    private async Task AppliquerAsync()
    {
        if (TypeChoisi is not { } type) return;
        EstEnCours = true;
        MessageErreur = null;
        try
        {
            var fait = await _service.AppliquerAsync(type.Id, _eleveIds, ClasseId, CancellationToken.None);
            Resultat = $"{Eleves(fait.Factures)} {(fait.Factures > 1 ? "facturés" : "facturé")} : {SalaireLigne.Fcfa(fait.Total)}.";
            Fermer(true);
        }
        catch (Exception ex)
        {
            MessageErreur = ex is DomainException or AppelApiEchoueException ? ex.Message : "Le frais n'a pas pu être ajouté. Rien n'a été facturé.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }

    private static string Eleves(int n) => n > 1 ? $"{n} élèves" : $"{n} élève";
}

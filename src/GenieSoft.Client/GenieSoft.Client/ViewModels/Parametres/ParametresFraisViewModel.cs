using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Frais de scolarité » de Paramètres, refondu le 2026-10-15 (RAPPORT.md §100, Phase 1). L'ancienne carte unique — une longue liste de grilles
/// suivie d'un formulaire qui mélangeait trois tâches (créer un type, créer une période, créer un tarif) — devient TROIS sections, une seule visible à la
/// fois, choisies dans une barre de sous-onglets, comme l'onglet Académique :
/// <list type="number">
/// <item><see cref="Tarifs"/> — la matrice niveaux de classe × types de frais pour la période choisie ;</item>
/// <item><see cref="Types"/> — les types de frais (créer, renommer, supprimer ou archiver, restaurer) ;</item>
/// <item><see cref="Periodes"/> — les périodes de frais, même principe.</item>
/// </list>
/// Cette classe ne garde que la navigation. Chaque section est RELUE quand on l'ouvre : un niveau créé dans l'onglet Académique ou un type ajouté dans la
/// section voisine apparaît sans rouvrir Paramètres (les listes étaient auparavant lues une seule fois, à l'ouverture).
/// </summary>
public sealed partial class ParametresFraisViewModel : ViewModelBase
{
    public ParametresFraisViewModel(
        ITypeFraisRepository types, IPeriodeFraisRepository periodes, IGrilleTarifaireRepository grilles, INiveauClasseRepository niveaux,
        IEtablissementRepository etablissement, IEtablissementTypeEnseignementRepository typesEnseignement,
        IServiceDependants? dependants = null, IServiceModal? modal = null)
    {
        Tarifs = new TarifsViewModel(types, periodes, grilles, niveaux, etablissement, typesEnseignement, modal);
        Types = new TypesFraisViewModel(types, dependants, modal);
        Periodes = new PeriodesFraisViewModel(periodes, dependants, modal);

        AccesRefuseMessage = GardeDroits.AutoriseUnDe(
            CodesPermission.TypeFraisConsulter, CodesPermission.PeriodeFraisConsulter, CodesPermission.GrilleTarifaireConsulter)
            ? null
            : GardeDroits.MessageRefus("consulter cet écran");
    }

    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet onglet — la vue affiche alors ce message à la place des sections
    /// (2026-10-17, sous-projet 1 du masquage d'écrans sensibles).</summary>
    public string? AccesRefuseMessage { get; }

    public TarifsViewModel Tarifs { get; }

    public TypesFraisViewModel Types { get; }

    public PeriodesFraisViewModel Periodes { get; }

    // ---------- Navigation entre sections ----------

    /// <summary>« tarifs », « types » ou « periodes ».</summary>
    [ObservableProperty]
    public partial string SectionCle { get; set; } = "tarifs";

    public bool SectionEstTarifs => SectionCle == "tarifs";

    public bool SectionEstTypes => SectionCle == "types";

    public bool SectionEstPeriodes => SectionCle == "periodes";

    partial void OnSectionCleChanged(string value)
    {
        OnPropertyChanged(nameof(SectionEstTarifs));
        OnPropertyChanged(nameof(SectionEstTypes));
        OnPropertyChanged(nameof(SectionEstPeriodes));
    }

    [RelayCommand]
    private void SelectionnerSection(string cle)
    {
        SectionCle = cle;
        _ = ActualiserAsync();
    }

    /// <summary>Relit la section visible. Appelé à chaque entrée dans l'onglet Frais et à chaque changement de section.</summary>
    public Task ActualiserAsync() => SectionCle switch
    {
        "types" => Types.ChargerAsync(),
        "periodes" => Periodes.ChargerAsync(),
        _ => Tarifs.ChargerAsync(),
    };

    /// <summary>Vrai sur un écran étroit (posé par <see cref="ParametresViewModel"/>) : la matrice devient une liste de cartes, une par niveau.</summary>
    [ObservableProperty]
    public partial bool EstCompact { get; set; }

    partial void OnEstCompactChanged(bool value)
    {
        Tarifs.EstCompact = value;
        Types.EstCompact = value;
        Periodes.EstCompact = value;
    }
}

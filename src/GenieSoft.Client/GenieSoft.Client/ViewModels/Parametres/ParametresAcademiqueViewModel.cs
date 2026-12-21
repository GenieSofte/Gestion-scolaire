using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Académique » de Paramètres — refonte du 2026-10-15 (RAPPORT.md §96, Phase 1). L'ancien ViewModel de 1 071 lignes, qui
/// mélangeait sept sujets dans une grille de cartes, est découpé en SIX sections autonomes, chacune avec son ViewModel, sa vue et ses
/// tests :
/// <list type="number">
/// <item><see cref="Annees"/> — années scolaires et périodes de notation ;</item>
/// <item><see cref="Regles"/> — seuil de passage, délai de justification, capacité de classe, blocage du bulletin ;</item>
/// <item><see cref="Niveaux"/> — niveaux scolaires par cycle et filières professionnelles ;</item>
/// <item><see cref="TypesEvaluation"/> ;</item>
/// <item><see cref="StatutsEleves"/> ;</item>
/// <item><see cref="StatutsEnseignants"/>.</item>
/// </list>
/// Cette classe ne garde que la navigation entre sections (<see cref="SectionCle"/>) : une seule section est visible à la fois, les
/// autres conservent leur état (une saisie en cours n'est pas perdue en changeant de section).
/// </summary>
public sealed partial class ParametresAcademiqueViewModel : ViewModelBase
{
    public ParametresAcademiqueViewModel(
        AnneesScolairesViewModel annees, ReglesAcademiquesViewModel regles, NiveauxFilieresViewModel niveaux,
        TypesEvaluationViewModel typesEvaluation, StatutsElevesViewModel statutsEleves, StatutsEnseignantsViewModel statutsEnseignants,
        ModelesBulletinViewModel? modeles = null, PiecesDossierViewModel? pieces = null)
    {
        Pieces = pieces ?? new PiecesDossierViewModel();
        Annees = annees;
        Regles = regles;
        Niveaux = niveaux;
        TypesEvaluation = typesEvaluation;
        StatutsEleves = statutsEleves;
        StatutsEnseignants = statutsEnseignants;
        Modeles = modeles;

        // Seule AnneeScolaireConsulter est réservée à Secrétariat/Admin ; PeriodeNotationConsulter est aussi donnée aux Enseignants (saisie des notes).
        AccesRefuseMessage = GardeDroits.AutoriseUnDe(CodesPermission.AnneeScolaireConsulter)
            ? null
            : GardeDroits.MessageRefus("consulter cet écran");
    }

    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet onglet — la vue affiche alors ce message à la place des sections
    /// (2026-10-17, sous-projet 1 du masquage d'écrans sensibles).</summary>
    public string? AccesRefuseMessage { get; }

    public AnneesScolairesViewModel Annees { get; }

    public ReglesAcademiquesViewModel Regles { get; }

    public NiveauxFilieresViewModel Niveaux { get; }

    public TypesEvaluationViewModel TypesEvaluation { get; }

    /// <summary>Les pièces que l'école demande aux familles (RAPPORT.md §159).</summary>
    public PiecesDossierViewModel Pieces { get; }

    public StatutsElevesViewModel StatutsEleves { get; }

    public StatutsEnseignantsViewModel StatutsEnseignants { get; }

    /// <summary>Modèles de bulletin de l'école et modèle de chaque niveau (RAPPORT.md §119) ; null quand l'écran est construit sans
    /// leurs services (la sous-section « Bulletins » est alors absente).</summary>
    public ModelesBulletinViewModel? Modeles { get; }

    public bool AvecModeles => Modeles is not null;

    /// <summary>Sous-onglet « Carte scolaire » (2026-12-21, ancien onglet principal, §230) : le formulaire de l'Identité, enregistré par sa barre ;
    /// posé par <see cref="ParametresViewModel"/> seulement pour qui peut consulter l'établissement, sinon le sous-onglet est absent.</summary>
    public ParametresGeneralViewModel? Carte { get; set; }

    public bool AvecCarte => Carte is not null;

    // ---------- Navigation entre sections ----------

    /// <summary>« annees », « regles », « niveaux », « evaluations », « bulletins », « statuts-eleves » ou « statuts-enseignants ».</summary>
    [ObservableProperty]
    public partial string SectionCle { get; set; } = "annees";

    public bool SectionEstAnnees => SectionCle == "annees";
    public bool SectionEstRegles => SectionCle == "regles";
    public bool SectionEstNiveaux => SectionCle == "niveaux";
    public bool SectionEstEvaluations => SectionCle == "evaluations";
    public bool SectionEstPieces => SectionCle == "pieces";
    public bool SectionEstBulletins => SectionCle == "bulletins";
    public bool SectionEstCarte => SectionCle == "carte";
    public bool SectionEstStatutsEleves => SectionCle == "statuts-eleves";
    public bool SectionEstStatutsEnseignants => SectionCle == "statuts-enseignants";

    partial void OnSectionCleChanged(string value)
    {
        OnPropertyChanged(nameof(SectionEstAnnees));
        OnPropertyChanged(nameof(SectionEstRegles));
        OnPropertyChanged(nameof(SectionEstNiveaux));
        OnPropertyChanged(nameof(SectionEstEvaluations));
        OnPropertyChanged(nameof(SectionEstPieces));
        OnPropertyChanged(nameof(SectionEstBulletins));
        OnPropertyChanged(nameof(SectionEstStatutsEleves));
        OnPropertyChanged(nameof(SectionEstStatutsEnseignants));
        OnPropertyChanged(nameof(SectionEstCarte));

        // Logo et cachet de l'aperçu relus à chaque entrée, comme l'ancien onglet.
        if (value == "carte" && Carte is not null)
        {
            _ = Carte.ChargerVisuelsApercuAsync();
        }
    }

    [RelayCommand]
    private void SelectionnerSection(string cle) => SectionCle = cle;

    /// <summary>Vrai sur un écran étroit (posé par <see cref="ParametresViewModel"/>) : les sections se rangent en colonne.</summary>
    [ObservableProperty]
    public partial bool EstCompact { get; set; }

    partial void OnEstCompactChanged(bool value)
    {
        foreach (var section in new SectionParametresViewModelBase[] { Annees, Regles, Niveaux, TypesEvaluation, Pieces, StatutsEleves, StatutsEnseignants })
        {
            section.EstCompact = value;
        }

        if (Modeles is not null)
        {
            Modeles.EstCompact = value;
        }
    }
}

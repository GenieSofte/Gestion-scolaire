using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Famille d'une décision définitive de l'onglet Identité (RAPPORT.md §93).</summary>
public enum CategorieDecision
{
    NumeroAgrement,
    Cycle,
    TypeEnseignement,
}

/// <summary>
/// Une décision DÉFINITIVE possible pour l'établissement : une ligne de la carte « Décisions définitives » ET
/// une option de l'assistant d'activation (<see cref="Modals.ActivationDefinitiveViewModel"/>). Remplace les 6
/// cases à cocher d'origine : une case suggère un état réversible, alors qu'aucune de ces décisions ne l'est
/// (le domaine n'offre aucune désactivation, et verrouille le numéro d'agrément dès qu'il est défini).
/// </summary>
public sealed partial class DecisionDefinitive : ObservableObject
{
    public DecisionDefinitive(CategorieDecision categorie, string libelle, string description, string consequence,
        CycleApi? cycle = null, TypeEnseignementApi? typeEnseignement = null)
    {
        Categorie = categorie;
        Libelle = libelle;
        Description = description;
        Consequence = consequence;
        Cycle = cycle;
        TypeEnseignement = typeEnseignement;
    }

    public CategorieDecision Categorie { get; }

    /// <summary>Nom affiché : « Collège », « Professionnel », « Numéro d'agrément »…</summary>
    public string Libelle { get; }

    /// <summary>À quoi sert cette décision (sous le nom, sur la carte).</summary>
    public string Description { get; }

    /// <summary>Ce que la décision entraîne concrètement, en toutes lettres (étape « Vérifiez » de l'assistant).</summary>
    public string Consequence { get; }

    public CycleApi? Cycle { get; }

    public TypeEnseignementApi? TypeEnseignement { get; }

    /// <summary>Vrai pour le numéro d'agrément : seule décision qui demande une valeur saisie.</summary>
    public bool ANecessiteSaisie => Categorie == CategorieDecision.NumeroAgrement;

    /// <summary>Texte du bouton de la ligne : « Définir… » pour une valeur à saisir, « Activer… » sinon (les points de
    /// suspension annoncent qu'un assistant s'ouvre, qu'aucun effet n'est immédiat).</summary>
    public string LibelleAction => ANecessiteSaisie ? "Définir…" : "Activer…";

    /// <summary>Nom complet du bouton pour un lecteur d'écran : « Activer le cycle Collège ».</summary>
    public string NomAccessibleAction => Categorie switch
    {
        CategorieDecision.NumeroAgrement => "Définir le numéro d'agrément",
        CategorieDecision.Cycle => $"Activer le cycle {Libelle}",
        _ => $"Activer le type d'enseignement {Libelle}",
    };

    /// <summary>Vrai une fois la décision prise (état lu depuis la base locale, jamais déduit de l'interface).</summary>
    [ObservableProperty]
    public partial bool EstDefinie { get; set; }

    /// <summary>« Non activé », « Activé le 12/10/2026 », « Non défini », ou le numéro d'agrément lui-même.</summary>
    [ObservableProperty]
    public partial string EtatTexte { get; set; } = string.Empty;

    // ---------- Dans l'assistant ----------

    [ObservableProperty]
    public partial bool EstSelectionnee { get; set; }

    /// <summary>Travail 8 : le type d'enseignement non choisi n'est plus proposé (une école est générale OU professionnelle).</summary>
    [ObservableProperty]
    public partial bool EstMasquee { get; set; }

    /// <summary>Numéro d'agrément saisi (seulement si <see cref="ANecessiteSaisie"/>).</summary>
    [ObservableProperty]
    public partial string Valeur { get; set; } = string.Empty;

    /// <summary>Ressaisie du numéro d'agrément : une faute de frappe y est irréversible, donc saisie deux fois.</summary>
    [ObservableProperty]
    public partial string ValeurConfirmation { get; set; } = string.Empty;

    /// <summary>Erreur du numéro lui-même (vide, trop long) — affichée sous le PREMIER champ.</summary>
    [ObservableProperty]
    public partial string? ErreurSaisie { get; set; }

    /// <summary>Erreur de la ressaisie (« les deux saisies ne sont pas identiques ») — affichée sous le SECOND champ, celui
    /// que l'on doit corriger ou refaire.</summary>
    [ObservableProperty]
    public partial string? ErreurConfirmationSaisie { get; set; }

    /// <summary>Issue de cette option à l'étape « Résultat » : null avant exécution.</summary>
    [ObservableProperty]
    public partial bool? ResultatReussi { get; set; }

    [ObservableProperty]
    public partial string? MessageResultat { get; set; }

    // Booléens non nullables pour la vue (une liaison compilée sur un « bool? » est fragile).
    public bool ResultatEstSucces => ResultatReussi == true;

    public bool ResultatEstEchec => ResultatReussi == false;

    partial void OnResultatReussiChanged(bool? value)
    {
        OnPropertyChanged(nameof(ResultatEstSucces));
        OnPropertyChanged(nameof(ResultatEstEchec));
    }

    /// <summary>Remet à zéro tout ce qui ne vaut que pour une ouverture de l'assistant.</summary>
    public void ReinitialiserAssistant()
    {
        EstSelectionnee = false;
        Valeur = string.Empty;
        ValeurConfirmation = string.Empty;
        ErreurSaisie = null;
        ErreurConfirmationSaisie = null;
        ResultatReussi = null;
        MessageResultat = null;
    }
}

/// <summary>Bilan renvoyé à la carte quand l'assistant se ferme : seul le nombre compte pour elle (elle relit l'état réel).</summary>
public sealed record ResultatActivationDefinitive(int NombreReussies, int NombreEchecs);

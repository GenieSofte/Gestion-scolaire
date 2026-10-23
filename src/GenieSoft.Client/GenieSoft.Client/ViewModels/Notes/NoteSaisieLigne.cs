using System;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Une ligne de la saisie d'une évaluation : UN élève, UN champ de note large, UN statut en clair (RAPPORT.md §110, lot 1B). Remplace la cellule « champ numérique + flèches + case Absent » de 110 px,
/// où la note saisie était coupée (« 14,5 » s'affichait « 1 »).
///
/// Trois états exclusifs, dits en mots : <b>Noté</b> (une valeur), <b>Absent</b> (compte 0 dans la moyenne, règle validée) et <b>Non noté</b> (exclu de la moyenne). Taper une valeur retire l'absence ; marquer
/// « Absent » efface la valeur : l'état contradictoire « absent avec une note » ne peut plus se former (RAPPORT.md §109, B6). La note est contrôlée À LA FRAPPE par la règle du Domaine (<see cref="ReglesNote"/>),
/// donc avec exactement le message que le serveur donnerait.</summary>
public sealed partial class NoteSaisieLigne : ObservableObject
{
    private bool _miseAJourInterne;

    public NoteSaisieLigne(
        Guid eleveId, string nom, string initiales, string matricule, decimal bareme, bool estLectureSeule,
        decimal? valeur, bool absent, bool existeEnBase, Guid? noteId = null, bool neutralisee = false, string? motifNeutralisation = null)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Bareme = bareme;
        NoteId = noteId;
        EstNeutralisee = neutralisee;
        MotifNeutralisation = motifNeutralisation;
        // Une note neutralisée ne se modifie pas : il faut d'abord la rétablir (RAPPORT.md §120).
        EstLectureSeule = estLectureSeule || neutralisee;

        // Une note enregistrée « absente » AVEC une valeur (ancienne donnée) est lue comme absente : c'est ce que le calcul des moyennes retient.
        ValeurInitiale = absent ? null : valeur;
        AbsentInitial = absent;
        ExisteEnBase = existeEnBase;

        _miseAJourInterne = true;
        Texte = ValeurInitiale is { } v ? ReglesNote.FormaterNombre(v) : string.Empty;
        EstAbsent = absent;
        _miseAJourInterne = false;
        Reevaluer();
    }

    public Guid EleveId { get; }

    /// <summary>Numéro d'ordre dans la liste (1, 2, 3…) et fond alterné une ligne sur deux (RAPPORT.md §114, S9).</summary>
    [ObservableProperty]
    public partial int Numero { get; set; }

    public bool EstLignePaire => Numero % 2 == 0;

    partial void OnNumeroChanged(int value) => OnPropertyChanged(nameof(EstLignePaire));

    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }
    public decimal Bareme { get; }

    /// <summary>« 20 », « 12,5 » : le barème écrit à côté du champ de note.</summary>
    public string BaremeAffiche => ReglesNote.FormaterNombre(Bareme);

    /// <summary>Posé par l'écran : ouvre l'historique de CETTE note (le menu de la ligne ne connaît pas l'écran).</summary>
    public Action<NoteSaisieLigne>? SurDemandeHistorique { get; set; }

    [RelayCommand]
    private void VoirHistorique() => SurDemandeHistorique?.Invoke(this);

    // ---------- Neutralisation (RAPPORT.md §120) ----------

    /// <summary>Identifiant de la note enregistrée, ou null si l'élève n'a pas encore de note (rien à neutraliser).</summary>
    public Guid? NoteId { get; }

    /// <summary>La note est neutralisée : elle reste visible, barrée, et ne compte plus dans aucune moyenne.</summary>
    public bool EstNeutralisee { get; }

    public string? MotifNeutralisation { get; }

    /// <summary>« Neutralisée : Fraude », lu en info-bulle sur l'étiquette.</summary>
    public string InfoNeutralisation => string.IsNullOrWhiteSpace(MotifNeutralisation) ? "Neutralisée" : $"Neutralisée : {MotifNeutralisation}";

    /// <summary>Posé par l'écran : l'élève a une note enregistrée, l'évaluation n'est pas annulée et l'utilisateur en a le droit.</summary>
    public bool PeutNeutraliser { get; set; }

    /// <summary>Posé par l'écran : la note est neutralisée et l'utilisateur a le droit de la rétablir.</summary>
    public bool PeutRetablirNeutralisation { get; set; }

    /// <summary>Posé par l'écran : ouvre la modale du motif (le menu de la ligne ne connaît pas l'écran).</summary>
    public Func<NoteSaisieLigne, Task>? SurDemandeNeutralisation { get; set; }

    /// <summary>Posé par l'écran : rétablit la note.</summary>
    public Func<NoteSaisieLigne, Task>? SurDemandeRetablissementNeutralisation { get; set; }

    [RelayCommand]
    private Task Neutraliser() => SurDemandeNeutralisation?.Invoke(this) ?? Task.CompletedTask;

    [RelayCommand]
    private Task RetablirNeutralisation() => SurDemandeRetablissementNeutralisation?.Invoke(this) ?? Task.CompletedTask;

    /// <summary>Vrai si l'évaluation est verrouillée ou si l'utilisateur n'a pas le droit de saisir : le champ et le menu sont alors désactivés.</summary>
    public bool EstLectureSeule { get; }

    public bool EstEditable => !EstLectureSeule;

    // État tel qu'enregistré (ligne de base de la détection de modification).
    public decimal? ValeurInitiale { get; private set; }
    public bool AbsentInitial { get; private set; }
    public bool ExisteEnBase { get; private set; }

    [ObservableProperty]
    public partial string Texte { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstAbsent { get; set; }

    /// <summary>Message sous le champ (jamais technique), ou null quand la ligne est valide.</summary>
    [ObservableProperty]
    public partial string? Erreur { get; set; }

    /// <summary>La note saisie, ou null (cellule vide, absent, ou texte illisible).</summary>
    public decimal? Valeur { get; private set; }

    public bool EstValide => Erreur is null;
    public bool AUneErreur => Erreur is not null;

    public EtatNote Etat => ReglesNote.Etat(Valeur, EstAbsent);
    public EtatNote EtatInitial => ExisteEnBase ? ReglesNote.Etat(ValeurInitiale, AbsentInitial) : EtatNote.NonNote;

    public bool EstNote => Etat == EtatNote.Note;
    public bool EstAbsentAffiche => Etat == EtatNote.Absent;
    public bool EstNonNote => Etat == EtatNote.NonNote;

    public string EtatLibelle => EstNeutralisee
        ? "Neutralisée"
        : Etat switch
        {
            EtatNote.Absent => "Absent · compte 0",
            EtatNote.Note => "Noté",
            _ => "Non noté",
        };

    /// <summary>Texte gris du champ vide : « abs » pour un absent, « — » sinon (le champ dit l'état sans colonne de plus, S10).</summary>
    public string Indication => Etat == EtatNote.Absent ? "abs" : "—";

    /// <summary>L'état n'est écrit à côté du champ que s'il ne s'y lit pas déjà : « Noté » est évident (S11).</summary>
    public bool EtatAAfficher => Etat != EtatNote.Note || EstNeutralisee;

    /// <summary>L'étiquette d'état est jaune pour une absence et pour une note neutralisée.</summary>
    public bool EtiquetteAttention => EstAbsentAffiche || EstNeutralisee;

    /// <summary>L'étiquette est grise pour « Non noté » (sauf si la note est neutralisée).</summary>
    public bool EtiquetteNeutre => EstNonNote && !EstNeutralisee;

    /// <summary>Vrai si la ligne diffère de ce qui est enregistré (valeur, absence), ou si le texte saisi est illisible (la ligne doit alors être corrigée, pas ignorée).</summary>
    public bool EstModifiee =>
        Erreur is not null
        || EstAbsent != AbsentInitial
        || (!EstAbsent && Valeur != ValeurInitiale);

    /// <summary>L'état enregistré, en mots : « 12 », « Absent », « Non noté ». Sert à la modale « Avant → Après ».</summary>
    public string TexteInitial => Decrire(EtatInitial, ValeurInitiale);

    /// <summary>L'état saisi, en mots.</summary>
    public string TexteActuel => Decrire(Etat, Valeur);

    private static string Decrire(EtatNote etat, decimal? valeur) => etat switch
    {
        EtatNote.Absent => "Absent",
        EtatNote.Note when valeur is { } v => ReglesNote.FormaterNombre(v),
        _ => "Non noté",
    };

    partial void OnTexteChanged(string value)
    {
        if (_miseAJourInterne)
        {
            return;
        }

        _miseAJourInterne = true;
        try
        {
            // Taper une note retire l'absence : les deux états sont exclusifs dans les deux sens.
            if (!string.IsNullOrWhiteSpace(value) && EstAbsent)
            {
                EstAbsent = false;
            }
        }
        finally
        {
            _miseAJourInterne = false;
        }

        Reevaluer();
    }

    partial void OnEstAbsentChanged(bool value)
    {
        if (_miseAJourInterne)
        {
            return;
        }

        _miseAJourInterne = true;
        try
        {
            if (value && !string.IsNullOrEmpty(Texte))
            {
                Texte = string.Empty;
            }
        }
        finally
        {
            _miseAJourInterne = false;
        }

        Reevaluer();
    }

    /// <summary>« Absent » : efface la note, compte 0 dans la moyenne.</summary>
    [RelayCommand]
    private void MarquerAbsent()
    {
        if (EstLectureSeule)
        {
            return;
        }

        EstAbsent = true;
    }

    /// <summary>« Non noté » : efface la note et l'absence ; l'élève est exclu de la moyenne (à ne pas confondre avec un zéro).</summary>
    [RelayCommand]
    private void MarquerNonNote()
    {
        if (EstLectureSeule)
        {
            return;
        }

        _miseAJourInterne = true;
        try
        {
            Texte = string.Empty;
            EstAbsent = false;
        }
        finally
        {
            _miseAJourInterne = false;
        }

        Reevaluer();
    }

    /// <summary>Remet la ligne dans l'état enregistré.</summary>
    public void Retablir()
    {
        _miseAJourInterne = true;
        try
        {
            Texte = ValeurInitiale is { } v ? ReglesNote.FormaterNombre(v) : string.Empty;
            EstAbsent = AbsentInitial;
        }
        finally
        {
            _miseAJourInterne = false;
        }

        Reevaluer();
    }

    /// <summary>Après un enregistrement réussi : l'état saisi devient l'état enregistré.</summary>
    public void MarquerCommeEnregistree()
    {
        ValeurInitiale = EstAbsent ? null : Valeur;
        AbsentInitial = EstAbsent;
        ExisteEnBase = ExisteEnBase || Etat != EtatNote.NonNote;
        Reevaluer();
    }

    /// <summary>Relit le texte, applique la règle du Domaine et prévient l'interface de tout ce qui en dépend.</summary>
    private void Reevaluer()
    {
        Valeur = null;
        Erreur = null;

        if (!TenterLire(Texte, out var lue))
        {
            Erreur = "Saisissez un nombre (ex. 14,5).";
        }
        else
        {
            Valeur = lue;
            Erreur = ReglesNote.Valider(lue, EstAbsent, Bareme).Erreur(ReglesNote.ChampValeur);
        }

        OnPropertyChanged(nameof(Valeur));
        OnPropertyChanged(nameof(EstValide));
        OnPropertyChanged(nameof(AUneErreur));
        OnPropertyChanged(nameof(Etat));
        OnPropertyChanged(nameof(EstNote));
        OnPropertyChanged(nameof(EstAbsentAffiche));
        OnPropertyChanged(nameof(EstNonNote));
        OnPropertyChanged(nameof(EtatLibelle));
        OnPropertyChanged(nameof(Indication));
        OnPropertyChanged(nameof(EtatAAfficher));
        OnPropertyChanged(nameof(EtiquetteAttention));
        OnPropertyChanged(nameof(EtiquetteNeutre));
        OnPropertyChanged(nameof(EstModifiee));
        OnPropertyChanged(nameof(TexteInitial));
        OnPropertyChanged(nameof(TexteActuel));
    }

    /// <summary>Lit « 14,5 » ou « 14.5 » ; un champ vide est valide (Non noté). Tout autre texte est illisible.</summary>
    private static bool TenterLire(string texte, out decimal? valeur)
    {
        valeur = null;
        var propre = texte.Trim();
        if (propre.Length == 0)
        {
            return true;
        }

        if (decimal.TryParse(propre.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var lue))
        {
            valeur = lue;
            return true;
        }

        return false;
    }
}

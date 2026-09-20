using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Une ligne du mode saisie (un élève, une valeur de note pour l'évaluation
/// actuellement sélectionnée). Remplace NoteEleveLigne (3 colonnes fixes,
/// hors périmètre du modèle réel) — voir NotesViewModel.
/// </summary>
public partial class NoteSaisieLigne : ObservableObject
{
    public Guid EleveId { get; }
    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }

    /// <summary>Identifiant de la Note déjà enregistrée pour cet élève sur
    /// cette évaluation, ou null si aucune note n'existe encore — détermine
    /// si l'enregistrement appelle CreerNoteAsync ou ModifierNoteAsync.</summary>
    public Guid? NoteId { get; private set; }

    [ObservableProperty]
    public partial decimal? Valeur { get; set; }

    public NoteSaisieLigne(Guid eleveId, string nom, string initiales, string matricule, Guid? noteId, decimal? valeur)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        NoteId = noteId;
        Valeur = valeur;
    }

    /// <summary>Appelé après une création réussie, pour que les enregistrements suivants de cette ligne appellent ModifierNoteAsync plutôt que CreerNoteAsync.</summary>
    public void MarquerEnregistree(Guid noteId) => NoteId = noteId;
}

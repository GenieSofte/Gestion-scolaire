using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Modifier le modèle » d'un bulletin de l'école (RAPPORT.md §119) : le nom, le titre, les lignes d'en-tête, les
/// rangs, les colonnes affichées et les cases de conduite et de travail. Les règles de calcul des composantes ne se changent pas ici
/// (elles restent celles du modèle dupliqué). Ferme avec vrai si le modèle est enregistré.</summary>
public sealed partial class ModifierModeleBulletinViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _gabaritId;
    private readonly DefinitionModeleBulletin _definition;
    private readonly IModelesBulletinRepository _gestion;
    private readonly IReadOnlyList<string> _autresNoms;

    public ModifierModeleBulletinViewModel(GabaritBulletinApiDto modele, IModelesBulletinRepository gestion, IReadOnlyList<string> autresNoms)
    {
        _gabaritId = modele.Id;
        _definition = modele.DefinitionTypee ?? throw new DomainException("Ce modèle n'a pas de définition lisible : il ne peut pas être modifié.");
        _gestion = gestion;
        _autresNoms = autresNoms;

        var presentation = _definition.Presentation;
        Nom = modele.Nom;
        TitreBulletin = presentation.Titre;
        EnteteTexte = string.Join('\n', presentation.LignesEntete);
        ChoixConduiteTexte = string.Join('\n', presentation.ChoixConduite);
        ChoixTravailTexte = string.Join('\n', presentation.ChoixTravail);
        RangGeneral = _definition.Calcul.RangGeneral;
        RangParMatiere = _definition.Calcul.RangParMatiere;
        ColonnePoints = presentation.ColonnePoints;
        ColonneVisa = presentation.ColonneVisa;
        AppreciationParMatiere = presentation.AppreciationParMatiere;
        AppreciationGenerale = presentation.AppreciationGenerale;
        NotesMultipliees = presentation.NotesMultipliees;
        EstProfessionnel = presentation.Disposition == DispositionBulletin.Professionnelle;
    }

    /// <summary>Vrai pour la mise en page « Formation professionnelle » : elle n'a ni colonne de visa ni rang par matière.</summary>
    public bool EstProfessionnel { get; }

    public bool EstCollege => !EstProfessionnel;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial string TitreBulletin { get; set; }

    [ObservableProperty]
    public partial string? TitreErreur { get; set; }

    /// <summary>Une ligne d'en-tête par ligne de texte (nom de l'école, adresse, devise…).</summary>
    [ObservableProperty]
    public partial string EnteteTexte { get; set; }

    [ObservableProperty]
    public partial string ChoixConduiteTexte { get; set; }

    [ObservableProperty]
    public partial string ChoixTravailTexte { get; set; }

    [ObservableProperty]
    public partial bool RangGeneral { get; set; }

    [ObservableProperty]
    public partial bool RangParMatiere { get; set; }

    [ObservableProperty]
    public partial bool ColonnePoints { get; set; }

    [ObservableProperty]
    public partial bool ColonneVisa { get; set; }

    [ObservableProperty]
    public partial bool AppreciationParMatiere { get; set; }

    [ObservableProperty]
    public partial bool AppreciationGenerale { get; set; }

    [ObservableProperty]
    public partial bool NotesMultipliees { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    partial void OnNomChanged(string value) => NomErreur = null;

    partial void OnTitreBulletinChanged(string value) => TitreErreur = null;

    private static IReadOnlyList<string> Lignes(string texte) =>
        texte.Split('\n').Select(TexteNormalise.Nettoyer).Where(l => l.Length > 0).ToList();

    /// <summary>La définition du modèle avec les choix de la modale (les règles de calcul des composantes ne changent pas).</summary>
    private DefinitionModeleBulletin Construire() => _definition with
    {
        Calcul = _definition.Calcul with { RangGeneral = RangGeneral, RangParMatiere = RangParMatiere },
        Presentation = _definition.Presentation with
        {
            Titre = TexteNormalise.Nettoyer(TitreBulletin),
            LignesEntete = Lignes(EnteteTexte),
            ChoixConduite = Lignes(ChoixConduiteTexte),
            ChoixTravail = Lignes(ChoixTravailTexte),
            ColonnePoints = ColonnePoints,
            ColonneVisa = ColonneVisa,
            AppreciationParMatiere = AppreciationParMatiere,
            AppreciationGenerale = AppreciationGenerale,
            NotesMultipliees = NotesMultipliees,
        },
    };

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        var definition = Construire();
        var resultat = ReglesModeleBulletin.Valider(Nom, definition, _autresNoms);
        NomErreur = resultat.Erreur(ReglesModeleBulletin.ChampNom);
        TitreErreur = resultat.Erreur(ReglesModeleBulletin.ChampEntete);
        if (!resultat.EstValide)
        {
            // Une erreur qui n'appartient à aucun champ de la modale (une composante, par exemple) reste lisible en bas.
            MessageErreur = NomErreur is null && TitreErreur is null ? resultat.Erreurs[0].Message : null;
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _gestion.ModifierAsync(_gabaritId, Nom, definition, CancellationToken.None);
            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = "Le modèle n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours)
        {
            Fermer(false);
        }
    }
}

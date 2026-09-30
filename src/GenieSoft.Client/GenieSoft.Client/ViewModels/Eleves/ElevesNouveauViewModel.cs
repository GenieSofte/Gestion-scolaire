using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Alimente ElevesNouveauView : le formulaire d'inscription d'un nouvel
/// élève, appelant réellement POST /api/eleves — fusion du câblage Api de
/// l'ami avec la fidélité de transcription d'origine (eleves-nouveau.html,
/// 408 lignes).
///
/// Ce que l'Api ajoute de réel par rapport à la maquette d'origine :
/// Matricule (saisi ici, l'Api ne le génère pas automatiquement — contraire
/// à l'hypothèse initiale de la tâche C4) et Statut (ComboBox chargé
/// depuis GET /api/statuts-eleves, remplace le ComboBox Classe qui n'a pas
/// d'équivalent direct côté Api aujourd'hui).
///
/// Ce qui a été RESTAURÉ après le premier câblage de l'ami (qui les avait
/// retirés) : LieuNaissance/RegimeIndex/EtablissementPrecedent — aucun de
/// ces 3 champs ne dépend d'un endpoint manquant, rien ne justifiait de les
/// retirer en même temps que les données en dur. Le bloc "Tuteur principal"
/// EST bien lié à un endpoint qui n'existe pas encore (création/liaison
/// d'un tuteur, appel Api distinct de la création de l'élève) : conservé
/// VISIBLE et saisissable (fidélité de l'écran), mais explicitement non
/// envoyé ni validé au submit — voir la note sur la carte "Tuteur
/// principal" plus bas et dans la vue.
/// </summary>
public partial class ElevesNouveauViewModel : ViewModelBase
{
    /// <summary>eleves-nouveau.html:385 : format d'email simple, repris tel
    /// quel (pas de validation RFC complète, la maquette n'en fait pas
    /// non plus).</summary>
    private static readonly Regex FormatEmailSimple = new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);

    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;

    /// <summary>Fil d'Ariane (eleves-nouveau.html:78-82).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Nouvel élève", true),
    ];

    public ObservableCollection<StatutEleveApiDto> StatutsDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementStatuts { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    // ---------- Identité (eleves-nouveau.html:91-154) ----------

    /// <summary>Généré automatiquement côté Api dans la maquette d'origine —
    /// en réalité, POST /api/eleves exige un matricule fourni par
    /// l'appelant (voir CreerEleveApiRequest.NumeroMatricule).</summary>
    [ObservableProperty]
    public partial string Matricule { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MatriculeErreur { get; set; }

    [ObservableProperty]
    public partial string Prenom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateNaissance { get; set; }

    [ObservableProperty]
    public partial string? DateNaissanceErreur { get; set; }

    [ObservableProperty]
    public partial string LieuNaissance { get; set; } = string.Empty;

    /// <summary>Index sélectionné du ComboBox Sexe (0=Féminin, 1=Masculin,
    /// -1=aucun). Réellement optionnel côté Api (Eleve.Sexe est nullable) :
    /// aucune erreur n'est calculée sur ce champ — écart assumé par rapport
    /// à la maquette d'origine (qui l'affichait comme visuellement
    /// obligatoire sans jamais le valider non plus), plus exact que
    /// l'hypothèse initiale de C4.</summary>
    [ObservableProperty]
    public partial int SexeIndex { get; set; } = -1;

    /// <summary>Index du ComboBox Régime. "Externe" est le premier
    /// &lt;option&gt; du HTML (:145-149), déjà sélectionné par défaut par un
    /// navigateur — index initial 0. Purement local (n'est pas envoyé à
    /// l'Api aujourd'hui, aucun endpoint n'en a besoin), donc restauré tel
    /// quel plutôt que retiré.</summary>
    [ObservableProperty]
    public partial int RegimeIndex { get; set; }

    // ---------- Scolarité ----------

    /// <summary>Remplace "Classe" de la maquette d'origine — l'affectation à
    /// une classe est un appel Api distinct (inscription), non orchestré
    /// ici. Chargé depuis GET /api/statuts-eleves.</summary>
    [ObservableProperty]
    public partial StatutEleveApiDto? StatutSelectionne { get; set; }

    [ObservableProperty]
    public partial string? StatutErreur { get; set; }

    [ObservableProperty]
    public partial string EtablissementPrecedent { get; set; } = string.Empty;

    // ---------- Tuteur principal (eleves-nouveau.html:181-209) ----------
    //
    // Conservé visible et saisissable (fidélité de l'écran) mais NON envoyé
    // à l'Api et NON validé au submit : la création/liaison d'un tuteur est
    // un appel Api distinct (POST /api/tuteurs + POST /api/eleves-tuteurs),
    // pas encore orchestré depuis cet écran. Un texte d'aide dans la vue le
    // signale explicitement à l'utilisateur plutôt que de faire disparaître
    // toute la carte.

    [ObservableProperty]
    public partial string TuteurNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int TuteurRelationIndex { get; set; }

    [ObservableProperty]
    public partial string TuteurTel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TuteurEmail { get; set; } = string.Empty;

    // ---------- Barre d'action ----------

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    // ---------- markDirty (eleves-nouveau.html:304-306) ----------
    //
    // Un partial void On<Propriete>Changed par champ de formulaire (pas les
    // propriétés d'erreur ni StatutFormulaire lui-même) — même patron que
    // ConnexionViewModel/MainViewModel. Le bloc Tuteur marque aussi le
    // formulaire modifié (l'utilisateur voit "Modifications non
    // enregistrées" dès qu'il y touche), même s'il n'est pas envoyé : la
    // barre de statut reflète la saisie, pas seulement ce qui sera transmis.

    partial void OnMatriculeChanged(string value) => MarquerModifie();
    partial void OnPrenomChanged(string value) => MarquerModifie();
    partial void OnNomChanged(string value) => MarquerModifie();
    partial void OnDateNaissanceChanged(DateTimeOffset? value) => MarquerModifie();
    partial void OnLieuNaissanceChanged(string value) => MarquerModifie();
    partial void OnSexeIndexChanged(int value) => MarquerModifie();
    partial void OnRegimeIndexChanged(int value) => MarquerModifie();
    partial void OnStatutSelectionneChanged(StatutEleveApiDto? value) => MarquerModifie();
    partial void OnEtablissementPrecedentChanged(string value) => MarquerModifie();
    partial void OnTuteurNomChanged(string value) => MarquerModifie();
    partial void OnTuteurRelationIndexChanged(int value) => MarquerModifie();
    partial void OnTuteurTelChanged(string value) => MarquerModifie();
    partial void OnTuteurEmailChanged(string value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    public ElevesNouveauViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>())
    {
    }

    public ElevesNouveauViewModel(IEleveRepository serviceEleves, IStatutEleveRepository serviceStatutsEleves)
    {
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _ = ChargerStatutsAsync();
    }

    private async Task ChargerStatutsAsync()
    {
        EstChargementStatuts = true;

        if (!SessionUtilisateur.EstConnecte)
        {
            StatutFormulaire = "Vous devez être connecté pour inscrire un élève.";
            EstChargementStatuts = false;
            return;
        }

        try
        {
            var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(CancellationToken.None);
            StatutsDisponibles.Clear();
            foreach (var statut in statuts) StatutsDisponibles.Add(statut);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de charger les statuts d'élève : {ex.Message}";
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargementStatuts = false;
        }
    }

    /// <summary>
    /// eleves-nouveau.html:372-389 (submit du formulaire) : vide toutes les
    /// erreurs, les recalcule champ par champ, puis appelle réellement
    /// POST /api/eleves si tout est valide. Seuls les champs que l'Api
    /// accepte aujourd'hui (Matricule/Prenom/Nom/DateNaissance/Statut/Sexe)
    /// sont validés et envoyés — LieuNaissance/Régime/EtablissementPrecedent/
    /// Tuteur restent saisissables pour la fidélité de l'écran mais ne
    /// bloquent jamais la soumission et ne partent jamais dans la requête.
    /// </summary>
    [RelayCommand]
    private async Task Inscrire()
    {
        MatriculeErreur = string.IsNullOrWhiteSpace(Matricule) ? "Le matricule est obligatoire." : null;
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire." : null;
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire." : null;
        DateNaissanceErreur = DateNaissance is null ? "La date de naissance est obligatoire." : null;
        StatutErreur = StatutSelectionne is null ? "Choisissez un statut." : null;

        if (MatriculeErreur is not null || PrenomErreur is not null || NomErreur is not null
            || DateNaissanceErreur is not null || StatutErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        var sexe = SexeIndex switch
        {
            0 => "Féminin",
            1 => "Masculin",
            _ => null,
        };

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerEleveApiRequest(Matricule, Prenom, Nom, DateNaissance!.Value.Date, StatutSelectionne!.Id, sexe);
            await _serviceEleves.CreerEleveAsync(requete, CancellationToken.None);

            Matricule = string.Empty;
            Prenom = string.Empty;
            Nom = string.Empty;
            DateNaissance = null;
            LieuNaissance = string.Empty;
            SexeIndex = -1;
            RegimeIndex = 0;
            StatutSelectionne = null;
            EtablissementPrecedent = string.Empty;
            TuteurNom = string.Empty;
            TuteurRelationIndex = 0;
            TuteurTel = string.Empty;
            TuteurEmail = string.Empty;
            StatutFormulaire = "Élève inscrit avec succès.";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex);
        }
        catch (DbUpdateException)
        {
            StatutFormulaire = "Ce numéro matricule est déjà utilisé.";
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }
}

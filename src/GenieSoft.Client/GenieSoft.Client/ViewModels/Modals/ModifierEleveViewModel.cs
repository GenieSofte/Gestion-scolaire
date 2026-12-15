using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier un élève" (2026-09-21, refonte Élèves validée — demandée
/// explicitement comme modale plutôt que réutilisation de l'écran "Nouvel
/// élève" en plein écran, contrairement au prototype eleves-nouveau.html?
/// edit=1). Édite les champs réellement mutables d'un élève (Prénom, Nom,
/// Date de naissance, Sexe, via PUT /api/eleves/{id}) — même gabarit que
/// ModifierEnseignantViewModel. Le matricule se corrige ici en numérotation
/// manuelle (RAPPORT.md §221) ; en automatique il est affiché, verrouillé. Le
/// statut a sa propre action dédiée (Archiver/Réactiver, voir ElevesListeViewModel).
///
/// Revue d'équipe du 2026-10-02 (RAPPORT.md §39.16, même rigueur que
/// ElevesNouveauViewModel — §39.13) :
/// - Validation vivante (Valider* centralisés, appelés à la fois par chaque
///   On*Changed ET par EnregistrerAsync) — avant cette revue, les erreurs
///   n'étaient recalculées qu'au clic sur "Enregistrer les modifications".
/// - Bornes alignées sur le Domaine (Prénom/Nom ≤ 100) + MaxLength sur
///   chaque TextBox, date de naissance bornée à [aujourd'hui − 100 ans,
///   aujourd'hui] — aucune des deux n'existait avant cette revue.
/// - "Sexe" devient un ComboBox à 2 choix fixes (Féminin/Masculin/aucun) au
///   lieu d'un TextBox libre : supprime une surface de validation entière
///   (une faute de frappe n'était détectée que côté serveur, borne réelle
///   10 caractères) et aligne cet écran sur "Nouvel Élève". Une valeur
///   historique qui ne correspond à aucun des deux (saisie libre d'avant
///   cette revue) retombe sur "aucun" plutôt que de deviner.
/// - Lieu de naissance/Établissement précédent/Photo AJOUTÉS (recommandation
///   d'équipe) : capturés une seule fois à la création jusqu'alors, jamais
///   corrigeables — même service de stockage local que ElevesNouveauViewModel
///   (IServicePhotoEleve), même validation de bornes (100/150 caractères).
/// - Message d'échec personnalisé : "Impossible de modifier {Prénom Nom} :
///   {raison}" au lieu du texte brut de l'exception seul.
/// </summary>
public sealed partial class ModifierEleveViewModel : ModalViewModelBase<bool>
{
    private readonly EleveLigne _eleve;
    private readonly IEleveRepository _serviceEleves;
    private readonly IServicePhotoEleve _servicePhoto;
    private readonly IServiceMatricules? _serviceMatricules;
    private readonly string _matriculeAvant;

    /// <summary>Matricules des AUTRES élèves (sans espaces autour, casse ignorée) et leur porteur : doublon signalé à la frappe (§221).</summary>
    private readonly Dictionary<string, string> _matriculesAutres = new(StringComparer.OrdinalIgnoreCase);

    [ObservableProperty]
    public partial string Matricule { get; set; }

    [ObservableProperty]
    public partial string? MatriculeErreur { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstMatriculeManuel), nameof(AideMatricule))]
    public partial bool EstMatriculeAutomatique { get; set; }

    public bool EstMatriculeManuel => !EstMatriculeAutomatique;

    public string AideMatricule => EstMatriculeAutomatique
        ? "Numérotation automatique : le matricule est attribué par le logiciel et ne se modifie pas."
        : "Facultatif. Laissez vide si l'élève n'a pas encore de matricule.";

    /// <summary>Le message affiché après l'enregistrement : la correction du matricule est nommée, avec ce qui est conservé.</summary>
    public string MessageSucces => Matricule.Trim() == _matriculeAvant
        ? $"Le dossier de {Prenom} {Nom} a été mis à jour."
        : Matricule.Trim().Length == 0 ? $"Le matricule de {Prenom} {Nom} a été retiré. Ses notes et ses paiements sont conservés."
        : _matriculeAvant.Length == 0 ? $"{Prenom} {Nom} a maintenant le matricule {Matricule.Trim()}. Ses notes et ses paiements sont conservés."
        : $"Matricule corrigé : {_matriculeAvant} → {Matricule.Trim()}. Les notes et les paiements de {Prenom} {Nom} sont conservés.";

    [ObservableProperty]
    public partial string Prenom { get; set; }

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateNaissance { get; set; }

    [ObservableProperty]
    public partial string? DateNaissanceErreur { get; set; }

    /// <summary>0=Féminin, 1=Masculin, -1=aucun — même correspondance
    /// directe que ElevesNouveauViewModel.SexeIndex. Réellement optionnel
    /// côté Api (Eleve.Sexe est nullable) : aucune erreur n'est calculée sur
    /// ce champ.</summary>
    [ObservableProperty]
    public partial int SexeIndex { get; set; }

    [ObservableProperty]
    public partial string LieuNaissance { get; set; }

    [ObservableProperty]
    public partial string? LieuNaissanceErreur { get; set; }

    [ObservableProperty]
    public partial string EtablissementPrecedent { get; set; }

    [ObservableProperty]
    public partial string? EtablissementPrecedentErreur { get; set; }

    /// <summary>Adresse de résidence, texte libre facultatif borné à <see cref="Eleve.LongueurAdresseMax"/> caractères (RAPPORT.md §106).</summary>
    [ObservableProperty]
    public partial string Adresse { get; set; }

    [ObservableProperty]
    public partial string? AdresseErreur { get; set; }

    [ObservableProperty]
    public partial string? PhotoNomFichier { get; set; }

    [ObservableProperty]
    public partial string? PhotoCheminApercu { get; set; }

    [ObservableProperty]
    public partial string? PhotoErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    partial void OnMatriculeChanged(string value) => ValiderMatricule();
    partial void OnPrenomChanged(string value) => ValiderPrenom();
    partial void OnNomChanged(string value) => ValiderNom();
    partial void OnDateNaissanceChanged(DateTimeOffset? value) => ValiderDateNaissance();
    partial void OnLieuNaissanceChanged(string value) => ValiderLieuNaissance();
    partial void OnEtablissementPrecedentChanged(string value) => ValiderEtablissementPrecedent();
    partial void OnAdresseChanged(string value) => ValiderAdresse();

    private void ValiderMatricule() =>
        MatriculeErreur = EstMatriculeAutomatique ? null
            : Matricule.Trim().Length > 50 ? "Le matricule ne doit pas dépasser 50 caractères."
            : _matriculesAutres.TryGetValue(Matricule.Trim(), out var porteur)
                ? $"Le matricule {Matricule.Trim()} est déjà utilisé par {porteur}. Vérifiez-le ou laissez le champ vide."
                : null;

    private void ValiderPrenom() =>
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire."
            : Prenom.Trim().Length > 100 ? "Le prénom ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderNom() =>
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire."
            : Nom.Trim().Length > 100 ? "Le nom ne doit pas dépasser 100 caractères."
            : null;

    /// <summary>Bornée à [aujourd'hui − 100 ans, aujourd'hui], même
    /// raisonnement que ElevesNouveauViewModel.ValiderDateNaissance (RAPPORT.md
    /// §39.13) : le Domaine n'impose aucune borne sur DateNaissance, rien ne
    /// l'aurait jamais signalé côté serveur non plus.</summary>
    private void ValiderDateNaissance()
    {
        if (DateNaissance is null)
        {
            DateNaissanceErreur = "La date de naissance est obligatoire.";
            return;
        }

        var date = DateNaissance.Value.Date;
        var aujourdHui = DateTimeOffset.Now.Date;
        DateNaissanceErreur = date > aujourdHui
            ? "La date de naissance ne peut pas être dans le futur."
            : date < aujourdHui.AddYears(-100)
                ? "Cette date de naissance semble incorrecte."
                : null;
    }

    private void ValiderLieuNaissance() =>
        LieuNaissanceErreur = LieuNaissance.Trim().Length > 100 ? "Le lieu de naissance ne doit pas dépasser 100 caractères." : null;

    private void ValiderEtablissementPrecedent() =>
        EtablissementPrecedentErreur = EtablissementPrecedent.Trim().Length > 150 ? "L'établissement précédent ne doit pas dépasser 150 caractères." : null;

    private void ValiderAdresse() =>
        AdresseErreur = Adresse.Trim().Length > Eleve.LongueurAdresseMax
            ? $"L'adresse ne doit pas dépasser {Eleve.LongueurAdresseMax} caractères." : null;

    public ModifierEleveViewModel(EleveLigne eleve, IEleveRepository serviceEleves, IServicePhotoEleve servicePhoto,
        IServiceMatricules? serviceMatricules = null)
    {
        _eleve = eleve;
        _serviceEleves = serviceEleves;
        _servicePhoto = servicePhoto;
        _serviceMatricules = serviceMatricules;
        _matriculeAvant = eleve.Matricule.Trim();
        Matricule = eleve.Matricule;

        Prenom = eleve.Prenom;
        Nom = eleve.NomFamille;
        DateNaissance = eleve.DateNaissance == default ? null : new DateTimeOffset(eleve.DateNaissance);
        SexeIndex = eleve.Sexe switch { "Féminin" => 0, "Masculin" => 1, _ => -1 };
        LieuNaissance = eleve.LieuNaissance ?? string.Empty;
        EtablissementPrecedent = eleve.EtablissementPrecedent ?? string.Empty;
        Adresse = eleve.Adresse ?? string.Empty;
        PhotoNomFichier = eleve.PhotoNomFichier;
        _ = ChargerPhotoAsync();
        _ = ChargerMatriculesAsync();
    }

    /// <summary>Le mode de numérotation et les matricules des autres élèves. En cas d'échec, le service revérifie à l'enregistrement.</summary>
    private async Task ChargerMatriculesAsync()
    {
        try
        {
            if (_serviceMatricules is not null)
                EstMatriculeAutomatique = (await _serviceMatricules.ObtenirEtatAsync(CancellationToken.None)).Automatique;
            foreach (var autre in await _serviceEleves.ObtenirElevesAsync(CancellationToken.None))
                if (autre.Id != _eleve.Id && !string.IsNullOrWhiteSpace(autre.NumeroMatricule))
                    _matriculesAutres[autre.NumeroMatricule.Trim()] = $"{autre.Prenom} {autre.Nom}";
            ValiderMatricule();
        }
        catch (Exception)
        {
            // Vérification de confort seulement : ServiceElevesLocal refuse de toute façon un doublon avant d'écrire.
        }
    }

    /// <summary>La photo de la base (RAPPORT.md §127.6, lot 5), sauf si une nouvelle a déjà été choisie entre-temps.</summary>
    private async Task ChargerPhotoAsync()
    {
        try
        {
            var photo = await _servicePhoto.ObtenirAsync(_eleve.Id, CancellationToken.None);
            if (_photoEnAttente is null) PhotoCheminApercu = photo;
        }
        catch (Exception)
        {
            // Aperçu seulement : sans photo lisible, l'avatar reste affiché.
        }
    }

    /// <summary>La nouvelle photo normalisée, enregistrée avec le reste de la fiche.</summary>
    private byte[]? _photoEnAttente;

    /// <summary>Appelé par le code-behind de la vue après que l'utilisateur a
    /// choisi un fichier — même séparation que ElevesNouveauViewModel.DefinirPhotoAsync
    /// (la dépendance de plateforme n'a rien à faire ici).</summary>
    public async Task DefinirPhotoAsync(string nomFichierOriginal, byte[] contenu)
    {
        PhotoErreur = null;
        try
        {
            using var flux = new MemoryStream(contenu);
            _photoEnAttente = await _servicePhoto.PreparerAsync(flux, nomFichierOriginal, CancellationToken.None);
            PhotoCheminApercu = ServicePhotoEleve.DataUri(_photoEnAttente);
        }
        catch (PhotoInvalideException ex)
        {
            PhotoErreur = ex.Message;
        }
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        ValiderMatricule();
        ValiderPrenom();
        ValiderNom();
        ValiderDateNaissance();
        ValiderLieuNaissance();
        ValiderEtablissementPrecedent();
        ValiderAdresse();

        if (MatriculeErreur is not null || PrenomErreur is not null || NomErreur is not null || DateNaissanceErreur is not null
            || LieuNaissanceErreur is not null || EtablissementPrecedentErreur is not null || AdresseErreur is not null)
        {
            return;
        }

        var sexe = SexeIndex switch
        {
            0 => "Féminin",
            1 => "Masculin",
            _ => null,
        };
        var nomComplet = $"{Prenom} {Nom}";

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceEleves.ModifierEleveAsync(
                _eleve.Id,
                new ModifierEleveApiRequest(
                    Prenom, Nom, DateNaissance!.Value.Date, sexe,
                    string.IsNullOrWhiteSpace(LieuNaissance) ? null : LieuNaissance,
                    string.IsNullOrWhiteSpace(EtablissementPrecedent) ? null : EtablissementPrecedent,
                    PhotoNomFichier,
                    string.IsNullOrWhiteSpace(Adresse) ? null : Adresse.Trim(),
                    ModifierMatricule: EstMatriculeManuel, NumeroMatricule: Matricule),
                CancellationToken.None);
            if (_photoEnAttente is { } photo)
            {
                await _servicePhoto.EnregistrerAsync(_eleve.Id, photo, CancellationToken.None);
                _photoEnAttente = null;
            }

            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or GenieSoft.Domain.Exceptions.DomainException)
        {
            // DomainException couvre notamment le refus de GardeDroits ("vous n'avez pas le droit de
            // modifier un élève") : avant ce correctif, elle n'était pas attrapée ici et remontait non
            // gérée jusqu'à AsyncRelayCommand, plantant toute l'application desktop (signalé 2026-10-24).
            MessageErreur = $"Impossible de modifier {nomComplet} : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = $"Impossible de modifier {nomComplet} : {TraducteurErreurs.VersMessageHumain(ex)}";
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
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>Scolarité mise en forme : classe actuelle, année, date d'inscription et parcours.</summary>
public sealed record ScolariteAffichage(string Classe, string Annee, string DateInscription, IReadOnlyList<ParcoursLigne> Parcours)
{
    public bool AUneClasse => Classe != "—";
}

/// <summary>
/// Alimente ElevesFicheView : la Fiche Élève (RAPPORT.md §105 audit, §106 implémentation).
///
/// Refonte du 2026-10-15 — ce qui était FICTIF est désormais lu en base, PAR ÉLÈVE : notes et moyenne (bulletin de la période), assiduité et absences, historique de scolarité, alertes, pièces
/// à fournir. Les valeurs écrites en dur (neuf notes identiques pour tous, « 98 % de présence », adresse « Quartier Boukoki », régime « Externe », quatre années de scolarité inventées, « Aucune
/// alerte » permanent) ont disparu. L'adresse est un vrai champ de l'élève ; le régime est abandonné (décision de l'utilisateur).
///
/// Principes : chaque section se charge, se vide ou échoue INDÉPENDAMMENT (<see cref="SectionFiche{T}"/>) — jamais de « Aucun tuteur » pour une panne ; aucun message technique (seuls des messages
/// écrits pour l'utilisateur) ; un message de succès pour chaque action ; l'identité est RELUE en base à l'ouverture et après chaque changement (la fiche restait figée sur l'ancienne identité
/// après « Modifier », et une seconde modification pouvait écraser la première) ; la CONSULTATION est ouverte à tout utilisateur connecté, seules les ACTIONS sont gardées par leur permission
/// (décision de l'utilisateur, 2026-10-15) ; en dessous d'une largeur, la mise en page se compacte (<see cref="EstCompact"/>, posé par le code-behind).
/// </summary>
public sealed partial class ElevesFicheViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IServiceFicheEleve _fiche;
    private readonly IEleveRepository _eleves;
    private readonly IServicePhotoEleve _photos;
    private readonly ITuteurRepository _tuteursRepository;
    private readonly IEleveTuteurRepository _liensTuteurs;
    private readonly IPresenceRepository _presencesRepository;
    private readonly ChangementStatutEleve _changementStatut;
    private readonly Func<DateTime> _aujourdHui;

    private EleveLigne? _eleve;
    private Guid? _classeId;

    // Données brutes gardées pour calculer les alertes sans relire la base. Remises à null AVANT chaque relecture : une lecture en échec ne laisse jamais d'anciennes données alimenter une alerte.
    private FinancesEleve? _financesBrutes;
    private IReadOnlyList<DocumentFiche>? _documentsBruts;
    private IReadOnlyList<TuteurFiche>? _tuteursBruts;

    // ---------- Identité ----------

    [ObservableProperty]
    public partial string NomAffiche { get; set; }

    [ObservableProperty]
    public partial string InitialesAffichees { get; set; }

    [ObservableProperty]
    public partial string MatriculeAffiche { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatutAffiche))]
    [NotifyPropertyChangedFor(nameof(PeutGererPieces))]
    [NotifyPropertyChangedFor(nameof(PeutChangerClasse))]
    public partial bool ActifAffiche { get; set; }

    /// <summary>La pièce dont on demande le retrait (confirmation sur la ligne même) ; null : aucune.</summary>
    [ObservableProperty]
    public partial PieceFicheLigne? PieceARetirer { get; set; }

    /// <summary>Le VRAI statut du dossier (« Actif », « Transféré »…) dès qu'il est lu ; « Actif » / « Inactif » avant.</summary>
    public string StatutAffiche => Statut.Donnees?.Libelle ?? (ActifAffiche ? "Actif" : "Inactif");

    [ObservableProperty]
    public partial string DateNaissanceAffichee { get; set; }

    [ObservableProperty]
    public partial string SexeAffiche { get; set; }

    [ObservableProperty]
    public partial string LieuNaissanceAffiche { get; set; }

    [ObservableProperty]
    public partial string EtablissementPrecedentAffiche { get; set; }

    [ObservableProperty]
    public partial string AdresseAffichee { get; set; }

    [ObservableProperty]
    public partial string? PhotoChemin { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<BreadcrumbItem> FilAriane { get; set; }

    /// <summary>Nom de la classe de l'inscription la plus récente, « — » tant qu'aucune n'est trouvée.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutChangerClasse))]
    public partial string ClasseAffichee { get; set; } = "—";

    // ---------- État global ----------

    /// <summary>Vrai pendant la lecture initiale de l'identité et des sections de la vue d'ensemble.</summary>
    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    /// <summary>Message quand la fiche elle-même ne peut pas s'afficher (aucun élève, dossier introuvable, session fermée, lecture impossible).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AErreurIdentite))]
    [NotifyPropertyChangedFor(nameof(FicheAffichable))]
    public partial string? ErreurIdentite { get; set; }

    public bool AErreurIdentite => ErreurIdentite is not null;

    public bool FicheAffichable => ErreurIdentite is null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstLarge))]
    public partial bool EstCompact { get; set; }

    public bool EstLarge => !EstCompact;

    /// <summary>Confirmation de la dernière action réussie (« Le dossier de X a été mis à jour. »), effacée à l'action suivante.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AConfirmation))]
    public partial string? MessageConfirmation { get; set; }

    /// <summary>Échec de la dernière action, en français, sans détail technique.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnEchec))]
    public partial string? MessageEchec { get; set; }

    public bool AConfirmation => MessageConfirmation is not null;

    public bool AUnEchec => MessageEchec is not null;

    // Chaque message part aussi en notification flottante (RAPPORT §203) ; les propriétés restent pour les tests.
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }
    partial void OnMessageEchecChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    [ObservableProperty]
    public partial int OngletIndex { get; set; }

    // ---------- Droits (les ACTIONS seulement : la consultation est ouverte à tous les rôles) ----------

    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.EleveModifier);
    public bool PeutChangerStatut { get; } = GardeDroits.Autorise(CodesPermission.EleveChangerStatut);
    public bool PeutAjouterTuteur { get; } = GardeDroits.Autorise(CodesPermission.TuteurCreer) && GardeDroits.Autorise(CodesPermission.EleveTuteurCreer);
    public bool PeutLierTuteur { get; } = GardeDroits.Autorise(CodesPermission.EleveTuteurCreer);
    public bool PeutEnregistrerPaiement { get; } = GardeDroits.Autorise(CodesPermission.PaiementCreer);
    public bool PeutAssignerFrais { get; } = GardeDroits.Autorise(CodesPermission.FraisParametrer);
    public bool PeutJustifier { get; } = GardeDroits.Autorise(CodesPermission.PresenceJustifier);
    public bool PeutMarquerPieces { get; } = GardeDroits.Autorise(CodesPermission.DocumentEleveCreer);

    /// <summary>Les boutons des pièces : il faut le droit, et un dossier actif (un dossier archivé se consulte seulement).</summary>
    public bool PeutGererPieces => PeutMarquerPieces && ActifAffiche;

    private readonly bool _droitChangerClasse = GardeDroits.Autorise(CodesPermission.InscriptionChangerClasse);

    /// <summary>« Changer de classe » (§223) : le droit, un dossier actif et une classe connue.</summary>
    public bool PeutChangerClasse => _droitChangerClasse && ActifAffiche && ClasseAffichee != "—";
    // Chaque section exige sa permission de consultation (RAPPORT.md §148) : le Comptable voit identité, scolarité, tuteurs et finances,
    // jamais les notes ni les présences ; l'enseignant ne voit ni finances, ni pièces, ni tuteurs (§146). Sans permission, la donnée n'est
    // d'ailleurs pas synchronisée sur le poste.
    public bool VoitNotes { get; } = GardeDroits.Autorise(CodesPermission.NoteConsulter);
    public bool VoitPresences { get; } = GardeDroits.Autorise(CodesPermission.PresenceConsulter);
    public bool VoitTuteurs { get; } = GardeDroits.Autorise(CodesPermission.TuteurConsulter);
    public bool VoitFinances { get; } = !SessionUtilisateur.EstEnseignant
        && GardeDroits.AutoriseUnDe(CodesPermission.PaiementConsulter, CodesPermission.EcheancierConsulter);
    public bool VoitDocuments { get; } = !SessionUtilisateur.EstEnseignant && GardeDroits.Autorise(CodesPermission.DocumentEleveConsulter);

    // ---------- Sections ----------

    public SectionFiche<IReadOnlyList<TuteurEleveLigne>> Tuteurs { get; }
    public SectionFiche<ScolariteAffichage> Scolarite { get; }
    public SectionFiche<FinancesAffichage> Finances { get; }
    public SectionFiche<PiecesAffichage> Documents { get; }
    public SectionFiche<StatutAffichage> Statut { get; }
    public SectionFiche<IReadOnlyList<AlerteFiche>> Alertes { get; }
    public SectionFiche<NotesAffichage> Notes { get; }
    public SectionFiche<PresencesAffichage> Presences { get; }

    /// <summary>Périodes proposées dans les onglets Notes et Présences (année de l'inscription la plus récente).</summary>
    public ObservableCollection<PeriodeOption> Periodes { get; } = [];

    [ObservableProperty]
    public partial PeriodeOption? PeriodeSelectionnee { get; set; }

    /// <summary>Lecture initiale (identité, puis sections de la vue d'ensemble) : les tests l'attendent ; l'écran la lance à la construction.</summary>
    public Task ChargementInitial { get; }

    /// <summary>Dernier chargement déclenché par un changement d'onglet ou de période (observable par les tests).</summary>
    public Task ChargementOnglet { get; private set; } = Task.CompletedTask;

    public ElevesFicheViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IServiceFicheEleve>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>(),
               ConteneurApplication.Fournisseur.GetRequiredService<ITuteurRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEleveTuteurRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IPresenceRepository>())
    {
    }

    public ElevesFicheViewModel(
        IServiceFicheEleve fiche, IEleveRepository eleves, IStatutEleveRepository statuts, IServicePhotoEleve photos,
        ITuteurRepository tuteurs, IEleveTuteurRepository liensTuteurs, IPresenceRepository presences, Func<DateTime>? aujourdHui = null)
    {
        _fiche = fiche;
        _eleves = eleves;
        _photos = photos;
        _tuteursRepository = tuteurs;
        _liensTuteurs = liensTuteurs;
        _presencesRepository = presences;
        _changementStatut = new ChangementStatutEleve(eleves, statuts, fiche);
        _aujourdHui = aujourdHui ?? (() => DateTime.Today);

        _eleve = ContexteFicheEleve.Prochain;
        ContexteFicheEleve.Prochain = null;
        _origine = ContexteFicheEleve.PrendreOrigine(_eleve?.Id);

        NomAffiche = _eleve?.Nom ?? "Élève";
        InitialesAffichees = _eleve?.Initiales ?? "?";
        MatriculeAffiche = string.IsNullOrEmpty(_eleve?.Matricule) ? "—" : _eleve.Matricule;
        ActifAffiche = _eleve?.Actif ?? true;
        DateNaissanceAffichee = "—";
        SexeAffiche = "—";
        LieuNaissanceAffiche = "—";
        EtablissementPrecedentAffiche = "—";
        AdresseAffichee = "—";
        FilAriane = ConstruireFilAriane();

        Tuteurs = new(
            async ct =>
            {
                _tuteursBruts = null;
                var brut = await _fiche.ObtenirTuteursAsync(IdEleve, ct);
                _tuteursBruts = brut;
                return brut.Select(PresentationFicheEleve.Tuteur).ToList();
            },
            () => "Aucun tuteur enregistré pour cet élève.",
            () => $"Les tuteurs de {NomAffiche} n'ont pas pu être chargés.",
            l => l.Count == 0);

        Scolarite = new(
            async ct =>
            {
                var s = await _fiche.ObtenirScolariteAsync(IdEleve, ct);
                _classeId = s.ClasseId;
                return new ScolariteAffichage(
                    s.ClasseNom ?? "—", s.AnneeLibelle ?? "—", s.DateInscription is { } d ? PresentationFicheEleve.DateLongue(d) : "—",
                    PresentationFicheEleve.Parcours(s.Parcours));
            },
            () => "Aucune inscription ni scolarité antérieure enregistrée pour cet élève.",
            () => $"Le parcours de {NomAffiche} n'a pas pu être chargé.",
            s => s.Parcours.Count == 0);

        Finances = new(
            async ct =>
            {
                _financesBrutes = null;
                var brutes = await _fiche.ObtenirFinancesAsync(IdEleve, ct);
                _financesBrutes = brutes;
                var affichage = PresentationFicheEleve.Finances(brutes, _aujourdHui());
                try
                {
                    // Travail 4d : le bandeau « à appliquer » et les frais facultatifs disponibles, par le moteur de la facturation.
                    var (manquants, total) = await ServiceFrais.ObligatoiresManquantsAsync(IdEleve, ct);
                    var disponibles = await ServiceFrais.DisponiblesAsync(IdEleve, ct);
                    affichage = affichage with
                    {
                        AAppliquer = manquants == 0 ? "" : $"{manquants} frais {(manquants > 1 ? "obligatoires ne sont" : "obligatoire n'est")} pas encore {(manquants > 1 ? "appliqués" : "appliqué")} : {PresentationFicheEleve.FormaterFcfa(total)} FCFA.",
                        Disponibles = disponibles.Select(d => new FraisDisponibleLigne(d.TypeFraisId, d.Nom, $"{PresentationFicheEleve.FormaterFcfa(d.Montant)} FCFA")).ToList(),
                    };
                }
                catch (Exception)
                {
                    // Le bandeau et la liste sont une aide : la situation financière s'affiche quand même.
                }

                return affichage;
            },
            () => "Aucun frais n'est assigné à cet élève.",
            () => $"La situation financière de {NomAffiche} n'a pas pu être chargée.",
            f => f.Lignes.Count == 0 && f.Paiements.Count == 0);

        Documents = new(
            async ct =>
            {
                _documentsBruts = null;
                var brutes = await _fiche.ObtenirDocumentsAsync(IdEleve, ct);
                _documentsBruts = brutes;
                return PresentationFicheEleve.Pieces(brutes);
            },
            () => "Aucun type de document n'est configuré pour l'établissement.",
            () => $"Les pièces du dossier de {NomAffiche} n'ont pas pu être chargées.",
            d => d.Pieces.Count == 0);

        Statut = new(
            async ct =>
            {
                var statut = await _fiche.ObtenirStatutAsync(IdEleve, ct);
                ActifAffiche = statut.EstActif;
                var affichage = PresentationFicheEleve.Statut(statut);
                OnPropertyChanged(nameof(StatutAffiche));
                return affichage;
            },
            () => "Le statut du dossier n'est pas disponible.",
            () => $"Le statut du dossier de {NomAffiche} n'a pas pu être chargé.");

        Alertes = new(
            async ct =>
            {
                var signaux = await _fiche.ObtenirSignauxAsync(IdEleve, ct);
                return PresentationFicheEleve.Alertes(_financesBrutes, _documentsBruts, _tuteursBruts, signaux, ActifAffiche, _aujourdHui());
            },
            () => "Aucune alerte : tout est en ordre pour cet élève.",
            () => $"Les alertes de {NomAffiche} n'ont pas pu être calculées.",
            a => a.Count == 0);

        Notes = new(
            async ct =>
            {
                if (PeriodeSelectionnee is not { } periode)
                {
                    return PresentationFicheEleve.Notes(new NotesEleve(null, []));
                }

                return PresentationFicheEleve.Notes(await _fiche.ObtenirNotesAsync(IdEleve, periode.Id, ct));
            },
            () => Periodes.Count == 0
                ? "Aucune période de notation n'est configurée pour l'année de cet élève."
                : $"Aucune note enregistrée pour {PeriodeSelectionnee?.Nom ?? "cette période"}.",
            () => $"Les notes de {NomAffiche} n'ont pas pu être chargées.",
            n => !n.ABulletin && n.NotesSaisies.Count == 0);

        Presences = new(
            async ct =>
            {
                var periode = PeriodeSelectionnee is { } p ? new PeriodeFiche(p.Id, p.Nom, p.Debut, p.Fin, p.EnCours) : null;
                return PresentationFicheEleve.Presences(await _fiche.ObtenirPresencesAsync(IdEleve, periode, ct));
            },
            () => PeriodeSelectionnee is { } p ? $"Aucune présence enregistrée pour {p.Nom}." : "Aucune présence enregistrée pour cet élève.",
            () => $"Les présences de {NomAffiche} n'ont pas pu être chargées.",
            p => !p.AUnTaux && !p.ADesEvenements);

        ChargementInitial = ChargerAsync();
    }

    private Guid IdEleve => _eleve?.Id ?? Guid.Empty;

    private IReadOnlyList<BreadcrumbItem> ConstruireFilAriane() => [new(_origine?.Libelle ?? "Élèves", false), new(NomAffiche, true)];

    /// <summary>Écran d'où la fiche a été ouverte (Présences…) ; null = liste des élèves. Gardée pendant un détour par le certificat,
    /// la carte scolaire, les portails, le reçu ou le bulletin (<see cref="ContexteFicheEleve.ConserverOrigine"/>).</summary>
    private readonly OrigineNavigation? _origine;

    public string LibelleRetour => _origine?.LibelleRetour ?? "Retour à la liste des élèves";

    /// <summary>Avant d'ouvrir un écran qui reviendra ensuite à cette fiche : met l'origine de côté pour la fiche rouverte.</summary>
    private void ConserverOrigine()
    {
        if (_eleve is not null) ContexteFicheEleve.ConserverOrigine(_eleve.Id, _origine);
    }

    private void RevenirALOrigine()
    {
        _origine?.PreparerRetour?.Invoke();
        NavigationDemandee?.Invoke(this, _origine?.Route ?? "eleves");
    }

    // ====================================================================================================
    // Chargement
    // ====================================================================================================

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurIdentite = null;

        try
        {
            if (_eleve is null)
            {
                ErreurIdentite = "Aucun élève n'est sélectionné. Ouvrez une fiche depuis la liste des élèves.";
                return;
            }

            if (!SessionUtilisateur.EstConnecte)
            {
                ErreurIdentite = "Votre session n'est plus ouverte. Reconnectez-vous pour consulter ce dossier.";
                return;
            }

            if (!await RelireIdentiteAsync())
            {
                return;
            }

            await ChargerPeriodesAsync();

            // Chaque section attrape ses propres erreurs : aucune n'empêche les autres.
            await Task.WhenAll(VoitTuteurs ? Tuteurs.ChargerAsync() : Task.CompletedTask, Scolarite.ChargerAsync(), VoitFinances ? Finances.ChargerAsync() : Task.CompletedTask, VoitDocuments ? Documents.ChargerAsync() : Task.CompletedTask, Statut.ChargerAsync());
            AppliquerClasse();
            await Alertes.ChargerAsync();
            await ChargerOngletCourantAsync();
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <summary>Relit l'identité en base et remplace <c>_eleve</c> (défaut B7 du §105 : la fiche restait figée). Faux (avec <see cref="ErreurIdentite"/>) si le dossier ne peut pas s'afficher.</summary>
    private async Task<bool> RelireIdentiteAsync()
    {
        EleveApiDto? dto;
        try
        {
            dto = await _fiche.ObtenirEleveAsync(IdEleve, CancellationToken.None);
        }
        catch (Exception)
        {
            ErreurIdentite = $"Le dossier de {NomAffiche} n'a pas pu être lu. Réessayez dans un instant ; vos données restent en sécurité sur ce poste.";
            return false;
        }

        if (dto is null)
        {
            ErreurIdentite = "Ce dossier est introuvable. Il a peut-être été supprimé, ou il n'est pas encore arrivé sur ce poste : lancez une synchronisation.";
            return false;
        }

        _eleve = new EleveLigne(
            dto.Id, dto.Prenom, dto.Nom, dto.NumeroMatricule, dto.Actif, dto.DateNaissance ?? default, dto.Sexe,
            dto.LieuNaissance, dto.EtablissementPrecedent, dto.PhotoNomFichier, dto.Adresse);
        AppliquerIdentite(_eleve);
        return true;
    }

    private void AppliquerIdentite(EleveLigne e)
    {
        NomAffiche = e.Nom;
        InitialesAffichees = e.Initiales;
        MatriculeAffiche = e.SansMatricule ? "—" : e.Matricule;
        ActifAffiche = e.Actif;
        DateNaissanceAffichee = PresentationFicheEleve.DateNaissanceAvecAge(e.DateNaissance, _aujourdHui());
        SexeAffiche = string.IsNullOrWhiteSpace(e.Sexe) ? "—" : e.Sexe!;
        LieuNaissanceAffiche = string.IsNullOrWhiteSpace(e.LieuNaissance) ? "—" : e.LieuNaissance!;
        EtablissementPrecedentAffiche = string.IsNullOrWhiteSpace(e.EtablissementPrecedent) ? "—" : e.EtablissementPrecedent!;
        AdresseAffichee = string.IsNullOrWhiteSpace(e.Adresse) ? "—" : e.Adresse!;
        _ = ChargerPhotoAsync(e.Id);
        FilAriane = ConstruireFilAriane();
    }

    /// <summary>La photo de la base (RAPPORT.md §127.6, lot 5) ; sans photo lisible, les initiales restent affichées.</summary>
    private async Task ChargerPhotoAsync(Guid eleveId)
    {
        try
        {
            PhotoChemin = await _photos.ObtenirAsync(eleveId, CancellationToken.None);
        }
        catch (Exception)
        {
            PhotoChemin = null;
        }
    }

    private async Task ChargerPeriodesAsync()
    {
        try
        {
            var periodes = await _fiche.ObtenirPeriodesAsync(IdEleve, CancellationToken.None);
            Periodes.Clear();
            foreach (var p in periodes)
            {
                Periodes.Add(new PeriodeOption(p.Id, p.Nom, p.Debut, p.Fin, p.EnCours));
            }

            var aujourdHui = _aujourdHui().Date;
            PeriodeSelectionnee = Periodes.FirstOrDefault(p => p.EnCours)
                ?? Periodes.LastOrDefault(p => p.Debut.Date <= aujourdHui)
                ?? Periodes.LastOrDefault();
        }
        catch (Exception)
        {
            // Sans périodes, Présences affiche toutes les dates et Notes dit qu'aucune période n'est configurée : la fiche reste utilisable.
            Periodes.Clear();
            PeriodeSelectionnee = null;
        }
    }

    partial void OnOngletIndexChanged(int value) => ChargementOnglet = ChargerOngletCourantAsync();

    partial void OnPeriodeSelectionneeChanged(PeriodeOption? value)
    {
        Notes.Invalider();
        Presences.Invalider();
        ChargementOnglet = ChargerOngletCourantAsync();
    }

    /// <summary>Notes et Présences ne se lisent qu'à la première ouverture de leur onglet (et après un changement de période).</summary>
    private async Task ChargerOngletCourantAsync()
    {
        if (_eleve is null || ErreurIdentite is not null)
        {
            return;
        }

        switch (OngletIndex)
        {
            case OngletsFiche.Notes when VoitNotes:
                await Notes.AssurerChargementAsync();
                VoirBulletinCommand.NotifyCanExecuteChanged();
                break;
            case OngletsFiche.Presences when VoitPresences:
                await Presences.AssurerChargementAsync();
                break;
        }
    }

    // ====================================================================================================
    // Navigation et petites actions
    // ====================================================================================================

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Le code-behind y copie le texte dans le presse-papiers (la plateforme n'a rien à faire dans le ViewModel), puis rappelle <see cref="SignalerResultatCopie"/>.</summary>
    public event EventHandler<string>? CopieDemandee;

    /// <summary>Ramène à l'écran d'où la fiche a été ouverte (avant le 2026-10-27 : toujours la liste des élèves).</summary>
    [RelayCommand]
    private void Retour() => RevenirALOrigine();

    /// <summary>Clic sur « Élèves » du fil d'Ariane (jusqu'ici aucun abonnement : le lien était mort).</summary>
    public void SurMaillonFilAriane(BreadcrumbItem maillon)
    {
        if (!maillon.EstCourant)
        {
            RevenirALOrigine();
        }
    }

    [RelayCommand]
    private void AllerAOnglet(int? index)
    {
        if (index is { } i)
        {
            OngletIndex = i;
        }
    }

    [RelayCommand]
    private void FermerMessages()
    {
        MessageConfirmation = null;
        MessageEchec = null;
    }

    [RelayCommand]
    private void CopierNumero(string? texte)
    {
        if (!string.IsNullOrWhiteSpace(texte))
        {
            CopieDemandee?.Invoke(this, texte!);
        }
    }

    public void SignalerResultatCopie(bool reussi, string numero)
    {
        if (reussi)
        {
            Confirmer("Numéro copié dans le presse-papiers.");
        }
        else
        {
            Echouer($"Le numéro n'a pas pu être copié. Sélectionnez-le à la main : {numero}.");
        }
    }

    private void Confirmer(string message)
    {
        MessageEchec = null;
        MessageConfirmation = message;
    }

    private void Echouer(string message)
    {
        MessageConfirmation = null;
        MessageEchec = message;
    }

    [RelayCommand]
    private void VoirCarteScolaire()
    {
        if (_eleve is null) return;
        ContexteDocumentEleve.Prochain = _eleve;
        ConserverOrigine();
        NavigationDemandee?.Invoke(this, "eleves-carte-scolaire");
    }

    [RelayCommand]
    private void VoirCertificat()
    {
        if (_eleve is null) return;
        ContexteDocumentEleve.Prochain = _eleve;
        ConserverOrigine();
        NavigationDemandee?.Invoke(this, "eleves-certificat");
    }

    /// <summary>L'emploi du temps d'un élève EST celui de sa classe (classe de l'inscription la plus récente).</summary>
    [RelayCommand(CanExecute = nameof(PeutVoirEmploiDuTemps))]
    private void VoirEmploiDuTemps()
    {
        if (_classeId is not { } classeId) return;
        ContexteEmploiDuTempsClasse.Prochain = (classeId, ClasseAffichee);
        NavigationDemandee?.Invoke(this, "classes-emploi-du-temps");
    }

    private bool PeutVoirEmploiDuTemps() => _classeId is not null;

    [RelayCommand]
    private void VoirPortailEleve()
    {
        if (_eleve is null) return;
        ContextePortailEleve.Prochain = _eleve;
        ConserverOrigine();
        NavigationDemandee?.Invoke(this, "eleves-portail-eleve");
    }

    [RelayCommand]
    private void VoirPortailParent()
    {
        if (_eleve is null) return;
        ContextePortailEleve.Prochain = _eleve;
        ConserverOrigine();
        NavigationDemandee?.Invoke(this, "eleves-portail-parent");
    }

    [RelayCommand]
    private void VoirRecu(Guid? recuId)
    {
        if (recuId is not { } id) return;
        var eleve = _eleve;
        ConserverOrigine();
        ContexteRecu.Ouvrir(id, new OrigineNavigation("eleves-fiche", "Fiche élève", () => ContexteFicheEleve.Prochain = eleve));
        NavigationDemandee?.Invoke(this, "recu");
    }

    [RelayCommand(CanExecute = nameof(PeutVoirBulletin))]
    private void VoirBulletin()
    {
        if (Notes.Donnees?.BulletinId is not { } bulletinId || _eleve is null) return;
        var eleve = _eleve;
        ContexteBulletin.Ouvrir((bulletinId, eleve.Id),
            new OrigineBulletin("eleves-fiche", "Fiche élève", () => ContexteFicheEleve.Prochain = eleve));
        ConserverOrigine();
        NavigationDemandee?.Invoke(this, "bulletin");
    }

    private bool PeutVoirBulletin() => Notes.Donnees?.BulletinId is not null;

    // ====================================================================================================
    // Modifier, statut, tuteurs
    // ====================================================================================================

    [RelayCommand]
    private async Task ModifierAsync()
    {
        if (_eleve is null) return;
        if (!PeutModifier)
        {
            Echouer(GardeDroits.MessageRefus("modifier un élève"));
            return;
        }

        var vm = new ModifierEleveViewModel(_eleve, _eleves, _photos, ConteneurApplication.Facultatif<IServiceMatricules>());
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre != true)
        {
            return;
        }

        // Relecture en base : l'identité affichée, le fil d'Ariane, la carte scolaire et les portails suivent la modification.
        await ApresChangementAsync(vm.MessageSucces);
    }

    /// <summary>« Archiver » / « Réactiver » : un seul vocabulaire, une seule implémentation partagée avec le volet de la liste (<see cref="ChangementStatutEleve"/>).</summary>
    [RelayCommand]
    private async Task BasculerActifAsync()
    {
        if (_eleve is null) return;

        var resultat = ActifAffiche ? await _changementStatut.ArchiverAsync(_eleve) : await _changementStatut.ReactiverAsync(_eleve);
        switch (resultat.Issue)
        {
            case IssueChangementStatut.Reussi:
                await ApresChangementAsync(resultat.Message!);
                break;
            case IssueChangementStatut.Echec:
                Echouer(resultat.Message!);
                break;
        }
    }

    /// <summary>Remplaçable par les tests, comme <see cref="ServiceFrais"/>.</summary>
    public IServiceChangementClasse ServiceChangementClasse { get; set; } = new ServiceChangementClasseLocal();

    /// <summary>§223 : la même inscription change de classe ; la fiche relit la scolarité, les alertes et les frais (le niveau peut changer).</summary>
    [RelayCommand]
    private async Task ChangerClasseAsync()
    {
        if (_eleve is null) return;
        if (!_droitChangerClasse)
        {
            Echouer(GardeDroits.MessageRefus("changer un élève de classe"));
            return;
        }

        var vm = new ChangerClasseViewModel(_eleve.Id, NomAffiche, ClasseAffichee, ServiceChangementClasse);
        if (await ServiceModal.Instance.OuvrirAsync(vm) != true)
        {
            return;
        }

        await ApresChangementAsync(vm.MessageSucces);
        if (VoitFinances)
        {
            await Finances.ChargerAsync();
        }
    }

    /// <summary>La classe se lit même quand le parcours est vide (état « vide » de la section) : seule une lecture en ÉCHEC la laisse à « — ».</summary>
    private void AppliquerClasse()
    {
        ClasseAffichee = Scolarite.Donnees?.Classe ?? "—";
        VoirEmploiDuTempsCommand.NotifyCanExecuteChanged();
    }

    private async Task ApresChangementAsync(string messageSucces)
    {
        Confirmer(messageSucces);
        if (await RelireIdentiteAsync())
        {
            await Task.WhenAll(Statut.ChargerAsync(), Scolarite.ChargerAsync());
            AppliquerClasse();
            await Alertes.ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task AjouterTuteurAsync()
    {
        if (_eleve is null) return;
        if (!PeutAjouterTuteur)
        {
            Echouer(GardeDroits.MessageRefus("ajouter un tuteur"));
            return;
        }

        var vm = new AjouterTuteurViewModel(_eleve.Id, _tuteursRepository, _liensTuteurs);
        if (await ServiceModal.Instance.OuvrirAsync(vm) == true)
        {
            await RechargerTuteursEtAlertesAsync($"Le tuteur a été ajouté au dossier de {NomAffiche}.");
        }
    }

    /// <summary>« Lier un tuteur existant » : un frère ou une sœur partage le tuteur déjà enregistré au lieu de créer un doublon.</summary>
    [RelayCommand]
    private async Task LierTuteurAsync()
    {
        if (_eleve is null) return;
        if (!PeutLierTuteur)
        {
            Echouer(GardeDroits.MessageRefus("lier un tuteur à un élève"));
            return;
        }

        var vm = new LierTuteurEleveViewModel(_eleve.Id, NomAffiche, _fiche, _liensTuteurs);
        if (await ServiceModal.Instance.OuvrirAsync(vm) == true)
        {
            await RechargerTuteursEtAlertesAsync($"{vm.TuteurLie} est maintenant tuteur de {NomAffiche}.");
        }
    }

    private async Task RechargerTuteursEtAlertesAsync(string message)
    {
        Confirmer(message);
        await Tuteurs.ChargerAsync();
        await Alertes.ChargerAsync();
    }

    // ====================================================================================================
    // Finances : modales existantes, élève verrouillé
    // ====================================================================================================

    [RelayCommand]
    private async Task EnregistrerPaiementAsync()
    {
        if (_eleve is null) return;
        if (!PeutEnregistrerPaiement)
        {
            Echouer(GardeDroits.MessageRefus("enregistrer un paiement"));
            return;
        }

        try
        {
            var modale = await ModalesFinancesEleve.CreerPaiementAsync(_eleve.Id, _fiche);
            if (await ServiceModal.Instance.OuvrirAsync(modale) == true)
            {
                Confirmer(modale.MessageSucces ?? $"Le paiement a été enregistré dans le dossier de {NomAffiche}.");
                await Finances.ChargerAsync();
                await Alertes.ChargerAsync();
            }
        }
        catch (Exception)
        {
            Echouer($"L'enregistrement d'un paiement n'a pas pu être préparé pour {NomAffiche}. Réessayez.");
        }
    }

    [RelayCommand]
    private async Task AssignerFraisAsync()
    {
        if (_eleve is null) return;
        if (!PeutAssignerFrais)
        {
            Echouer(GardeDroits.RefusParametrageFrais);
            return;
        }

        try
        {
            var modale = new AjouterFraisFacultatifViewModel(new ServiceFraisFacultatifsLocal(), [_eleve.Id], NomAffiche);
            await modale.ChargerAsync();
            if (await ServiceModal.Instance.OuvrirAsync(modale) == true)
            {
                Confirmer(modale.Resultat ?? $"Le frais a été ajouté à {NomAffiche}.");
                await Finances.ChargerAsync();
                await Alertes.ChargerAsync();
            }
        }
        catch (Exception)
        {
            Echouer($"L'ajout d'un frais n'a pas pu être préparé pour {NomAffiche}. Réessayez.");
        }
    }

    // ====================================================================================================
    // Présences
    // ====================================================================================================

    [RelayCommand]
    private async Task JustifierAbsenceAsync(EvenementPresenceLigne? evenement)
    {
        if (evenement is null || !evenement.PeutEtreJustifie) return;
        if (!PeutJustifier)
        {
            Echouer(GardeDroits.MessageRefus("justifier une absence"));
            return;
        }

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            $"Justifier {(evenement.EstAbsence ? "cette absence" : "ce retard")} ?",
            $"{(evenement.EstAbsence ? "L'absence" : "Le retard")} du {evenement.Date} de {NomAffiche} sera marqué comme justifié.",
            ct => _presencesRepository.JustifierAsync(evenement.Id, new JustifierPresenceApiRequest(StatutJustificationApi.Justifiee), ct),
            texteConfirmer: "Justifier");
        if (!confirme)
        {
            return;
        }

        Confirmer($"{(evenement.EstAbsence ? "L'absence" : "Le retard")} du {evenement.Date} a été justifié.");
        await Presences.ChargerAsync();
        await Alertes.ChargerAsync();
    }

    // ====================================================================================================
    // Finances, Travail 4c-4d : actions sur une ligne de frais, confirmées sur place avec un motif.
    // ====================================================================================================

    public IServiceFraisEleve ServiceFrais { get; set; } = new ServiceFraisEleveLocal();

    public bool PeutReduireFrais { get; } = GardeDroits.Autorise(CodesPermission.FraisReduire);

    public bool PeutAnnulerFrais { get; } = GardeDroits.Autorise(CodesPermission.FraisAnnuler);

    public bool PeutRembourser { get; } = GardeDroits.Autorise(CodesPermission.FraisRembourser);

    /// <summary>Le menu « … » d'une ligne n'apparaît que si l'on peut y faire quelque chose (§5.5 : caché, pas grisé).</summary>
    public bool PeutAgirSurFrais => PeutReduireFrais || PeutAnnulerFrais;

    /// <summary>Le geste en cours de confirmation : « reduire », « annuler », « exonerer », « retablir » ou « rembourser » ; null sinon.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActionFraisOuverte), nameof(ActionFraisTitre), nameof(ActionFraisAvecMontant), nameof(ActionFraisEffet))]
    public partial string? ActionFrais { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActionFraisTitre), nameof(ActionFraisEffet))]
    public partial LigneFraisFiche? LigneAction { get; set; }

    [ObservableProperty]
    public partial string MotifAction { get; set; } = "";

    [ObservableProperty]
    public partial string MontantAction { get; set; } = "";

    [ObservableProperty]
    public partial bool ReductionEnPourcentage { get; set; }

    public bool ActionFraisOuverte => ActionFrais is not null;

    public bool ActionFraisAvecMontant => ActionFrais is "reduire" or "rembourser";

    public string ActionFraisTitre => ActionFrais switch
    {
        "reduire" => $"Accorder une réduction sur {LigneAction?.Frais}",
        "annuler" => $"Annuler {LigneAction?.Frais} · {LigneAction?.Periode}",
        "exonerer" => $"Exonérer l'élève de {LigneAction?.Frais} · {LigneAction?.Periode}",
        "retablir" => $"Rétablir {LigneAction?.Frais} · {LigneAction?.Periode}",
        "rembourser" => "Rembourser le crédit",
        _ => "",
    };

    /// <summary>L'effet annoncé avant de confirmer (§5.5).</summary>
    public string ActionFraisEffet => ActionFrais switch
    {
        "annuler" or "exonerer" when LigneAction is { } l && l.Paye != "0 FCFA" => $"{l.Paye} déjà payés deviendront du crédit.",
        "annuler" or "exonerer" => "Le frais ne sera plus dû. Il reste visible, barré, dans la liste.",
        "retablir" => "Le frais redevient dû ; ce qui avait été payé dessus compte de nouveau.",
        "rembourser" => $"Crédit disponible : {Finances.Donnees?.MontantCredit} FCFA. Une connexion internet est nécessaire.",
        _ => "",
    };

    [RelayCommand]
    private void OuvrirActionFrais(object? parametre)
    {
        // Le paramètre vient du menu de la ligne : « geste|identifiant ».
        if (parametre is not string texte || texte.Split('|') is not [var geste, var id]) return;
        LigneAction = Finances.Donnees?.Lignes.FirstOrDefault(l => l.EcheancierId.ToString() == id);
        if (geste != "rembourser" && LigneAction is null) return;
        MotifAction = "";
        MontantAction = geste == "rembourser" ? Finances.Donnees?.MontantCredit.Replace("\u202f", "").Replace(" ", "") ?? "" : "";
        ReductionEnPourcentage = false;
        ActionFrais = geste;
    }

    [RelayCommand]
    private void OuvrirRemboursement() => OuvrirActionFrais("rembourser|");

    [RelayCommand]
    private void FermerActionFrais() => ActionFrais = null;

    [RelayCommand]
    private async Task ConfirmerActionFraisAsync()
    {
        if (ActionFrais is not { } geste) return;
        if (string.IsNullOrWhiteSpace(MotifAction))
        {
            Echouer("Indiquez le motif : il sera conservé dans l'historique.");
            return;
        }

        decimal? montant = null;
        if (ActionFraisAvecMontant)
        {
            if (!decimal.TryParse(MontantAction.Replace(" ", "").Replace("\u202f", ""), System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.GetCultureInfo("fr-FR"), out var m) || m <= 0)
            {
                Echouer(ReductionEnPourcentage ? "Indiquez un pourcentage entre 1 et 100." : "Indiquez un montant en FCFA, sans centimes.");
                return;
            }

            montant = m;
        }

        var ligne = LigneAction;
        try
        {
            var ct = CancellationToken.None;
            string message;
            switch (geste)
            {
                case "reduire":
                    await ServiceFrais.ReduireAsync(ligne!.EcheancierId, ReductionEnPourcentage ? null : montant, ReductionEnPourcentage ? montant : null, MotifAction, ct);
                    message = ReductionEnPourcentage
                        ? $"Réduction de {montant} % accordée sur {ligne.Frais}."
                        : $"Réduction de {PresentationFicheEleve.FormaterFcfa(montant!.Value)} FCFA accordée sur {ligne.Frais}.";
                    break;
                case "annuler" or "exonerer":
                    await ServiceFrais.ChangerEtatAsync(ligne!.EcheancierId, geste == "annuler" ? EtatEcheancier.Annule : EtatEcheancier.Exonere, MotifAction, ct);
                    message = (geste == "annuler" ? "Frais annulé." : "Élève exonéré de ce frais.")
                              + (ligne.Paye != "0 FCFA" ? $" {ligne.Paye} sont disponibles en crédit." : "");
                    break;
                case "retablir":
                    await ServiceFrais.ChangerEtatAsync(ligne!.EcheancierId, EtatEcheancier.Actif, MotifAction, ct);
                    message = $"{ligne.Frais} est rétabli : il est de nouveau dû.";
                    break;
                default:
                    await ServiceFrais.RembourserAsync(IdEleve, montant!.Value, MotifAction, ct);
                    message = $"{PresentationFicheEleve.FormaterFcfa(montant.Value)} FCFA remboursés. Le crédit sera à jour après la synchronisation.";
                    break;
            }

            ActionFrais = null;
            Confirmer(message);
            await Finances.ChargerAsync();
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            Echouer(ex.Message);
        }
        catch (Exception)
        {
            Echouer("L'action n'a pas pu être enregistrée. Rien n'a été modifié.");
        }
    }

    [RelayCommand]
    private async Task AppliquerObligatoiresAsync()
    {
        try
        {
            var n = await ServiceFrais.AppliquerObligatoiresAsync(IdEleve, CancellationToken.None);
            Confirmer(n == 0 ? "Ces frais étaient déjà appliqués." : $"{n} frais {(n > 1 ? "obligatoires appliqués" : "obligatoire appliqué")} à {NomAffiche}.");
            await Finances.ChargerAsync();
        }
        catch (Exception ex)
        {
            Echouer(ex is DomainException ? ex.Message : "Les frais n'ont pas pu être appliqués. Rien n'a été modifié.");
        }
    }

    [RelayCommand]
    private async Task AjouterFraisDisponibleAsync(FraisDisponibleLigne? frais)
    {
        if (frais is null) return;
        try
        {
            var fait = await new ServiceFraisFacultatifsLocal().AppliquerAsync(frais.TypeFraisId, [IdEleve], null, CancellationToken.None);
            if (fait.Factures == 0) Echouer("Ce frais est déjà appliqué à l'élève.");
            else Confirmer($"{frais.Nom} ajouté à {NomAffiche} : {PresentationFicheEleve.FormaterFcfa(fait.Total)} FCFA.");
            await Finances.ChargerAsync();
        }
        catch (Exception ex)
        {
            Echouer(ex is DomainException ? ex.Message : "Le frais n'a pas pu être ajouté. Rien n'a été facturé.");
        }
    }

    // ====================================================================================================
    // Pièces du dossier (RAPPORT.md §159)
    // ====================================================================================================

    /// <summary>Le papier a été vu au guichet : un clic, sans confirmation (geste fréquent, et réversible).</summary>
    [RelayCommand]
    private Task MarquerPieceFournieAsync(PieceFicheLigne? piece) => DefinirPieceAsync(piece, fournie: true);

    /// <summary>Premier temps du retrait : la ligne demande confirmation sur place.</summary>
    [RelayCommand]
    private void DemanderRetraitPiece(PieceFicheLigne? piece) => PieceARetirer = piece is { Fourni: true } ? piece : null;

    [RelayCommand]
    private void AbandonnerRetraitPiece() => PieceARetirer = null;

    [RelayCommand]
    private async Task ConfirmerRetraitPieceAsync()
    {
        var piece = PieceARetirer;
        PieceARetirer = null;
        await DefinirPieceAsync(piece, fournie: false);
    }

    private async Task DefinirPieceAsync(PieceFicheLigne? piece, bool fournie)
    {
        if (piece is null || piece.Fourni == fournie) return;
        if (!PeutGererPieces)
        {
            Echouer(PeutMarquerPieces
                ? "Ce dossier n'est plus actif : ses pièces se consultent seulement."
                : GardeDroits.MessageRefus("enregistrer une pièce du dossier"));
            return;
        }

        try
        {
            await _fiche.DefinirPieceFournieAsync(IdEleve, piece.TypeDocumentId, fournie, CancellationToken.None);
        }
        catch (DomainException ex)
        {
            Echouer(ex.Message);
            return;
        }
        catch (Exception)
        {
            Echouer($"« {piece.Nom} » n'a pas pu être enregistrée. Réessayez.");
            return;
        }

        Confirmer(fournie ? $"« {piece.Nom} » est marquée fournie." : $"« {piece.Nom} » n'est plus marquée fournie.");
        await Documents.ChargerAsync();
        await Alertes.ChargerAsync();
    }
}

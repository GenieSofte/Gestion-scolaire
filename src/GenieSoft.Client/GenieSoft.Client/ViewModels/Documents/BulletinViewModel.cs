using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente BulletinView : le bulletin de notes réel d'un élève.
///
/// Réécrit intégralement le 2026-09-20 (recommandation UX/UI validée) — la
/// première transcription affichait "Aminata Souleymane" figée, mêmes 9
/// notes quel que soit l'élève. L'identité vient de ContexteBulletin.Prochain
/// (posé par NotesViewModel.VoirBulletinsClasseAsync, "Voir" du tableau
/// "Génération par classe") ; toutes les données affichées viennent de
/// GET /api/bulletins?eleveId=.
///
/// "Imprimer" est retiré : aucune capacité PDF/impression réelle n'existe
/// dans ce projet (même raisonnement déjà appliqué à Emploi du temps/
/// Enseignants/Matières). "Retour à la fiche" navigue vers la liste des
/// élèves (pas la fiche précise : ContexteFicheEleve attend un EleveLigne
/// complet que cet écran n'a aucune raison de reconstruire).
///
/// "Date de naissance" de la maquette d'origine est retirée : EleveApiDto
/// ne l'expose pas (même collapse honnête que la Fiche élève). La ligne de
/// remarque et son auteur ("Professeure principale") ne sont affichés que
/// si SyntheseBulletin.CommentaireDirection est réellement renseigné (donc
/// après publication) — inventer un texte ou un nom serait mentir à
/// l'écran, même politique que partout ailleurs dans ce chantier.
/// </summary>
public sealed partial class BulletinViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IBulletinRepository _serviceBulletins;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IPeriodeNotationRepository _servicePeriodes;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IGabaritBulletinRepository _serviceGabaritsBulletin;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly (Guid BulletinId, Guid EleveId)? _cible;

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Bulletin", true),
    ];

    [ObservableProperty]
    public partial string EyebrowAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NomEleveAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MatriculeAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ClasseAffichee { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TitrePeriodeAffiche { get; set; } = string.Empty;

    public ObservableCollection<MatiereNoteLigne> Lignes { get; } = [];

    [ObservableProperty]
    public partial string TotalCoefficientAffiche { get; set; } = "—";

    [ObservableProperty]
    public partial string TotalPointsAffiche { get; set; } = "—";

    [ObservableProperty]
    public partial string MoyenneGeneraleAffichee { get; set; } = "—";

    [ObservableProperty]
    public partial string RangAffiche { get; set; } = "—";

    [ObservableProperty]
    public partial string? MentionAffichee { get; set; }

    [ObservableProperty]
    public partial string? RemarqueAffichee { get; set; }

    [ObservableProperty]
    public partial bool EstPublie { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursPublication { get; set; }

    /// <summary>Lettre d'en-tête réelle de l'établissement (Point 2 de l'audit) — remplace le
    /// placeholder fixe "Complexe Scolaire Le Sahel" qui s'affichait jusqu'ici quel que soit
    /// l'établissement réellement connecté.</summary>
    [ObservableProperty]
    public partial string NomEtablissementAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AdresseEtablissementAffichee { get; set; } = string.Empty;

    /// <summary>Titre du signataire de la direction (ex. "Le Proviseur", "Le Directeur Général")
    /// — propriété de l'établissement (Paramètres > Identité), pas du gabarit : c'est la même
    /// personne/fonction qui signe quel que soit le gabarit de rendu choisi.</summary>
    [ObservableProperty]
    public partial string FonctionSignataireAffichee { get; set; } = "La Direction";

    [ObservableProperty]
    public partial string? NomSignataireAffiche { get; set; }

    /// <summary>Colonnes pilotées par le gabarit (Point 2 de l'audit §6.A) — les données
    /// sous-jacentes (MoyenneClasse/RangMatiere par LigneBulletin) sont déjà calculées et
    /// stockées par GenererBulletinsHandler, quel que soit le gabarit ; seul leur AFFICHAGE
    /// varie, pour les établissements dont le modèle de bulletin réel ne les montre pas.</summary>
    [ObservableProperty]
    public partial bool AfficherMoyenneClasseParMatiere { get; set; } = true;

    [ObservableProperty]
    public partial bool AfficherRangParMatiere { get; set; } = true;

    [ObservableProperty]
    public partial bool AfficherRangGlobal { get; set; } = true;

    /// <summary>Décision (ex. "Admis", "Refusé", "Passe", "Redouble") — SyntheseBulletin.Decision
    /// existe et est déjà tracée par PublierBulletinHandler, mais n'était jusqu'ici jamais
    /// affichée (Point 2 de l'audit, "Bloc Décision" listé absent). Aucune saisie de cette valeur
    /// n'existe encore côté UI (PublierAsync l'envoie toujours à null) — seul l'affichage, pour
    /// le jour où une décision aura été renseignée par un autre moyen (API directe, ou une future
    /// modale de publication), est couvert par ce lot.</summary>
    [ObservableProperty]
    public partial string? DecisionAffichee { get; set; }

    public BulletinViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IBulletinRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeNotationRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IGabaritBulletinRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>())
    {
    }

    public BulletinViewModel(
        IBulletinRepository serviceBulletins, IEleveRepository serviceEleves, IClasseRepository serviceClasses,
        IPeriodeNotationRepository servicePeriodes, IAnneeScolaireRepository serviceAnneesScolaires,
        IGabaritBulletinRepository serviceGabaritsBulletin, IEtablissementRepository serviceEtablissement)
    {
        _serviceBulletins = serviceBulletins;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _servicePeriodes = servicePeriodes;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceGabaritsBulletin = serviceGabaritsBulletin;
        _serviceEtablissement = serviceEtablissement;

        _cible = ContexteBulletin.Prochain;
        ContexteBulletin.Prochain = null;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (_cible is null || !SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Aucun bulletin sélectionné — ouvrez cet écran depuis « Voir » sur une classe de l'onglet Bulletins.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheBulletins = _serviceBulletins.ObtenirBulletinsAsync(null, null, _cible.Value.EleveId, ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tachePeriodes = _servicePeriodes.ObtenirPeriodesNotationAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tacheGabarits = _serviceGabaritsBulletin.ObtenirGabaritsBulletinAsync(ct);
            var tacheEtablissement = _serviceEtablissement.ObtenirEtablissementAsync(ct);
            await Task.WhenAll(tacheBulletins, tacheEleves, tacheClasses, tachePeriodes, tacheAnnees, tacheGabarits, tacheEtablissement);

            var bulletin = tacheBulletins.Result.FirstOrDefault(b => b.Id == _cible.Value.BulletinId);
            if (bulletin is null)
            {
                ErreurChargement = "Ce bulletin est introuvable.";
                return;
            }

            var etablissement = tacheEtablissement.Result;
            NomEtablissementAffiche = etablissement.Nom;
            AdresseEtablissementAffichee = string.Join(" · ", new[] { etablissement.Ville, etablissement.Region }.Where(s => !string.IsNullOrWhiteSpace(s)));
            FonctionSignataireAffichee = string.IsNullOrWhiteSpace(etablissement.FonctionSignataire) ? "La Direction" : etablissement.FonctionSignataire;
            NomSignataireAffiche = string.IsNullOrWhiteSpace(etablissement.NomSignataire) ? null : etablissement.NomSignataire;

            var gabarit = bulletin.GabaritBulletinId is { } gabaritId
                ? tacheGabarits.Result.FirstOrDefault(g => g.Id == gabaritId)
                : null;
            var schema = SchemaMisePageBulletin.DepuisJson(gabarit?.ConfigurationMisePage);
            AfficherMoyenneClasseParMatiere = schema.AfficherMoyenneClasseParMatiere;
            AfficherRangParMatiere = schema.AfficherRangParMatiere;
            AfficherRangGlobal = schema.AfficherRangGlobal;

            var eleve = tacheEleves.Result.FirstOrDefault(e => e.Id == bulletin.EleveId);
            var classe = tacheClasses.Result.FirstOrDefault(c => c.Id == bulletin.ClasseId);
            var periode = tachePeriodes.Result.FirstOrDefault(p => p.Id == bulletin.PeriodeId);
            var annee = periode is not null ? tacheAnnees.Result.FirstOrDefault(a => a.Id == periode.AnneeScolaireId) : null;

            NomEleveAffiche = eleve is not null ? $"{eleve.Prenom} {eleve.Nom}" : "—";
            MatriculeAffiche = eleve?.NumeroMatricule ?? "—";
            ClasseAffichee = classe?.Nom ?? "—";
            TitrePeriodeAffiche = annee is not null ? $"{periode!.Nom} · Année scolaire {annee.Libelle}" : periode?.Nom ?? "—";
            EyebrowAffiche = $"{ClasseAffichee} · {periode?.Nom ?? "—"}";

            Lignes.Clear();
            decimal sommeCoefficients = 0;
            decimal sommePoints = 0;
            var auMoinsUnCoefficient = false;

            foreach (var ligne in bulletin.Lignes)
            {
                var coefficientAffiche = ligne.Coefficient is { } c ? c.ToString("0.##", CultureInfo.InvariantCulture) : "—";
                var noteAffichee = ligne.MoyenneEleve is { } m ? FormaterUneDecimale(m) : "—";
                string pointsAffiches = "—";

                if (ligne.Coefficient is { } coef && ligne.MoyenneEleve is { } moyenne)
                {
                    var points = moyenne * coef;
                    pointsAffiches = FormaterUneDecimale(points);
                    sommeCoefficients += coef;
                    sommePoints += points;
                    auMoinsUnCoefficient = true;
                }

                var moyenneClasseAffichee = ligne.MoyenneClasse is { } mc ? FormaterUneDecimale(mc) : "—";
                var rangMatiereAffiche = ligne.RangMatiere is { } rg ? $"{rg}e" : "—";

                Lignes.Add(new MatiereNoteLigne(
                    ligne.NomMatiere, coefficientAffiche, noteAffichee, pointsAffiches, ligne.Appreciation ?? "—",
                    moyenneClasseAffichee, rangMatiereAffiche));
            }

            TotalCoefficientAffiche = auMoinsUnCoefficient ? FormaterUneDecimale(sommeCoefficients) : "—";
            TotalPointsAffiche = auMoinsUnCoefficient ? FormaterUneDecimale(sommePoints) : "—";

            var synthese = bulletin.Synthese;
            MoyenneGeneraleAffichee = synthese?.MoyenneGenerale is { } mg ? $"{FormaterUneDecimale(mg)} / 20" : "—";
            RangAffiche = synthese?.Rang is { } rang && synthese.EffectifClasse is { } effectif ? $"{rang}e / {effectif}" : "—";
            MentionAffichee = synthese?.MoyenneGenerale is { } moyenneGenerale ? CalculerMention(moyenneGenerale) : null;
            RemarqueAffichee = string.IsNullOrWhiteSpace(synthese?.CommentaireDirection) ? null : synthese.CommentaireDirection;
            DecisionAffichee = string.IsNullOrWhiteSpace(synthese?.Decision) ? null : synthese.Decision;
            EstPublie = bulletin.Statut == StatutBulletinApi.Publie;

            _bulletinCourant = bulletin.Id;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    private Guid? _bulletinCourant;

    private static string FormaterUneDecimale(decimal valeur) => valeur.ToString("F2", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>Mêmes seuils que BulletinCalculateur.CalculerAppreciation
    /// côté serveur (Application, non référencé par le Client) — voir son
    /// commentaire : aucune règle officielle n'existe, seuils standard
    /// francophones posés comme défaut d'équipe.</summary>
    private static string CalculerMention(decimal moyenne) => MentionsBulletin.Calculer(moyenne);

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void Retour() => NavigationDemandee?.Invoke(this, "eleves");

    [RelayCommand]
    private async Task PublierAsync()
    {
        if (_bulletinCourant is null) return;

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Publier ce bulletin ?",
            "Une fois publié, ce bulletin sera visible par la famille. Cette action reste possible à refaire (le bulletin repassera en « Corrigé » lors d'une régénération).",
            ct => _serviceBulletins.PublierBulletinAsync(_bulletinCourant.Value, null, null, ct),
            texteConfirmer: "Publier");

        if (confirme)
        {
            await ChargerAsync();
        }
    }
}

using System;
using System.Collections.Generic;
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
/// Écran « Vérifier une carte » (RAPPORT.md §127.7, lot 6), sous Élèves. La douchette USB tape le contenu du QR dans le champ puis Entrée ; sans
/// douchette, on saisit le code imprimé sous le QR (§231), et le numéro en plus pour une carte d'avant. Le registre est relu à chaque vérification (une synchronisation a pu l'enrichir) ;
/// le verdict vient de <see cref="VerificationCarteScolaire"/>, la photo enregistrée de la base. Tout fonctionne hors ligne.
/// </summary>
public sealed partial class VerificationCarteViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEleveRepository _eleves;
    private readonly IInscriptionRepository _inscriptions;
    private readonly IClasseRepository _classes;
    private readonly IAnneeScolaireRepository _annees;
    private readonly IEtablissementRepository _etablissement;
    private readonly IServiceCartesScolaires _cartes;
    private readonly IServicePhotoEleve _photos;
    private readonly Func<DateTime> _aujourdhui;

    public VerificationCarteViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServiceCartesScolaires>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>())
    {
    }

    public VerificationCarteViewModel(
        IEleveRepository eleves, IInscriptionRepository inscriptions, IClasseRepository classes, IAnneeScolaireRepository annees,
        IEtablissementRepository etablissement, IServiceCartesScolaires cartes, IServicePhotoEleve photos, Func<DateTime>? aujourdhui = null)
    {
        _eleves = eleves;
        _inscriptions = inscriptions;
        _classes = classes;
        _annees = annees;
        _etablissement = etablissement;
        _cartes = cartes;
        _photos = photos;
        _aujourdhui = aujourdhui ?? (() => DateTime.Now);
    }

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } = [new("Élèves", false), new("Vérifier une carte", true)];

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void RetourEleves() => NavigationDemandee?.Invoke(this, "eleves");

    // ---------- Saisie ----------

    /// <summary>Ce que la douchette a tapé (le contenu du QR).</summary>
    [ObservableProperty]
    public partial string SaisieQr { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NumeroSaisi { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CodeSaisi { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(VerifierQrCommand), nameof(VerifierSaisieCommand))]
    public partial bool EstEnCours { get; set; }

    private bool PeutVerifier() => !EstEnCours;

    [RelayCommand(CanExecute = nameof(PeutVerifier))]
    private async Task VerifierQrAsync()
    {
        var saisie = SaisieQr;
        SaisieQr = string.Empty; // prêt pour la carte suivante
        if (string.IsNullOrWhiteSpace(saisie)) return;
        await VerifierAsync(donnees => VerificationCarteScolaire.DepuisQr(saisie, donnees));
    }

    [RelayCommand(CanExecute = nameof(PeutVerifier))]
    private Task VerifierSaisieAsync() =>
        VerifierAsync(donnees => VerificationCarteScolaire.DepuisSaisie(NumeroSaisi, CodeSaisi, donnees));

    // ---------- Verdict ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnVerdict), nameof(AUnEleve))]
    public partial VerdictCarte? Verdict { get; set; }

    public bool AUnVerdict => Verdict is not null;

    public bool AUnEleve => Verdict?.Eleve is not null;

    /// <summary>La photo enregistrée de l'élève (data URI), à comparer avec la personne ; null sans photo.</summary>
    [ObservableProperty]
    public partial string? Photo { get; set; }

    public string? NomEleve => Verdict?.Eleve is { } e ? ConstructeurCarteScolaire.NomEleve(e) : null;

    public string? MatriculeEleve => Verdict?.Eleve?.MatriculeAffiche;

    partial void OnVerdictChanged(VerdictCarte? value)
    {
        OnPropertyChanged(nameof(NomEleve));
        OnPropertyChanged(nameof(MatriculeEleve));
    }

    private async Task VerifierAsync(Func<DonneesVerificationCarte, VerdictCarte> verifier)
    {
        EstEnCours = true;
        Photo = null;
        try
        {
            var ct = CancellationToken.None;
            var tacheEleves = _eleves.ObtenirElevesAsync(ct);
            var tacheInscriptions = _inscriptions.ObtenirInscriptionsAsync(ct);
            var tacheClasses = _classes.ObtenirClassesAsync(ct);
            var tacheAnnees = _annees.ObtenirAnneesScolairesAsync(ct);
            var tacheEtablissement = _etablissement.ObtenirEtablissementAsync(ct);
            var tacheCartes = _cartes.ObtenirCartesAsync(ct);
            await Task.WhenAll(tacheEleves, tacheInscriptions, tacheClasses, tacheAnnees, tacheEtablissement, tacheCartes);

            var verdict = verifier(new DonneesVerificationCarte(
                tacheEtablissement.Result.CleVerificationCarte, tacheCartes.Result, tacheEleves.Result, tacheInscriptions.Result,
                tacheClasses.Result.Where(c => !c.EstSupprime).ToList(), tacheAnnees.Result, _aujourdhui(), tacheEtablissement.Result.CodeEcoleCarte));
            Verdict = verdict;
            if (verdict.Eleve is { } eleve) Photo = await _photos.ObtenirAsync(eleve.Id, ct);
        }
        catch (Exception ex)
        {
            Verdict = new VerdictCarte(EtatVerification.Illisible, "Vérification impossible",
                $"Le registre des cartes n'a pas pu être lu sur ce poste : {TraducteurErreurs.VersMessageHumain(ex)}");
        }
        finally
        {
            EstEnCours = false;
        }
    }
}

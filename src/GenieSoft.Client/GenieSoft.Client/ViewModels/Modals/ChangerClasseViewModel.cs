using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Changer de classe » (RAPPORT.md §223), ouverte depuis la fiche élève. Les classes de la même année sont proposées (une
/// classe complète est grisée et refusée) ; l'aperçu annonce le reste à payer avant et après, les frais à ajuster et les notes que son
/// bulletin ne comptera plus (case « J'ai compris ») ; le motif est obligatoire, il est noté au journal.</summary>
public sealed partial class ChangerClasseViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _eleveId;
    private readonly IServiceChangementClasse _service;

    public ChangerClasseViewModel(Guid eleveId, string nomEleve, string classeActuelle, IServiceChangementClasse service)
    {
        _eleveId = eleveId;
        _service = service;
        Titre = $"Changer {nomEleve} de classe";
        Consigne = $"{nomEleve} est en {classeActuelle}. Choisissez sa nouvelle classe : seules les classes de la même année sont proposées.";
        Chargement = ChargerClassesAsync();
    }

    public string Titre { get; }

    public string Consigne { get; }

    public int MotifMax => ServiceChangementClasseLocal.MotifMax;

    public ObservableCollection<ClassePossible> Classes { get; } = [];

    /// <summary>Lecture des classes, puis de l'aperçu de la dernière classe choisie (observable par les tests).</summary>
    public Task Chargement { get; private set; }

    /// <summary>Lu par la fiche après une fermeture réussie : « Awa Kader est maintenant en 4e B. Reste à payer : 125 000 FCFA. »</summary>
    public string MessageSucces { get; private set; } = string.Empty;

    /// <summary>Aucune autre classe cette année, élève sans inscription ou lecture impossible : remplace la liste.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnMessageClasses))]
    public partial string? MessageClasses { get; set; }

    [ObservableProperty]
    public partial ClassePossible? Selection { get; set; }

    [ObservableProperty]
    public partial string? SelectionErreur { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnApercu))]
    [NotifyPropertyChangedFor(nameof(TexteNiveau))]
    [NotifyPropertyChangedFor(nameof(TexteResteAPayer))]
    [NotifyPropertyChangedFor(nameof(AUnResteAPayer))]
    [NotifyPropertyChangedFor(nameof(TexteNotes))]
    [NotifyPropertyChangedFor(nameof(ADesNotesAVerifier))]
    [NotifyPropertyChangedFor(nameof(ADesFraisAAjuster))]
    [NotifyPropertyChangedFor(nameof(TexteFraisAAjuster))]
    public partial ApercuChangementClasse? Apercu { get; set; }

    [ObservableProperty]
    public partial bool NotesComprises { get; set; }

    [ObservableProperty]
    public partial string? NotesErreur { get; set; }

    [ObservableProperty]
    public partial string Motif { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MotifErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public bool AUnMessageClasses => MessageClasses is not null;

    public bool AUnApercu => Apercu is not null;

    public string TexteNiveau => Apercu is null ? string.Empty
        : Apercu.MemeNiveau ? "Même niveau : les frais ne changent pas."
        : $"Autre niveau : les frais pas encore payés passent au tarif de {Apercu.ClasseCible}.";

    public bool AUnResteAPayer => Apercu?.ResteAPayerApres is not null;

    public string TexteResteAPayer => Apercu is { ResteAPayerAvant: { } avant, ResteAPayerApres: { } apres }
        ? avant == apres ? $"Reste à payer : {Echeancier.Fcfa(apres)}, inchangé." : $"Reste à payer : {Echeancier.Fcfa(avant)} → {Echeancier.Fcfa(apres)}."
        : string.Empty;

    /// <summary>§224 : les notes de l'ancienne classe comptent au bulletin de la nouvelle, sauf dans une matière que son niveau n'a pas.
    /// §225 : l'aperçu nomme ces matières ; s'il n'y en a aucune, rien à confirmer.</summary>
    public bool ADesNotesAVerifier => Apercu is { NotesNonComptees.Count: > 0 };

    public string TexteNotes
    {
        get
        {
            if (Apercu is not { NotesNonComptees: { Count: > 0 } perdues } a) return string.Empty;
            var total = perdues.Sum(p => p.Notes);
            // Au-delà de 3 matières, le texte ne fait plus que les compter.
            var matieres = perdues.Take(3).Select(p => perdues.Count == 1 ? p.Matiere : $"{p.Matiere} ({p.Notes} note{(p.Notes > 1 ? "s" : "")})").ToList();
            if (perdues.Count > 3) matieres.Add(perdues.Count == 4 ? "1 autre matière" : $"{perdues.Count - 3} autres matières");
            var liste = matieres.Count == 1 ? matieres[0] : string.Join(", ", matieres.Take(matieres.Count - 1)) + " et " + matieres[^1];
            return total == 1
                ? $"1 note ne comptera pas à son bulletin en {a.ClasseCible}, qui n'a pas sa matière : {liste}."
                : $"{total} notes ne compteront pas à son bulletin en {a.ClasseCible}, qui n'a pas {(perdues.Count == 1 ? "leur matière" : "leurs matières")} : {liste}.";
        }
    }

    public bool ADesFraisAAjuster => Apercu is { FraisAAjuster.Count: > 0 };

    public string TexteFraisAAjuster => ADesFraisAAjuster
        ? "Ces frais gardent leur montant :\n• " + string.Join("\n• ", Apercu!.FraisAAjuster)
          + "\nDans l'onglet Finances de la fiche, accordez la différence en réduction si le nouveau tarif est plus bas, ou annulez un frais qui ne s'applique plus."
        : string.Empty;

    partial void OnSelectionChanged(ClassePossible? value)
    {
        SelectionErreur = null;
        NotesErreur = null;
        NotesComprises = false;
        Apercu = null;
        if (value is not null)
            Chargement = ChargerApercuAsync(value);
    }

    partial void OnNotesComprisesChanged(bool value) => NotesErreur = null;

    partial void OnMotifChanged(string value) => MotifErreur = null;

    private async Task ChargerClassesAsync()
    {
        try
        {
            var classes = await _service.ClassesPossiblesAsync(_eleveId, CancellationToken.None);
            foreach (var classe in classes)
                Classes.Add(classe);
            if (classes.Count == 0)
                MessageClasses = "Aucune autre classe n'existe cette année : créez-la d'abord dans Classes.";
        }
        catch (DomainException ex)
        {
            MessageClasses = ex.Message;
        }
        catch (Exception)
        {
            MessageClasses = "Les classes n'ont pas pu être lues sur ce poste. Fermez cette fenêtre et réessayez.";
        }
    }

    private async Task ChargerApercuAsync(ClassePossible classe)
    {
        try
        {
            var apercu = await _service.ApercuAsync(_eleveId, classe.Id, CancellationToken.None);
            if (Selection == classe) Apercu = apercu; // un autre choix entre-temps : cet aperçu est périmé
        }
        catch (DomainException ex)
        {
            if (Selection == classe) SelectionErreur = ex.Message;
        }
        catch (Exception)
        {
            if (Selection == classe) SelectionErreur = "L'effet de ce changement n'a pas pu être calculé. Choisissez de nouveau la classe.";
        }
    }

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        await Chargement;
        if (Selection is not { } classe)
        {
            SelectionErreur = "Choisissez la nouvelle classe.";
            return;
        }

        if (Apercu is null)
            return; // le refus de cette classe est déjà affiché sous la liste

        MotifErreur = string.IsNullOrWhiteSpace(Motif) ? ServiceChangementClasseLocal.MessageMotifObligatoire : null;
        NotesErreur = ADesNotesAVerifier && !NotesComprises ? "Cochez « J'ai compris » : ces notes ne compteront pas à son bulletin." : null;
        if (MotifErreur is not null || NotesErreur is not null)
            return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            var resultat = await _service.ChangerAsync(_eleveId, classe.Id, Motif, CancellationToken.None);
            MessageSucces = $"{resultat.Eleve} est maintenant en {resultat.ClasseCible}."
                            + (resultat.ResteAPayerApres is { } reste ? $" Reste à payer : {Echeancier.Fcfa(reste)}." : string.Empty);
            Fermer(true);
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = "Le changement de classe n'a pas été enregistré : rien n'a été modifié. Réessayez.";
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
            Fermer(false);
    }
}

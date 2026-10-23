using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une ligne de la grille du conseil de classe : un élève, ses chiffres (rang, moyenne, absences) et les choix du conseil (RAPPORT.md §121). La
/// distinction et la décision partent de la <b>proposition automatique</b> du moteur (ou des choix déjà enregistrés) ; s'en écarter demande un motif
/// de 10 à 300 caractères. Les listes viennent du modèle de bulletin de la classe ; « — » veut dire « aucun choix ».</summary>
public sealed partial class LigneConseil : ObservableObject
{
    /// <summary>Le premier choix de chaque liste : rien de coché.</summary>
    public const string Aucun = "—";

    public LigneConseil(
        Guid eleveId, string nom, string rang, string moyenne, string absences,
        IReadOnlyList<string> choixConduite, IReadOnlyList<string> choixTravail, IReadOnlyList<string> choixDistinction, IReadOnlyList<string> choixDecision,
        string? distinctionProposee, string? decisionProposee, DecisionConseilApiDto? enregistree)
    {
        EleveId = eleveId;
        Nom = nom;
        Rang = rang;
        Moyenne = moyenne;
        Absences = absences;
        DistinctionProposee = Libelle(distinctionProposee);
        DecisionProposee = Libelle(decisionProposee);

        // Une ligne déjà enregistrée garde ses choix (même vides) ; sinon la proposition automatique s'applique à la distinction et à la décision.
        var distinction = enregistree is null ? DistinctionProposee : Libelle(enregistree.Distinction);
        var decision = enregistree is null ? DecisionProposee : Libelle(enregistree.Decision);
        ChoixConduite = AvecAucun(choixConduite, enregistree?.Conduite);
        ChoixTravail = AvecAucun(choixTravail, enregistree?.Travail);
        ChoixDistinction = AvecAucun(choixDistinction, distinction);
        ChoixDecision = AvecAucun(choixDecision, decision);

        Conduite = Libelle(enregistree?.Conduite);
        Travail = Libelle(enregistree?.Travail);
        Distinction = distinction;
        Decision = decision;
        AppreciationGenerale = enregistree?.AppreciationGenerale ?? string.Empty;
        MotifEcart = enregistree?.MotifEcart ?? string.Empty;
    }

    public Guid EleveId { get; }

    public string Nom { get; }

    /// <summary>« 3 », ou « 3 ex » pour un ex æquo ; « — » pour un élève sans rang (parti de la classe, ou sans moyenne).</summary>
    public string Rang { get; }

    public string Moyenne { get; }

    public string Absences { get; }

    public IReadOnlyList<string> ChoixConduite { get; }

    public IReadOnlyList<string> ChoixTravail { get; }

    public IReadOnlyList<string> ChoixDistinction { get; }

    public IReadOnlyList<string> ChoixDecision { get; }

    public string DistinctionProposee { get; }

    public string DecisionProposee { get; }

    [ObservableProperty]
    public partial string Conduite { get; set; }

    [ObservableProperty]
    public partial string Travail { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EcartDistinction), nameof(EstEcart), nameof(SujetEcart))]
    public partial string Distinction { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EcartDecision), nameof(EstEcart), nameof(SujetEcart))]
    public partial string Decision { get; set; }

    [ObservableProperty]
    public partial string AppreciationGenerale { get; set; }

    [ObservableProperty]
    public partial string MotifEcart { get; set; }

    [ObservableProperty]
    public partial string? AppreciationErreur { get; set; }

    [ObservableProperty]
    public partial string? MotifErreur { get; set; }

    public bool EcartDistinction => ReglesConseilClasse.EstEcart(Nul(DistinctionProposee), Nul(Distinction));

    public bool EcartDecision => ReglesConseilClasse.EstEcart(Nul(DecisionProposee), Nul(Decision));

    /// <summary>Le choix s'écarte de la proposition : le motif devient obligatoire.</summary>
    public bool EstEcart => EcartDistinction || EcartDecision;

    /// <summary>« la décision » ou « la distinction » : de quoi le motif doit s'expliquer.</summary>
    public string SujetEcart => EcartDecision ? "la décision" : "la distinction";

    public string PropositionTexte => $"Proposition automatique : distinction {Minuscule(DistinctionProposee)} · décision {Minuscule(DecisionProposee)}";

    partial void OnAppreciationGeneraleChanged(string value) => AppreciationErreur = null;

    partial void OnMotifEcartChanged(string value) => MotifErreur = null;

    /// <summary>Contrôle la ligne avec les règles du Domaine et pose les messages sous les champs ; vrai si elle peut être enregistrée.</summary>
    public bool Valider()
    {
        AppreciationErreur = ReglesConseilClasse.ValiderAppreciationGenerale(AppreciationGenerale).Erreur(ReglesConseilClasse.ChampAppreciationGenerale);
        MotifErreur = ReglesConseilClasse.ValiderMotifEcart(EstEcart, MotifEcart).Erreur(ReglesConseilClasse.ChampMotifEcart);
        return AppreciationErreur is null && MotifErreur is null;
    }

    /// <summary>Les choix tels que le service les enregistre (« — » devient rien ; le motif ne se garde que s'il y a un écart).</summary>
    public DecisionConseilSaisie VersSaisie() =>
        new(EleveId, Nul(Conduite), Nul(Travail), Nul(Distinction), Nul(Decision), Nul(AppreciationGenerale), EstEcart ? Nul(MotifEcart) : null);

    private static string Libelle(string? valeur) => string.IsNullOrWhiteSpace(valeur) ? Aucun : valeur.Trim();

    private static string? Nul(string? valeur) =>
        string.IsNullOrWhiteSpace(valeur) || valeur.Trim() == Aucun ? null : valeur.Trim();

    private static string Minuscule(string libelle) => libelle == Aucun ? "aucune" : libelle.ToLowerInvariant();

    /// <summary>La liste du modèle, précédée de « — » ; un choix déjà enregistré qui n'y figure plus (le modèle a changé) reste proposé pour ne pas disparaître.</summary>
    private static IReadOnlyList<string> AvecAucun(IReadOnlyList<string> choix, string? courant)
    {
        var liste = new List<string> { Aucun };
        liste.AddRange(choix.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()));
        if (Nul(courant) is { } present && liste.All(c => ReglesConseilClasse.EstEcart(c, present)))
        {
            liste.Add(present);
        }

        return liste;
    }
}

/// <summary>Une ligne de l'onglet « Appréciations » : un élève et le texte de l'enseignant sur sa matière (200 caractères au plus).</summary>
public sealed partial class LigneAppreciation : ObservableObject
{
    public LigneAppreciation(Guid eleveId, string nom, string? texte)
    {
        EleveId = eleveId;
        Nom = nom;
        Texte = texte ?? string.Empty;
    }

    public Guid EleveId { get; }

    public string Nom { get; }

    [ObservableProperty]
    public partial string Texte { get; set; }

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    partial void OnTexteChanged(string value) => Erreur = null;

    public bool Valider()
    {
        Erreur = ReglesConseilClasse.ValiderAppreciation(Texte).Erreur(ReglesConseilClasse.ChampAppreciation);
        return Erreur is null;
    }

    public AppreciationSaisie VersSaisie() => new(EleveId, Texte);
}

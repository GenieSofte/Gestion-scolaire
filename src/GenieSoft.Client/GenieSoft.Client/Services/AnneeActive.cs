using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Travail 12b : l'année affichée, UNE pour tout le logiciel (choisie dans la barre latérale). Par défaut l'année
/// « En cours » ; un choix reste valable jusqu'à la déconnexion. Les écrans lisent <see cref="Selectionnee"/> et écoutent
/// <see cref="Changee"/>.</summary>
public static class AnneeActive
{
    private static Guid? _choixUtilisateur;

    public static IReadOnlyList<AnneeScolaireApiDto> Annees { get; private set; } = [];
    public static AnneeScolaireApiDto? Selectionnee { get; private set; }
    public static bool EstLectureSeule => Selectionnee?.EstCloturee == true;
    public static event Action? Changee;

    /// <summary>Recharge la liste (base locale) ; garde le choix de l'utilisateur s'il existe encore.</summary>
    public static async Task ChargerAsync(IAnneeScolaireRepository depot, CancellationToken ct = default)
    {
        Definir(await depot.ObtenirAnneesScolairesAsync(ct), DateTime.Today);
    }

    /// <summary>Cœur testable : choisit l'année selon la liste et le choix mémorisé.</summary>
    public static void Definir(IReadOnlyList<AnneeScolaireApiDto> annees, DateTime aujourdHui)
    {
        Annees = annees.OrderByDescending(a => a.DateDebut).ToList();
        var avant = Selectionnee;
        Selectionnee = Annees.FirstOrDefault(a => a.Id == _choixUtilisateur) ?? ParDefaut(Annees, aujourdHui);
        if (avant != Selectionnee) Changee?.Invoke();
    }

    public static void Choisir(Guid id)
    {
        var annee = Annees.FirstOrDefault(a => a.Id == id);
        if (annee is null || annee == Selectionnee) return;
        _choixUtilisateur = id;
        Selectionnee = annee;
        Changee?.Invoke();
    }

    /// <summary>À la déconnexion : le prochain utilisateur repart de l'année en cours.</summary>
    public static void Reinitialiser()
    {
        _choixUtilisateur = null;
        Annees = [];
        Selectionnee = null;
    }

    /// <summary>L'année marquée « En cours » ; à défaut, celle qui couvre la date du jour (règle historique).</summary>
    public static AnneeScolaireApiDto? ParDefaut(IReadOnlyList<AnneeScolaireApiDto> annees, DateTime aujourdHui) =>
        annees.FirstOrDefault(a => a.Statut == "EnCours" && a.DateDebut.Date <= aujourdHui.Date && aujourdHui.Date <= a.DateFin.Date)
        ?? ReglesEffectif.AnneeEnCours(annees, aujourdHui);

    /// <summary>Pour un écran qui a sa propre liste : l'année choisie dans la barre latérale si elle y figure, sinon l'année par défaut.</summary>
    public static AnneeScolaireApiDto? Pour(IEnumerable<AnneeScolaireApiDto> annees, DateTime aujourdHui)
    {
        var liste = annees.ToList();
        return liste.FirstOrDefault(a => a.Id == Selectionnee?.Id) ?? ParDefaut(liste, aujourdHui);
    }
}

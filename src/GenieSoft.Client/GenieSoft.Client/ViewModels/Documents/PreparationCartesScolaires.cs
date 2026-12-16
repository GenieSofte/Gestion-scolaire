using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Où en est la carte d'un élève avant un export de classe (RAPPORT.md §127.6-C) : prête, prête avec un cadre vide pour la photo,
/// incomplète (donnée manquante, nom trop long, mentions officielles absentes) ou impossible faute d'inscription.</summary>
public enum EtatCartePreparee
{
    Prete,
    SansPhoto,
    Incomplete,
    NonInscrit,
}

/// <summary>Un élève à préparer, avec l'inscription qui désigne sa classe et son année (null s'il n'en a aucune).</summary>
public sealed record EleveCarteAPreparer(EleveApiDto Eleve, InscriptionApiDto? Inscription);

/// <summary>Ce que la préparation lit une fois pour toute la classe : classes, années, établissement, registre des cartes, photo du poste.</summary>
public sealed record DonneesCartesScolaires(
    IReadOnlyList<ClasseApiDto> Classes,
    IReadOnlyList<AnneeScolaireApiDto> Annees,
    EtablissementApiDto Etablissement,
    IReadOnlyList<CarteScolaireLigne> Cartes,
    Func<EleveApiDto, string?> CheminPhoto,
    VisuelsCarte? Visuels = null);

/// <summary>La carte d'un élève telle qu'elle sortira, ou la raison pour laquelle elle ne sortira pas. <see cref="Numero"/> : celui de la carte
/// valable de l'année, sinon celui qu'aura la prochaine ; <see cref="CarteValable"/> : null si la carte sera établie à l'export.</summary>
public sealed record CartePreparee(
    EleveApiDto Eleve,
    string NomEleve,
    string? Classe,
    Guid? InscriptionId,
    Guid? AnneeScolaireId,
    EtatCartePreparee Etat,
    string? Motif,
    bool RefusParametres,
    string? Numero,
    CarteScolaireLigne? CarteValable,
    DocumentCarteScolaire? Document)
{
    public bool EstExportable => Document is not null;

    /// <summary>La pastille de l'élève dans la liste.</summary>
    public string LibelleEtat => Etat switch
    {
        EtatCartePreparee.Prete => "Prête",
        EtatCartePreparee.SansPhoto => "Sans photo",
        EtatCartePreparee.Incomplete => "Incomplète",
        _ => PreparationCartesScolaires.Accord(Eleve, "Non inscrit"),
    };

    /// <summary>« Carte n° … » si l'élève en a une valable ; « Nouvelle carte : n° … » si elle sera établie à l'export.</summary>
    public string? TexteNumero => Numero is null ? null : CarteValable is null ? $"Nouvelle carte : n° {Numero}" : $"Carte n° {Numero}";
}

/// <summary>
/// Prépare les cartes d'une classe ou d'une sélection d'élèves (RAPPORT.md §127.6-C, lot 3) : fonction pure. Chaque carte est écrite par le
/// constructeur du lot 2, exactement comme sur l'écran d'un élève ; la préparation ne fait qu'ajouter, pour chacun, l'état, le numéro et la raison
/// d'un refus. Les élèves sont rangés par nom puis prénoms, l'ordre des listes de classe.
/// </summary>
public static class PreparationCartesScolaires
{
    /// <summary>La signature et le cachet actifs, en data URI, pour la carte (RAPPORT.md §127.5, lot 4).</summary>
    public static VisuelsCarte Visuels(IReadOnlyList<VisuelOfficielLigne> visuels) => new(
        VisuelsCarte.DataUri(visuels.FirstOrDefault(v => v.Type == GenieSoft.Domain.Enums.TypeVisuelOfficiel.Signature)?.Png),
        VisuelsCarte.DataUri(visuels.FirstOrDefault(v => v.Type == GenieSoft.Domain.Enums.TypeVisuelOfficiel.Cachet)?.Png));

    public static IReadOnlyList<CartePreparee> Preparer(IEnumerable<EleveCarteAPreparer> eleves, DonneesCartesScolaires donnees) =>
        eleves
            .OrderBy(e => e.Eleve.Nom.Trim(), StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(e => e.Eleve.Prenom.Trim(), StringComparer.CurrentCultureIgnoreCase)
            .Select(e => Preparer(e, donnees))
            .ToList();

    private static CartePreparee Preparer(EleveCarteAPreparer entree, DonneesCartesScolaires donnees)
    {
        var eleve = entree.Eleve;
        var nom = ConstructeurCarteScolaire.NomEleve(eleve);
        var inscription = entree.Inscription;
        var classe = inscription is null ? null : donnees.Classes.FirstOrDefault(c => c.Id == inscription.ClasseId);
        var annee = inscription is null ? null : donnees.Annees.FirstOrDefault(a => a.Id == inscription.AnneeScolaireId);
        if (inscription is null || classe is null || annee is null)
        {
            return new CartePreparee(eleve, nom, classe?.Nom, inscription?.Id, inscription?.AnneeScolaireId, EtatCartePreparee.NonInscrit,
                $"{nom} n'est {Accord(eleve, "inscrit")} dans aucune classe : sa carte ne peut pas être établie. Inscrivez d'abord l'élève.",
                false, null, null, null);
        }

        var cartesAnnee = donnees.Cartes.Where(c => c.EleveId == eleve.Id && c.AnneeScolaireId == annee.Id).ToList();
        var valable = cartesAnnee.FirstOrDefault(c => c.Statut == StatutCarteScolaire.Valable);
        var (numero, code) = NumeroEtCode(eleve, annee, donnees.Etablissement.CleVerificationCarte, cartesAnnee, valable);
        var photo = donnees.CheminPhoto(eleve);

        var resultat = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            eleve, classe, annee, donnees.Etablissement, numero, photo, donnees.Visuels, code));
        var etat = resultat.Document is null ? EtatCartePreparee.Incomplete
            : photo is null ? EtatCartePreparee.SansPhoto
            : EtatCartePreparee.Prete;

        return new CartePreparee(eleve, nom, classe.Nom, inscription.Id, annee.Id, etat, resultat.Refus, resultat.RefusParametres, numero, valable,
            resultat.Document);
    }

    /// <summary>Le numéro et le code court de la carte de l'élève pour l'année (§231) : ceux de sa carte valable, sinon ceux qu'aura la prochaine,
    /// calculés comme à l'émission (code tiré de la clé de l'école ; sans clé, il sera tiré au hasard à l'émission). Sans matricule, le numéro est le
    /// code (« — » tant qu'il n'est pas connu).</summary>
    public static (string Numero, string? Code) NumeroEtCode(
        EleveApiDto eleve, AnneeScolaireApiDto annee, string? cle, IEnumerable<CarteScolaireLigne> cartesAnnee, CarteScolaireLigne? valable)
    {
        if (valable is not null) return (valable.Numero, valable.Code);

        var rang = cartesAnnee.Select(c => c.Rang).DefaultIfEmpty(0).Max() + 1;
        var code = string.IsNullOrEmpty(cle) ? null : CodeVerificationCarte.CodeCarte(cle, eleve.Id, annee.Id, rang);
        // Même règle que CarteScolaire.Emettre : un matricule blanc est absent.
        return (string.IsNullOrWhiteSpace(eleve.NumeroMatricule)
            ? code ?? "—"
            : CarteScolaire.ComposerNumero(eleve.NumeroMatricule, annee.DateDebut.Year, rang), code);
    }

    /// <summary>« 38 cartes prêtes · 3 sans photo · 1 incomplète » ; les élèves non inscrits comptent parmi les incomplètes.</summary>
    public static string Resume(IReadOnlyCollection<CartePreparee> cartes)
    {
        if (cartes.Count == 0) return "Aucun élève";

        var pretes = cartes.Count(c => c.Etat == EtatCartePreparee.Prete);
        var sansPhoto = cartes.Count(c => c.Etat == EtatCartePreparee.SansPhoto);
        var incompletes = cartes.Count(c => c.Etat is EtatCartePreparee.Incomplete or EtatCartePreparee.NonInscrit);
        var parties = new List<string> { $"{pretes} carte{Pluriel(pretes)} prête{Pluriel(pretes)}" };
        if (sansPhoto > 0) parties.Add($"{sansPhoto} sans photo");
        if (incompletes > 0) parties.Add($"{incompletes} incomplète{Pluriel(incompletes)}");
        return string.Join(" · ", parties);
    }

    /// <summary>« inscrite », « inscrit » ou « inscrit(e) » selon le sexe de l'élève.</summary>
    public static string Accord(EleveApiDto eleve, string mot) => eleve.Sexe?.Trim().ToUpperInvariant() switch
    {
        "F" => mot + "e",
        "M" => mot,
        _ => mot + "(e)",
    };

    private static string Pluriel(int nombre) => nombre > 1 ? "s" : string.Empty;
}

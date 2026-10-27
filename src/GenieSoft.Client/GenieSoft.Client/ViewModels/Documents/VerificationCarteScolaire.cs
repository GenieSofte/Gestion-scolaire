using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Le verdict d'une vérification de carte (RAPPORT.md §127.7, lot 6).</summary>
public enum EtatVerification
{
    /// <summary>Code juste, carte valable de l'année en cours : comparer la photo avec l'élève.</summary>
    Valable,

    /// <summary>Code faux : la carte n'a pas été émise par l'établissement.</summary>
    Fausse,

    /// <summary>Carte remplacée par une autre (duplicata) : l'ancienne ne vaut plus.</summary>
    Remplacee,

    /// <summary>Carte déclarée perdue : elle ne vaut plus.</summary>
    Perdue,

    /// <summary>Carte valable, mais d'une autre année scolaire.</summary>
    AutreAnnee,

    /// <summary>Numéro absent du registre de ce poste (carte émise ailleurs, pas encore synchronisée).</summary>
    Inconnue,

    /// <summary>Ce qui a été lu n'est pas un QR de carte, ou la saisie est incomplète.</summary>
    Illisible,

    /// <summary>Ce poste n'a pas encore reçu la clé de l'école.</summary>
    CleAbsente,
}

/// <summary>Ce que la vérification a trouvé : l'état, un titre et la marche à suivre, et pour une carte du registre, l'élève, sa classe et son année
/// telles qu'enregistrées (à comparer avec la personne et avec ce qui est imprimé).</summary>
public sealed record VerdictCarte(
    EtatVerification Etat, string Titre, string Message, string? Numero = null, EleveApiDto? Eleve = null, string? Classe = null, string? Annee = null)
{
    public bool EstValable => Etat == EtatVerification.Valable;
    public bool EstAlerte => Etat is EtatVerification.Fausse or EtatVerification.Remplacee or EtatVerification.Perdue or EtatVerification.AutreAnnee;
}

/// <summary>Ce qu'il faut pour vérifier une carte : la clé de l'école, le registre des cartes, les élèves, inscriptions, classes et années du poste.</summary>
public sealed record DonneesVerificationCarte(
    string? Cle,
    IReadOnlyList<CarteScolaireLigne> Cartes,
    IReadOnlyList<EleveApiDto> Eleves,
    IReadOnlyList<InscriptionApiDto> Inscriptions,
    IReadOnlyList<ClasseApiDto> Classes,
    IReadOnlyList<AnneeScolaireApiDto> Annees,
    DateTime Aujourdhui);

/// <summary>
/// Vérifie une carte scolaire (RAPPORT.md §127.7, lot 6) : fonction pure, hors ligne. Le code de contrôle d'abord (sans la clé de l'école, personne ne
/// peut le produire), puis le registre : remplacée, perdue, autre année, ou valable — l'écran montre alors la photo et l'identité enregistrées, que le
/// surveillant compare avec l'élève. Le QR lu par la douchette porte le numéro exact ; à la main, le numéro se compare sans espaces ni séparateurs.
/// </summary>
public static class VerificationCarteScolaire
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static VerdictCarte DepuisQr(string? saisie, DonneesVerificationCarte donnees)
    {
        if (CodeVerificationCarte.LireQr(saisie) is not { } lu)
        {
            return new VerdictCarte(EtatVerification.Illisible, "Code illisible",
                "Ce n'est pas le QR d'une carte de l'établissement. Scannez de nouveau, ou saisissez le numéro et le code imprimés sur la carte.");
        }

        if (string.IsNullOrEmpty(donnees.Cle)) return CleAbsente();
        if (!CodeVerificationCarte.Verifier(donnees.Cle, lu.Numero, lu.Code)) return Fausse(lu.Numero);

        var carte = donnees.Cartes.FirstOrDefault(c => c.Numero.Trim() == lu.Numero);
        return carte is null ? Inconnue(lu.Numero) : DepuisRegistre(carte, donnees);
    }

    public static VerdictCarte DepuisSaisie(string? numero, string? code, DonneesVerificationCarte donnees)
    {
        if (string.IsNullOrWhiteSpace(numero) || string.IsNullOrWhiteSpace(code))
        {
            return new VerdictCarte(EtatVerification.Illisible, "Saisie incomplète",
                "Saisissez le numéro de la carte (« N° … » sous la photo) et le code de contrôle (sous le QR).");
        }

        if (string.IsNullOrEmpty(donnees.Cle)) return CleAbsente();

        var cherche = CodeVerificationCarte.NormaliserNumero(numero);
        var carte = donnees.Cartes.FirstOrDefault(c => CodeVerificationCarte.NormaliserNumero(c.Numero) == cherche);
        if (carte is null) return Inconnue(numero.Trim());

        return CodeVerificationCarte.Verifier(donnees.Cle, carte.Numero, code) ? DepuisRegistre(carte, donnees) : Fausse(carte.Numero);
    }

    private static VerdictCarte DepuisRegistre(CarteScolaireLigne carte, DonneesVerificationCarte donnees)
    {
        var eleve = donnees.Eleves.FirstOrDefault(e => e.Id == carte.EleveId);
        var annee = donnees.Annees.FirstOrDefault(a => a.Id == carte.AnneeScolaireId);
        var inscription = donnees.Inscriptions.FirstOrDefault(i => i.EleveId == carte.EleveId && i.AnneeScolaireId == carte.AnneeScolaireId);
        var classe = inscription is null ? null : donnees.Classes.FirstOrDefault(c => c.Id == inscription.ClasseId)?.Nom;
        VerdictCarte Avec(EtatVerification etat, string titre, string message) =>
            new(etat, titre, message, carte.Numero, eleve, classe, annee?.Libelle);

        switch (carte.Statut)
        {
            case StatutCarteScolaire.Remplacee:
                var remplacante = donnees.Cartes
                    .Where(c => c.EleveId == carte.EleveId && c.AnneeScolaireId == carte.AnneeScolaireId && c.Rang > carte.Rang)
                    .OrderByDescending(c => c.Rang)
                    .FirstOrDefault();
                return Avec(EtatVerification.Remplacee, "Carte remplacée",
                    $"Cette carte a été remplacée{Le(carte.FinValiditeLe)}"
                    + (remplacante is null ? "." : $" par la carte n° {remplacante.Numero}.") + " Elle ne vaut plus : retenez-la.");
            case StatutCarteScolaire.Perdue:
                return Avec(EtatVerification.Perdue, "Carte déclarée perdue",
                    $"Cette carte a été déclarée perdue{Le(carte.FinValiditeLe)}. Elle ne vaut plus : retenez-la.");
        }

        var jour = donnees.Aujourdhui.Date;
        if (annee is not null && (jour < annee.DateDebut.Date || jour > annee.DateFin.Date))
        {
            return Avec(EtatVerification.AutreAnnee, "Carte d'une autre année",
                $"Cette carte est celle de l'année {annee.Libelle} : elle ne vaut pas pour l'année en cours.");
        }

        return Avec(EtatVerification.Valable, "Carte authentique",
            "Le code de contrôle est juste et la carte est valable. Comparez la photo et le nom ci-dessous avec l'élève qui la présente.");
    }

    private static VerdictCarte CleAbsente() => new(EtatVerification.CleAbsente, "Vérification impossible sur ce poste",
        "Ce poste n'a pas encore reçu la clé de vérification de l'établissement. Synchronisez, puis vérifiez de nouveau.");

    private static VerdictCarte Fausse(string numero) => new(EtatVerification.Fausse, "Carte fausse",
        "Le code de contrôle ne correspond pas au numéro : cette carte n'a pas été émise par l'établissement. Retenez-la et prévenez la direction.",
        numero);

    private static VerdictCarte Inconnue(string numero) => new(EtatVerification.Inconnue, "Carte absente de ce poste",
        $"Aucune carte n° {numero} dans le registre de ce poste. Si elle vient d'être établie sur un autre poste, synchronisez puis vérifiez de nouveau.",
        numero);

    private static string Le(DateTime? date) => date is { } d ? $" le {d.ToLocalTime().ToString("d MMMM yyyy", Francais)}" : string.Empty;
}

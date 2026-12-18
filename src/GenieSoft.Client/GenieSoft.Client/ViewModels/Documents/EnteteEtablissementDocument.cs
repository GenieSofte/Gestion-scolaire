using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>L'en-tête de l'établissement, le même sur tous les documents officiels (bulletin, reçu de paiement, certificat de scolarité :
/// RAPPORT.md §124) : logo, pays, coordonnées, nom de l'école et année scolaire. Tout vient de l'identité de l'établissement
/// (Paramètres › Identité) : plus aucun nom ni adresse écrit en dur dans une page. Fonction pure.</summary>
public static class EnteteEtablissementDocument
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    /// <param name="anneeScolaire">« 2026-2027 » ; « — » quand l'année n'est pas connue.</param>
    /// <param name="lignesEntete">Les lignes du modèle de bulletin (organisme de tutelle…) ; aucune pour un reçu ou un certificat.</param>
    public static EnteteDocumentBulletin Construire(EtablissementApiDto e, string anneeScolaire, IReadOnlyList<string>? lignesEntete = null)
    {
        var details = new[]
            {
                Texte(e.Ville), Texte(e.Region),
                Texte(e.Telephone) is { } tel ? $"Tél. {tel}" : null,
                Texte(e.Email),
                Texte(e.NumeroAgrement) is { } numeroAgrement ? $"Agrément n° {numeroAgrement}" : null,
            }
            .Where(t => t is not null)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        // Mentions officielles de l'école (RAPPORT.md §127.10) : plus aucun pays écrit en dur. Le ministère de l'enseignement général
        // ouvre la ligne de tutelle des documents généraux ; celui de l'enseignement professionnel, les lignes du bulletin professionnel.
        var intitule = Texte(e.IntituleEtat)?.ToUpper(Francais) ?? string.Empty;
        var direction = Texte(e.DirectionRegionale);
        var ministere = Texte(e.MinistereGeneral) ?? Texte(e.MinistereProfessionnel);
        var tutelle = new[] { ministere, direction }.Where(t => t is not null);
        var lignesOfficielles = new[] { intitule.Length > 0 ? intitule : null, Texte(e.MinistereProfessionnel) ?? Texte(e.MinistereGeneral), direction }
            .Where(t => t is not null)
            .Select(t => t!)
            .ToList();
        var agrement = Texte(e.NumeroAgrement) is { } numero ? $"Agrément n° {numero}" : string.Empty;

        // Bulletin (RAPPORT.md §238) : une information par ligne — le lieu (« Mirriah, Zinder », la ville seule si c'est aussi la
        // région), le téléphone, l'e-mail, l'agrément.
        var lieu = string.Join(", ", new[] { Texte(e.Ville), Texte(e.Region) }.Where(t => t is not null).Distinct(StringComparer.OrdinalIgnoreCase));
        var coordonnees = new[] { lieu, Texte(e.Telephone) is { } telephone ? $"Tél. {telephone}" : string.Empty, Texte(e.Email) ?? string.Empty, agrement }
            .Where(t => t.Length > 0)
            .ToList();

        return new EnteteDocumentBulletin(
            Texte(e.LogoUrl),
            intitule,
            string.Join("  ·  ", details),
            e.Nom.Trim().ToUpper(Francais),
            anneeScolaire,
            lignesEntete,
            agrement,
            Texte(e.DeviseNationale) ?? string.Empty,
            string.Join("  ·  ", tutelle),
            lignesOfficielles,
            ministere ?? string.Empty,
            direction ?? string.Empty,
            coordonnees);
    }

    /// <summary>« Fait à Niamey, le 23/10/2026 » ; « Fait le … » quand la ville de l'établissement n'est pas renseignée.</summary>
    public static string FaitA(EtablissementApiDto e, string date) =>
        Texte(e.Ville) is { } ville ? $"Fait à {ville}, le {date}" : $"Fait le {date}";

    /// <summary>Le signataire de l'établissement : sa fonction (« Le Chef d'établissement » à défaut) et son nom (vide à défaut).</summary>
    public static (string Fonction, string Nom) Signataire(EtablissementApiDto e) =>
        (Texte(e.FonctionSignataire) ?? "Le Chef d'établissement", Texte(e.NomSignataire) ?? string.Empty);

    /// <summary>Le texte rogné, ou null s'il est vide.</summary>
    public static string? Texte(string? valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
}

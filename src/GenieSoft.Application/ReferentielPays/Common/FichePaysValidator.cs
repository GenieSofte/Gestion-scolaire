using System.Linq.Expressions;
using System.Text.RegularExpressions;
using FluentValidation;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Application.ReferentielPays.Common;

/// <summary>Contrôle de la fiche saisie dans le dashboard, avec un message clair par champ : les erreurs de validation sont
/// renvoyées telles quelles, toutes ensemble, alors qu'une erreur du domaine ne l'est pas. Les règles sont celles de
/// <see cref="Pays"/>, qui reste le dernier rempart.</summary>
public sealed class FichePaysValidator : AbstractValidator<FichePays>
{
    private static readonly Regex FormatCouleur = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

    public FichePaysValidator()
    {
        Obligatoire(f => f.Nom, Pays.LongueurNom, "Le nom du pays est obligatoire.", "Le nom du pays");
        Obligatoire(f => f.IntituleEtat, Pays.LongueurIntituleEtat,
            "L'intitulé officiel de l'État est obligatoire (ex. « République du Niger ») : il ouvre l'en-tête des documents officiels.",
            "L'intitulé officiel de l'État");
        Facultatif(f => f.DeviseNationale, Pays.LongueurDeviseNationale, "La devise nationale");
        Obligatoire(f => f.MinistereEducation, Pays.LongueurMinistere,
            "Le ministère de l'enseignement général est obligatoire.", "Le ministère de l'enseignement général");
        Facultatif(f => f.MinistereEnseignementProfessionnel, Pays.LongueurMinistere, "Le ministère de l'enseignement professionnel");
        Facultatif(f => f.LibelleDirectionRegionale, Pays.LongueurLibelleDirectionRegionale, "Le sigle de la direction régionale");
        Obligatoire(f => f.Devise, Pays.LongueurDevise, "La monnaie est obligatoire (ex. XOF).", "La monnaie");
        Obligatoire(f => f.LangueOfficielle, Pays.LongueurLangueOfficielle, "La langue officielle est obligatoire.", "La langue officielle");
        Facultatif(f => f.OrganismeExamens, Pays.LongueurOrganismeExamens, "L'organisme d'examens");

        RuleFor(f => f.CouleursDrapeau)
            .Must(CouleursValides)
            .When(f => !string.IsNullOrWhiteSpace(f.CouleursDrapeau))
            .WithMessage("Les couleurs du drapeau s'écrivent « #RRGGBB », une à trois, séparées par « ; » (ex. #E05206;#FFFFFF;#0DB02B).");

        RuleFor(f => f.Regions)
            .Must(r => Nettoyer(r).Count <= Pays.NombreRegionsMax)
            .WithMessage($"Un pays ne peut pas avoir plus de {Pays.NombreRegionsMax} régions.");
        RuleForEach(f => f.Regions)
            .Must(r => (r ?? string.Empty).Trim().Length <= Pays.LongueurRegion)
            .WithMessage((_, r) => $"La région « {Abreger(r)} » ne peut pas dépasser {Pays.LongueurRegion} caractères.");
        RuleFor(f => f.Regions)
            .Must(r => Doublon(r) is null)
            .WithMessage(f => $"La région « {Doublon(f.Regions)} » figure plusieurs fois dans la liste.");
    }

    private void Obligatoire(Expression<Func<FichePays, string?>> champ, int max, string messageVide, string libelle)
    {
        RuleFor(champ).NotEmpty().WithMessage(messageVide);
        Facultatif(champ, max, libelle);
    }

    private void Facultatif(Expression<Func<FichePays, string?>> champ, int max, string libelle) =>
        RuleFor(champ)
            .Must(v => v is null || v.Trim().Length <= max)
            .WithMessage($"{libelle} ne peut pas dépasser {max} caractères.");

    private static bool CouleursValides(string? couleurs)
    {
        var liste = (couleurs ?? string.Empty).Split(Pays.SeparateurCouleurs, StringSplitOptions.TrimEntries);
        return liste.Length <= Pays.NombreCouleursMax && liste.All(c => FormatCouleur.IsMatch(c));
    }

    private static List<string> Nettoyer(IReadOnlyList<string>? regions) =>
        (regions ?? []).Select(r => (r ?? string.Empty).Trim()).Where(r => r.Length > 0).ToList();

    private static string? Doublon(IReadOnlyList<string>? regions) =>
        Nettoyer(regions).GroupBy(r => r, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault(g => g.Count() > 1)?.Key;

    private static string Abreger(string? region)
    {
        var texte = (region ?? string.Empty).Trim();
        return texte.Length <= 20 ? texte : $"{texte[..20]}…";
    }
}

using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using GenieSoft.Application.CartesScolaires.Queries.VerifierCartePublique;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Api.Services;

/// <summary>La page HTML de la vérification publique d'une carte (RAPPORT.md §232), d'après la maquette
/// docs/maquettes/2026-12-15-carte-v2-6-verification-telephone.png. Ni script ni ressource externe : photo et logo sont dans la page.
/// Tout texte venu de la base passe par <see cref="Texte"/>.</summary>
public static partial class PageVerificationCarte
{
    /// <summary>Rien d'autre que la page elle-même : ni script, ni ressource externe, ni formulaire, ni cadre.</summary>
    public const string PolitiqueContenu =
        "default-src 'none'; img-src data:; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

    // shortcut: un logo plus lourd (rare : le poste le ramène à 512 px) laisse place aux initiales pour garder la page légère sur réseau
    // mobile ; servir le logo par une route mise en cache si des écoles en ont de plus lourds.
    private const int LogoMaxCaracteres = 400_000;

    private const string Coche =
        """<svg viewBox="0 0 24 24" width="28" height="28"><path d="M5 12.5l4.5 4.5L19 7.5" fill="none" stroke="#fff" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/></svg>""";

    private const string Croix =
        """<svg viewBox="0 0 24 24" width="24" height="24"><path d="M6 6l12 12M18 6L6 18" fill="none" stroke="#fff" stroke-width="3" stroke-linecap="round"/></svg>""";

    /// <summary>La page du verdict.</summary>
    public static string Html(CartePubliqueDto carte)
    {
        var (couleur, icone, titre, sousTitre) = carte.Etat switch
        {
            EtatCartePublique.Valide => ("valide", Coche, "Carte valide", $"Année scolaire {Annee(carte.Annee)}"),
            EtatCartePublique.Annulee => ("rouge", Croix, "Carte annulée",
                "Remplacée, déclarée perdue, ou l'élève a quitté l'établissement. Ne l'acceptez pas."),
            EtatCartePublique.Expiree => ("rouge", Croix, "Carte expirée", $"Elle était valable pour l'année {Annee(carte.Annee)}."),
            _ => ("ambre", "?", "Carte introuvable",
                carte.Ecole is null ? "Aucune carte ne porte ce code." : "Aucune carte de cet établissement ne porte ce code."),
        };
        var corps = carte.Etat switch
        {
            EtatCartePublique.Valide => Eleve(carte),
            EtatCartePublique.Introuvable =>
                "<div class=\"boite\">Si la carte vient d'être imprimée, réessayez plus tard&nbsp;: l'école ne l'a peut-être pas encore envoyée. "
                + "<strong>Sinon, cette carte n'est peut-être pas authentique.</strong></div>",
            // Plus valable : ni photo ni nom, pour qu'une carte perdue n'expose pas son porteur ; seulement qui appeler.
            _ => "<div class=\"boite\">Pour protéger l'élève, cette page n'affiche ni photo ni nom quand la carte n'est plus valable."
                + (string.IsNullOrWhiteSpace(carte.Ecole?.Telephone) ? "" : $"<br><strong>Établissement&nbsp;:</strong> {Texte(carte.Ecole.Telephone)}")
                + "</div>",
        };
        var verifiee = carte.VerifieeLe.ToString("dd/MM/yyyy 'à' HH:mm:ss", CultureInfo.InvariantCulture);
        var code = carte.Code is null
            ? ""
            : $"<p class=\"code\">Code de la carte <b>{Texte(CodeVerificationCarte.Afficher(carte.Code))}</b></p>";

        return Page(titre, $"""
            {(carte.Ecole is null ? "" : Entete(carte.Ecole))}
            <section class="statut {couleur}"><span class="icone" aria-hidden="true">{icone}</span><div><h1>{titre}</h1><p>{sousTitre}</p></div></section>
            {corps}
            <p class="verifiee"><span class="point" aria-hidden="true"></span>Vérifiée le {verifiee}</p>
            {code}
            """);
    }

    /// <summary>La page d'une panne ou d'un refus pour trop de demandes.</summary>
    public static string Indisponible() => Page("Vérification indisponible",
        "<section class=\"statut ambre\"><span class=\"icone\" aria-hidden=\"true\">?</span><div><h1>Vérification indisponible pour le moment</h1>"
        + "<p>Réessayez dans quelques minutes.</p></div></section>");

    private static string Eleve(CartePubliqueDto carte)
    {
        var avecPhoto = carte.Photo is { Length: > 0 };
        var photo = avecPhoto
            ? $"<img class=\"photo\" src=\"data:image/jpeg;base64,{Convert.ToBase64String(carte.Photo!)}\" alt=\"Photo de l'élève\">"
            : "<div class=\"photo vide\">Pas de photo enregistrée</div>";
        var consigne = avecPhoto ? "<p class=\"consigne\">Comparez la photo avec la personne qui présente la carte.</p>" : "";
        return $"""
            <div class="eleve">
            {photo}
            <p class="nom">{Texte(carte.Nom?.ToUpperInvariant())}</p>
            <p class="prenoms">{Texte(carte.Prenoms)}</p>
            <p class="classe">Classe&nbsp;: {Classe(carte.Classe ?? "")}</p>
            {consigne}
            </div>
            """;
    }

    private static string Entete(EcoleCarteLue ecole)
    {
        var logo = ecole.Logo is { Length: <= LogoMaxCaracteres } image && LogoImage().IsMatch(image)
            ? $"<img class=\"logo\" src=\"{image}\" alt=\"\">"
            : $"<span class=\"logo initiales\" aria-hidden=\"true\">{Texte(Initiales(ecole.Nom))}</span>";
        var ville = string.IsNullOrWhiteSpace(ecole.Ville) ? "" : $"<span class=\"ville\">{Texte(ecole.Ville)}</span>";
        return $"<header class=\"ecole\">{logo}<div><strong>{Texte(ecole.Nom)}</strong>{ville}</div></header>";
    }

    private static string Initiales(string nom)
    {
        var mots = nom.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var initiales = string.Concat(mots.Where(m => char.IsUpper(m[0])).Take(2).Select(m => m[0]));
        return initiales.Length > 0 ? initiales : mots.FirstOrDefault()?[..1].ToUpperInvariant() ?? "";
    }

    /// <summary>« 4e B » s'affiche 4ᵉ B, comme sur la maquette.</summary>
    private static string Classe(string classe)
    {
        var rang = RangClasse().Match(classe);
        if (!rang.Success) return Texte(classe);
        var suffixe = rang.Groups[2].Value switch { "ème" => "e", "ère" => "re", var s => s };
        return $"{rang.Groups[1].Value}<sup>{suffixe}</sup>{Texte(classe[rang.Length..])}";
    }

    /// <summary>« 2026-2027 » s'affiche 2026 – 2027, sans coupure de ligne.</summary>
    private static string Annee(string? annee) => Texte(DeuxAnnees().Replace(annee ?? "", "$1\u00A0–\u00A0$2"));

    private static string Texte(string? valeur) => WebUtility.HtmlEncode(valeur ?? string.Empty);

    [GeneratedRegex("^data:image/(png|jpeg|webp);base64,[A-Za-z0-9+/]+=*$")]
    private static partial Regex LogoImage();

    [GeneratedRegex(@"^(\d+)(ème|ère|er|re|e)\b")]
    private static partial Regex RangClasse();

    [GeneratedRegex(@"^\s*(\d{4})\s*[-–/]\s*(\d{4})\s*$")]
    private static partial Regex DeuxAnnees();

    private static string Page(string titre, string contenu) => $"""
        <!DOCTYPE html>
        <html lang="fr">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="robots" content="noindex, nofollow">
        <title>{titre} · GénieSchool</title>
        <style>{Style}</style>
        </head>
        <body>
        <main>
        {contenu}
        </main>
        <footer>Vérification officielle GénieSchool · aucune application nécessaire</footer>
        </body>
        </html>
        """;

    private const string Style = """
        *{box-sizing:border-box;margin:0}
        html{-webkit-text-size-adjust:100%}
        body{min-height:100vh;display:flex;flex-direction:column;background:#faf8f4;color:#1f1f1d;font:16px/1.45 system-ui,-apple-system,"Segoe UI",Roboto,"Noto Sans",Arial,sans-serif}
        main{flex:1;width:100%;max-width:440px;margin:0 auto;padding:18px 16px 28px}
        .ecole{display:flex;align-items:center;gap:12px;margin-bottom:16px}
        .logo{flex:none;width:52px;height:52px;padding:4px;border:1px solid #e3dfd7;border-radius:10px;background:#fff;object-fit:contain}
        .initiales{display:flex;align-items:center;justify-content:center;color:#23573d;font-weight:700;font-size:18px}
        .ecole strong{display:block;font-size:17px;line-height:1.25}
        .ville{display:block;color:#6b6862;font-size:14px}
        .statut{display:flex;align-items:center;gap:14px;padding:16px;border-radius:14px}
        .icone{flex:none;display:flex;align-items:center;justify-content:center;width:52px;height:52px;border-radius:50%;color:#fff;font-size:24px;font-weight:700}
        h1{font-size:26px;line-height:1.15;font-weight:600}
        .statut p{margin-top:4px;font-size:15px}
        .valide{background:#e2f1e8;color:#2c6a4b}.valide .icone{background:#2c6a4b}.valide h1{color:#1f573c}
        .rouge{background:#f8e3e3;color:#a2282b}.rouge .icone{background:#a2282b}.rouge h1{color:#8d1c1f}
        .ambre{background:#f6ecdb;color:#85561f}.ambre .icone{background:#8a5a21}.ambre h1{color:#6d4313}
        .boite{margin-top:16px;padding:16px;border:1px solid #e3dfd7;border-radius:14px;background:#fff;font-size:15px}
        .eleve{margin-top:20px;text-align:center}
        .photo{display:block;width:150px;height:200px;margin:0 auto 14px;border-radius:12px;object-fit:cover;box-shadow:0 2px 10px rgba(0,0,0,.15)}
        .vide{display:flex;align-items:center;justify-content:center;padding:12px;background:#efece6;color:#6b6862;font-size:14px;box-shadow:none}
        .nom{font-size:24px;font-weight:700;letter-spacing:.02em;line-height:1.2}
        .prenoms{font-size:19px}
        .classe{margin-top:4px;color:#5e5b55}
        .consigne{margin-top:12px;color:#5e5b55;font-size:14px}
        .verifiee{margin-top:20px;text-align:center;font-size:15px}
        .point{display:inline-block;width:10px;height:10px;margin-right:8px;border-radius:50%;background:#2c6a4b;box-shadow:0 0 0 3px #d5e9dd}
        .code{margin-top:8px;text-align:center;color:#5e5b55;font-size:15px}
        .code b{margin-left:6px;color:#1f1f1d;font-size:17px;letter-spacing:.12em}
        footer{padding:14px 16px;border-top:1px solid #e3dfd7;text-align:center;color:#6b6862;font-size:13px}
        """;
}

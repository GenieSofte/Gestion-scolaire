using System.Collections.Generic;
using System.Linq;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Comment les cartes d'une classe sont posées dans le PDF (RAPPORT.md §127.6-C) : une carte par page au format CR80 (imprimante à cartes),
/// ou dix cartes par feuille A4 avec traits de coupe (imprimante de bureau).</summary>
public enum DispositionCartes
{
    UneParPage,
    PlancheA4,
}

/// <summary>L'export des cartes d'une classe ou d'une sélection (RAPPORT.md §127.6-F, lot 3) : PDF (une carte par page ou planche A4) ou images PNG
/// dans un ZIP. <paramref name="Groupe"/> : « 4e B », ou « la sélection » pour des élèves cochés dans la liste.</summary>
public sealed record ExportCartesScolaires(
    FormatExportBulletin Format,
    DispositionCartes Disposition,
    IReadOnlyList<DocumentCarteScolaire> Cartes,
    string NomFichier,
    string Titre,
    string Groupe)
{
    /// <summary>Dix cartes au plus par feuille A4 : 2 colonnes de 5.</summary>
    public const int CartesParPlanche = 10;

    public string Extension => Format == FormatExportBulletin.Archive ? "zip" : "pdf";

    /// <summary>Les feuilles de la planche, dix cartes au plus chacune, dans l'ordre de la liste.</summary>
    public IReadOnlyList<IReadOnlyList<DocumentCarteScolaire>> Planches =>
        Cartes.Chunk(CartesParPlanche).Select(p => (IReadOnlyList<DocumentCarteScolaire>)p).ToList();

    /// <summary>« Les 42 cartes de 4e B sont enregistrées : … », « La carte de … est enregistrée : … », « 42 images enregistrées dans … ».</summary>
    public string MessageConfirmation(string nomFichier) => Format == FormatExportBulletin.Archive
        ? $"{Cartes.Count} image{(Cartes.Count > 1 ? "s enregistrées" : " enregistrée")} dans {nomFichier}."
        : $"{Sujet} {(Cartes.Count > 1 ? "sont enregistrées" : "est enregistrée")} : {nomFichier}.";

    /// <summary>L'impression d'une carte demande l'échelle exacte : réduite à la page, elle n'aurait plus le format CR80. La planche dit son nombre de
    /// feuilles et renvoie à son trait de contrôle de 5 cm (§233).</summary>
    public string MessageImpression()
    {
        var ouvertes = $"{Sujet} {(Cartes.Count > 1 ? "sont ouvertes" : "est ouverte")} dans votre lecteur PDF";
        if (Disposition != DispositionCartes.PlancheA4) return $"{ouvertes} : imprimez à 100 %, sans « Ajuster à la page ».";

        var feuilles = Planches.Count;
        return $"{ouvertes} sur {feuilles} feuille{(feuilles > 1 ? "s" : string.Empty)} A4 : imprimez en « Taille réelle » (100 %), "
               + "puis vérifiez que le trait du bas mesure 5 cm.";
    }

    private string Sujet => Cartes.Count == 1 ? $"La carte de {Cartes[0].NomEleve}" : $"Les {Cartes.Count} cartes de {Groupe}";
}

public static class ExportsCartesScolaires
{
    /// <summary>L'export des <paramref name="cartes"/> ; <paramref name="classe"/> null pour une sélection d'élèves de plusieurs classes.</summary>
    public static ExportCartesScolaires Pour(
        FormatExportBulletin format, DispositionCartes disposition, IReadOnlyList<DocumentCarteScolaire> cartes, string? classe)
    {
        var annee = cartes.Count > 0 ? cartes[0].AnneeScolaire : string.Empty;
        var planche = format != FormatExportBulletin.Archive && disposition == DispositionCartes.PlancheA4;
        var nom = $"{(planche ? "planche " : string.Empty)}cartes scolaires {classe ?? "selection"} {annee}";
        return new ExportCartesScolaires(
            format,
            disposition,
            cartes,
            ExportDocuments.NommerFichier(nom, format == FormatExportBulletin.Archive ? "zip" : "pdf"),
            $"Cartes d'identité scolaires — {classe ?? "sélection"} — {annee}",
            classe ?? "la sélection");
    }
}

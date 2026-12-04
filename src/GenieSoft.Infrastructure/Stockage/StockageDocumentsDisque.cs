using System.Text.RegularExpressions;
using GenieSoft.Domain.Interfaces;
using Microsoft.Extensions.Configuration;

namespace GenieSoft.Infrastructure.Stockage;

/// <summary>Travail 13c : fichiers dans « Stockage:Dossier » (un disque persistant sur l'hébergeur, compris dans les sauvegardes),
/// rangés par école : {école}/{empreinte}.bin. Un fichier déjà présent n'est pas réécrit (même contenu = même nom).</summary>
public sealed partial class StockageDocumentsDisque(IConfiguration configuration) : IStockageDocuments
{
    private readonly string? _dossier = string.IsNullOrWhiteSpace(configuration["Stockage:Dossier"]) ? null : Path.GetFullPath(configuration["Stockage:Dossier"]!);

    [GeneratedRegex("^[0-9a-f]{32}/[0-9a-f]{64}\\.bin$")]
    private static partial Regex FormeCle();

    public bool EstActif => _dossier is not null;

    public async Task<string> EcrireAsync(Guid etablissementId, string empreinte, byte[] contenu, CancellationToken ct)
    {
        var cle = $"{etablissementId:N}/{empreinte.ToLowerInvariant()}.bin";
        var chemin = Chemin(cle);
        if (File.Exists(chemin)) return cle; // déjà stocké pour cette école : pas de doublon
        Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
        var partiel = chemin + "." + Guid.NewGuid().ToString("N") + ".partiel";
        await File.WriteAllBytesAsync(partiel, contenu, ct);
        File.Move(partiel, chemin, overwrite: true); // jamais un fichier à moitié écrit sous son vrai nom
        return cle;
    }

    public Task<byte[]> LireAsync(string cle, CancellationToken ct) => File.ReadAllBytesAsync(Chemin(cle), ct);

    private string Chemin(string cle)
    {
        if (_dossier is null) throw new InvalidOperationException("Stockage de fichiers non configuré.");
        if (!FormeCle().IsMatch(cle)) throw new InvalidOperationException("Clé de stockage invalide."); // aucun chemin arbitraire
        return Path.Combine(_dossier, cle.Replace('/', Path.DirectorySeparatorChar));
    }
}

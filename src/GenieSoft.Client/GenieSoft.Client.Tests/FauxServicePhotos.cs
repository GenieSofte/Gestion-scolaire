using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Tests;

/// <summary>Photos des élèves en mémoire (RAPPORT.md §127.6, lot 5) : <paramref name="photo"/> donne la photo (data URI ou chemin) de chaque élève ;
/// une photo choisie devient <see cref="Preparee"/> ; les enregistrements sont gardés pour les vérifier.</summary>
internal class FauxServicePhotos(Func<Guid, string?>? photo = null) : IServicePhotoEleve
{
    public static readonly byte[] Preparee = [0xFF, 0xD8, 0xFF, 0x01];

    public List<(Guid EleveId, byte[] Jpeg)> Enregistrements { get; } = [];
    public Exception? EchecEnregistrement { get; set; }

    /// <summary>Le refus de la normalisation pour ce nom de fichier, ou null s'il est accepté.</summary>
    public Func<string, string?>? Refus { get; set; }

    public Task<byte[]> PreparerAsync(Stream contenu, string nomFichierOriginal, CancellationToken ct) =>
        Refus?.Invoke(nomFichierOriginal) is { } refus ? Task.FromException<byte[]>(new PhotoInvalideException(refus)) : Task.FromResult(Preparee);

    public Task EnregistrerAsync(Guid eleveId, byte[] jpeg, CancellationToken ct)
    {
        if (EchecEnregistrement is { } echec) return Task.FromException(echec);
        Enregistrements.Add((eleveId, jpeg));
        return Task.CompletedTask;
    }

    public Task RetirerAsync(Guid eleveId, CancellationToken ct) => Task.CompletedTask;

    public Task<string?> ObtenirAsync(Guid eleveId, CancellationToken ct) => Task.FromResult(photo?.Invoke(eleveId));

    public Task<IReadOnlyDictionary<Guid, string>> ObtenirPlusieursAsync(IReadOnlyCollection<Guid> elevesIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<Guid, string>>(elevesIds
            .Select(id => (Id: id, Photo: photo?.Invoke(id)))
            .Where(x => x.Photo is not null)
            .ToDictionary(x => x.Id, x => x.Photo!));

    public Task<int> ReprendreFichiersAsync(CancellationToken ct) => Task.FromResult(0);
}

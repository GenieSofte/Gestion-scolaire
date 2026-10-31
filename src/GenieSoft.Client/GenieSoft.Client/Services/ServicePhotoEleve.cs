using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Photos des élèves dans la base SQLCipher du poste (RAPPORT.md §127.6, lot 5), jamais dans un fichier en clair. Le serveur revalide au push
/// l'image, l'unicité par élève et, pour un remplacement ou un retrait, le droit <c>eleve.modifier</c> (PousserChangementsHandler).</summary>
public sealed class ServicePhotoEleve : IServicePhotoEleve
{
    private const string NomDossier = "photos";
    private const string MessageRefus = "Vous n'avez pas le droit de modifier la fiche de cet élève, donc ni de changer ni de retirer sa photo.";

    private readonly string _dossierPhotos;

    public ServicePhotoEleve() : this(DossierDonneesLocal.Resoudre())
    {
    }

    public ServicePhotoEleve(string dossierDonnees) => _dossierPhotos = Path.Combine(dossierDonnees, NomDossier);

    public static string DataUri(byte[] jpeg) => $"data:image/jpeg;base64,{Convert.ToBase64String(jpeg)}";

    public async Task<byte[]> PreparerAsync(Stream contenu, string nomFichierOriginal, CancellationToken ct)
    {
        using var tampon = new MemoryStream();
        var lu = new byte[81920];
        int n;
        while ((n = await contenu.ReadAsync(lu, ct)) > 0)
        {
            if (tampon.Length + n > TraitementPhotoEleve.TailleMaxOctets)
                throw new PhotoInvalideException("La photo dépasse la taille maximale de 5 Mo.");
            tampon.Write(lu, 0, n);
        }

        var resultat = TraitementPhotoEleve.Traiter(tampon.ToArray());
        return resultat.Jpeg ?? throw new PhotoInvalideException(
            resultat.Erreur?.Replace("Ce fichier", $"« {nomFichierOriginal} »") ?? $"« {nomFichierOriginal} » n'est pas une photo valide.");
    }

    public async Task EnregistrerAsync(Guid eleveId, byte[] jpeg, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        await EnregistrerAsync(contexte, eleveId, jpeg, ct);
        await contexte.SaveChangesAsync(ct);
    }

    private static async Task EnregistrerAsync(GenieSoftLocalDbContext contexte, Guid eleveId, byte[] jpeg, CancellationToken ct)
    {
        var maintenant = DateTime.UtcNow;
        var existante = await Actives(contexte).Where(p => p.EleveId == eleveId).OrderByDescending(p => p.DeposeLe).FirstOrDefaultAsync(ct);
        if (existante is null)
        {
            contexte.PhotosEleves.Add(PhotoEleve.Deposer(ConfigurationClient.Actuelle.EtablissementId, eleveId, jpeg, SessionUtilisateur.UtilisateurId, maintenant));
            return;
        }

        GardeDroits.Exiger(CodesPermission.EleveModifier, MessageRefus);
        existante.Remplacer(jpeg, SessionUtilisateur.UtilisateurId, maintenant);
    }

    public async Task RetirerAsync(Guid eleveId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EleveModifier, MessageRefus);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var maintenant = DateTime.UtcNow;
        foreach (var photo in await Actives(contexte).Where(p => p.EleveId == eleveId).ToListAsync(ct))
            photo.Retirer(SessionUtilisateur.UtilisateurId, maintenant);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task<string?> ObtenirAsync(Guid eleveId, CancellationToken ct)
    {
        var photos = await ObtenirPlusieursAsync([eleveId], ct);
        return photos.TryGetValue(eleveId, out var photo) ? photo : null;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> ObtenirPlusieursAsync(IReadOnlyCollection<Guid> elevesIds, CancellationToken ct)
    {
        if (elevesIds.Count == 0) return new Dictionary<Guid, string>();

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var photos = await Actives(contexte).AsNoTracking()
            .Where(p => elevesIds.Contains(p.EleveId))
            .Select(p => new { p.EleveId, p.DeposeLe, p.Contenu })
            .ToListAsync(ct);

        // Une seule photo par élève (deux postes hors ligne ont pu en prendre une chacun avant que le serveur ne tranche) : la plus récente.
        return photos.GroupBy(p => p.EleveId).ToDictionary(g => g.Key, g => DataUri(g.OrderByDescending(p => p.DeposeLe).First().Contenu));
    }

    public async Task<int> ReprendreFichiersAsync(CancellationToken ct)
    {
        if (!Directory.Exists(_dossierPhotos)) return 0;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var eleves = await contexte.Eleves.AsNoTracking()
            .Where(e => e.EtablissementId == etablissementId && e.PhotoNomFichier != null)
            .Select(e => new { e.Id, e.PhotoNomFichier })
            .ToListAsync(ct);
        var dejaEnBase = (await Actives(contexte).Select(p => p.EleveId).ToListAsync(ct)).ToHashSet();

        var reprises = 0;
        var aSupprimer = new List<string>();
        foreach (var eleve in eleves)
        {
            if (CheminSur(eleve.PhotoNomFichier) is not { } chemin) continue;
            if (!dejaEnBase.Contains(eleve.Id))
            {
                var resultat = TraitementPhotoEleve.Traiter(await File.ReadAllBytesAsync(chemin, ct));
                if (resultat.Jpeg is null) continue; // fichier illisible : laissé en place, l'élève apparaît « Sans photo »
                contexte.PhotosEleves.Add(PhotoEleve.Deposer(etablissementId, eleve.Id, resultat.Jpeg, null, DateTime.UtcNow));
                dejaEnBase.Add(eleve.Id);
                reprises++;
            }

            aSupprimer.Add(chemin);
        }

        await contexte.SaveChangesAsync(ct);

        // Supprimés seulement une fois la base écrite : une coupure entre les deux laisse au pire un fichier repris deux fois, jamais une photo perdue.
        foreach (var chemin in aSupprimer)
        {
            try { File.Delete(chemin); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        return reprises;
    }

    private static IQueryable<PhotoEleve> Actives(GenieSoftLocalDbContext contexte)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        return contexte.PhotosEleves.Where(p => p.EtablissementId == etablissementId && !p.EstSupprime);
    }

    /// <summary>Rejette tout nom contenant un séparateur de chemin ou « .. » avant le Path.Combine (RAPPORT.md §39.13) : la valeur arrive aussi par
    /// synchronisation depuis un autre poste. AUDIT W14 : aussi « : » (formes Windows « C:x » et flux NTFS « nom:flux »), et tout nom qui n'est
    /// pas déjà un simple nom de fichier.</summary>
    private string? CheminSur(string? nomFichier)
    {
        if (string.IsNullOrWhiteSpace(nomFichier) || nomFichier.Contains('/') || nomFichier.Contains('\\') || nomFichier.Contains("..")
            || nomFichier.Contains(':') || Path.GetFileName(nomFichier) != nomFichier)
            return null;

        var chemin = Path.Combine(_dossierPhotos, nomFichier);
        return File.Exists(chemin) ? chemin : null;
    }
}

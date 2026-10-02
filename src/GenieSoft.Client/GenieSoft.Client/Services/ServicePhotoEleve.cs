using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

public sealed class ServicePhotoEleve : IServicePhotoEleve
{
    /// <summary>Même limite que le texte affiché à l'écran
    /// ("JPG ou PNG, 5 Mo maximum", ElevesNouveauView.axaml).</summary>
    private const long TailleMaxOctets = 5 * 1024 * 1024;
    private const string NomDossier = "photos";
    private const int TailleTamponCopie = 81920;

    private readonly string _dossierPhotos;

    public ServicePhotoEleve() : this(DossierDonneesLocal.Resoudre())
    {
    }

    public ServicePhotoEleve(string dossierDonnees) => _dossierPhotos = Path.Combine(dossierDonnees, NomDossier);

    public async Task<string> EnregistrerAsync(Stream contenu, string nomFichierOriginal, CancellationToken ct)
    {
        using var tampon = new MemoryStream();
        var depasseLaLimite = await CopierAvecLimiteAsync(contenu, tampon, TailleMaxOctets, ct);
        if (depasseLaLimite)
            throw new PhotoInvalideException("La photo dépasse la taille maximale de 5 Mo.");

        var octets = tampon.ToArray();
        var extension = DetecterExtension(octets)
            ?? throw new PhotoInvalideException($"« {nomFichierOriginal} » n'est pas une image JPG ou PNG valide.");

        Directory.CreateDirectory(_dossierPhotos);
        var nomFichier = $"{Guid.NewGuid():N}{extension}";
        await File.WriteAllBytesAsync(Path.Combine(_dossierPhotos, nomFichier), octets, ct);

        return nomFichier;
    }

    /// <summary>Rejette tout <paramref name="nomFichier"/> contenant un
    /// séparateur de chemin ou "..", avant même le Path.Combine (RAPPORT.md
    /// §39.13, défense en profondeur) : cette valeur arrive aussi par
    /// synchronisation depuis un autre poste (Eleve.PhotoNomFichier se
    /// synchronise comme un champ scalaire ordinaire), donc rien ne garantit
    /// qu'elle a toujours été produite par EnregistrerAsync ci-dessus — un
    /// nom falsifié du type "../../.ssh/id_rsa" ne doit jamais atteindre
    /// Path.Combine, même si rien n'exploite cette hypothèse aujourd'hui.</summary>
    public string? ResoudreChemin(string? nomFichier)
    {
        if (string.IsNullOrWhiteSpace(nomFichier))
            return null;
        if (nomFichier.Contains('/') || nomFichier.Contains('\\') || nomFichier.Contains(".."))
            return null;

        var chemin = Path.Combine(_dossierPhotos, nomFichier);
        return File.Exists(chemin) ? chemin : null;
    }

    /// <summary>Copie par blocs sans jamais dépasser <paramref name="limite"/>
    /// + 1 octet en mémoire — une photo malicieusement énorme est rejetée
    /// avant d'être intégralement bufferisée, pas après.</summary>
    private static async Task<bool> CopierAvecLimiteAsync(Stream source, MemoryStream destination, long limite, CancellationToken ct)
    {
        var tampon = new byte[TailleTamponCopie];
        long total = 0;
        int lus;
        while ((lus = await source.ReadAsync(tampon.AsMemory(0, tampon.Length), ct)) > 0)
        {
            total += lus;
            if (total > limite)
                return true;

            await destination.WriteAsync(tampon.AsMemory(0, lus), ct);
        }

        return false;
    }

    /// <summary>Détecte le vrai format par signature binaire (magic bytes),
    /// jamais par l'extension du fichier d'origine : une extension peut
    /// mentir (ex. un exécutable renommé en ".jpg"), le contenu réel non —
    /// voir RAPPORT.md §39 (recommandation sécurité de l'équipe).</summary>
    private static string? DetecterExtension(byte[] contenu)
    {
        if (contenu.Length >= 3 && contenu[0] == 0xFF && contenu[1] == 0xD8 && contenu[2] == 0xFF)
            return ".jpg";

        if (contenu.Length >= 8
            && contenu[0] == 0x89 && contenu[1] == 0x50 && contenu[2] == 0x4E && contenu[3] == 0x47
            && contenu[4] == 0x0D && contenu[5] == 0x0A && contenu[6] == 0x1A && contenu[7] == 0x0A)
            return ".png";

        return null;
    }
}

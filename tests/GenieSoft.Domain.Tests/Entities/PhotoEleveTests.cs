using System.Buffers.Binary;
using System.Security.Cryptography;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Photo d'identité d'un élève (RAPPORT.md §127.6, lot 5) : un JPEG 600 × 800 déjà normalisé par le poste, vérifié d'après ses octets,
/// borné en poids, avec son empreinte.</summary>
public class PhotoEleveTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 26, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid AuteurId = Guid.NewGuid();

    /// <summary>Un JPEG minimal : SOI, un segment APP0, un SOF0 avec les dimensions, puis <paramref name="remplissage"/> octets ; le domaine ne
    /// lit que les en-têtes.</summary>
    internal static byte[] Jpeg(int largeur = 600, int hauteur = 800, int remplissage = 100, byte sof = 0xC0)
    {
        var jpeg = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
        jpeg.AddRange("JFIF\0"u8.ToArray());
        jpeg.AddRange(new byte[9]);
        jpeg.AddRange([0xFF, sof, 0x00, 0x11, 0x08]);
        var dimensions = new byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(dimensions, (ushort)hauteur);
        BinaryPrimitives.WriteUInt16BigEndian(dimensions.AsSpan(2), (ushort)largeur);
        jpeg.AddRange(dimensions);
        jpeg.AddRange(new byte[10]);
        jpeg.AddRange(new byte[remplissage]);
        jpeg.AddRange([0xFF, 0xD9]);
        return jpeg.ToArray();
    }

    [Fact]
    public void Deposer_garde_la_photo_ses_dimensions_et_son_empreinte()
    {
        var contenu = Jpeg();

        var photo = PhotoEleve.Deposer(EtablissementId, EleveId, contenu, AuteurId, Maintenant);

        Assert.Equal(EtablissementId, photo.EtablissementId);
        Assert.Equal(EleveId, photo.EleveId);
        Assert.Equal(contenu, photo.Contenu);
        Assert.Equal((600, 800), (photo.Largeur, photo.Hauteur));
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(contenu)), photo.Empreinte);
        Assert.Equal(AuteurId, photo.DeposeParId);
        Assert.Equal(Maintenant, photo.DeposeLe);
    }

    [Fact]
    public void Les_dimensions_d_un_JPEG_progressif_sont_lues_aussi() =>
        Assert.Equal((600, 800), PhotoEleve.Verifier(Jpeg(sof: 0xC2)));

    [Fact]
    public void Une_image_qui_n_est_pas_un_JPEG_est_refusee()
    {
        var erreur = Assert.Throws<DomainException>(() => PhotoEleve.Deposer(EtablissementId, EleveId, VisuelOfficielTests.Png(), AuteurId, Maintenant));

        Assert.Equal("La photo de l'élève n'est pas une image JPEG valide.", erreur.Message);
    }

    [Fact]
    public void Une_photo_trop_lourde_est_refusee()
    {
        var erreur = Assert.Throws<DomainException>(() =>
            PhotoEleve.Deposer(EtablissementId, EleveId, Jpeg(remplissage: PhotoEleve.TailleMaxOctets), AuteurId, Maintenant));

        Assert.Equal("La photo de l'élève est trop lourde : 200 Ko au plus.", erreur.Message);
    }

    [Theory]
    [InlineData(800, 600)]
    [InlineData(1200, 1600)]
    public void Une_photo_qui_n_est_pas_au_format_600_x_800_est_refusee(int largeur, int hauteur)
    {
        var erreur = Assert.Throws<DomainException>(() =>
            PhotoEleve.Deposer(EtablissementId, EleveId, Jpeg(largeur, hauteur), AuteurId, Maintenant));

        Assert.Equal("La photo de l'élève doit mesurer 600 × 800 pixels.", erreur.Message);
    }

    [Fact]
    public void Remplacer_garde_la_ligne_et_change_l_empreinte()
    {
        var photo = PhotoEleve.Deposer(EtablissementId, EleveId, Jpeg(), AuteurId, Maintenant);
        var autre = Jpeg(remplissage: 300);

        photo.Remplacer(autre, null, Maintenant.AddDays(1));

        Assert.Equal(autre, photo.Contenu);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(autre)), photo.Empreinte);
        Assert.Equal(Maintenant.AddDays(1), photo.DeposeLe);
    }

    [Fact]
    public void Retirer_archive_la_photo()
    {
        var photo = PhotoEleve.Deposer(EtablissementId, EleveId, Jpeg(), AuteurId, Maintenant);

        photo.Retirer(AuteurId, Maintenant);

        Assert.True(photo.EstSupprime);
    }

    [Fact]
    public void Une_photo_recue_incoherente_est_refusee()
    {
        var photo = PhotoEleve.Deposer(EtablissementId, EleveId, Jpeg(), AuteurId, Maintenant);
        typeof(PhotoEleve).GetProperty(nameof(PhotoEleve.Empreinte))!.SetValue(photo, "faux");

        var erreur = Assert.Throws<DomainException>(photo.VerifierCoherence);

        Assert.Equal("La photo de l'élève est incohérente : déposez-la de nouveau.", erreur.Message);
    }
}

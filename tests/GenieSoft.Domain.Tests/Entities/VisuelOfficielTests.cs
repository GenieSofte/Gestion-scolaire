using System.Buffers.Binary;
using System.Security.Cryptography;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Signature et cachet de l'établissement (RAPPORT.md §127.5, lot 4) : une image PNG déjà traitée par le poste (fond retiré, réencodée),
/// vérifiée d'après ses octets, bornée en poids et en dimensions, avec son empreinte pour le journal.</summary>
public class VisuelOfficielTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 26, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly Guid AuteurId = Guid.NewGuid();

    /// <summary>Un en-tête PNG minimal (signature et bloc IHDR) suivi de <paramref name="remplissage"/> octets : le domaine ne lit que l'en-tête.</summary>
    internal static byte[] Png(int largeur = 400, int hauteur = 160, int remplissage = 100)
    {
        var png = new byte[8 + 25 + remplissage];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(png, 0);
        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(8), 13);
        "IHDR"u8.CopyTo(png.AsSpan(12));
        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(16), (uint)largeur);
        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(20), (uint)hauteur);
        png[24] = 8;
        png[25] = 6;
        return png;
    }

    [Fact]
    public void Deposer_garde_l_image_ses_dimensions_et_son_empreinte()
    {
        var contenu = Png();

        var visuel = VisuelOfficiel.Deposer(EtablissementId, TypeVisuelOfficiel.Signature, contenu, AuteurId, Maintenant);

        Assert.Equal(EtablissementId, visuel.EtablissementId);
        Assert.Equal(TypeVisuelOfficiel.Signature, visuel.Type);
        Assert.Equal(contenu, visuel.Contenu);
        Assert.Equal((400, 160), (visuel.Largeur, visuel.Hauteur));
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(contenu)), visuel.Empreinte);
        Assert.Equal(AuteurId, visuel.DeposeParId);
        Assert.Equal(Maintenant, visuel.DeposeLe);
        Assert.False(visuel.EstSupprime);
    }

    [Fact]
    public void Une_image_qui_n_est_pas_un_PNG_est_refusee()
    {
        var jpeg = new byte[40];
        jpeg[0] = 0xFF;
        jpeg[1] = 0xD8;

        var erreur = Assert.Throws<DomainException>(() =>
            VisuelOfficiel.Deposer(EtablissementId, TypeVisuelOfficiel.Cachet, jpeg, AuteurId, Maintenant));

        Assert.Equal("L'image du cachet n'est pas une image PNG valide.", erreur.Message);
    }

    [Fact]
    public void Une_image_vide_est_refusee()
    {
        var erreur = Assert.Throws<DomainException>(() =>
            VisuelOfficiel.Deposer(EtablissementId, TypeVisuelOfficiel.Signature, [], AuteurId, Maintenant));

        Assert.Equal("L'image de la signature n'est pas une image PNG valide.", erreur.Message);
    }

    [Theory]
    [InlineData(1201, 100)]
    [InlineData(100, 1201)]
    [InlineData(0, 100)]
    public void Les_dimensions_sont_bornees_a_1200_pixels(int largeur, int hauteur)
    {
        var erreur = Assert.Throws<DomainException>(() =>
            VisuelOfficiel.Deposer(EtablissementId, TypeVisuelOfficiel.Signature, Png(largeur, hauteur), AuteurId, Maintenant));

        Assert.Equal("L'image de la signature doit mesurer au plus 1200 pixels de côté.", erreur.Message);
    }

    [Fact]
    public void Le_poids_est_borne()
    {
        var erreur = Assert.Throws<DomainException>(() => VisuelOfficiel.Deposer(
            EtablissementId, TypeVisuelOfficiel.Cachet, Png(remplissage: VisuelOfficiel.TailleMaxOctets), AuteurId, Maintenant));

        Assert.Equal("L'image du cachet est trop lourde : 1 Mo au plus.", erreur.Message);
    }

    [Fact]
    public void Remplacer_change_l_image_l_empreinte_et_l_auteur()
    {
        var visuel = VisuelOfficiel.Deposer(EtablissementId, TypeVisuelOfficiel.Cachet, Png(), AuteurId, Maintenant);
        var autre = Guid.NewGuid();
        var nouveau = Png(300, 300, 50);

        visuel.Remplacer(nouveau, autre, Maintenant.AddDays(1));

        Assert.Equal(nouveau, visuel.Contenu);
        Assert.Equal((300, 300), (visuel.Largeur, visuel.Hauteur));
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(nouveau)), visuel.Empreinte);
        Assert.Equal(autre, visuel.DeposeParId);
        Assert.Equal(Maintenant.AddDays(1), visuel.DeposeLe);
        Assert.Equal(Maintenant.AddDays(1), visuel.DateModification);
    }

    [Fact]
    public void Remplacer_par_une_image_invalide_ne_change_rien()
    {
        var visuel = VisuelOfficiel.Deposer(EtablissementId, TypeVisuelOfficiel.Cachet, Png(), AuteurId, Maintenant);
        var avant = visuel.Empreinte;

        Assert.Throws<DomainException>(() => visuel.Remplacer([1, 2, 3], AuteurId, Maintenant));

        Assert.Equal(avant, visuel.Empreinte);
    }

    [Fact]
    public void Retirer_archive_l_image()
    {
        var visuel = VisuelOfficiel.Deposer(EtablissementId, TypeVisuelOfficiel.Signature, Png(), AuteurId, Maintenant);

        visuel.Retirer(AuteurId, Maintenant.AddHours(1));

        Assert.True(visuel.EstSupprime);
        Assert.Equal(AuteurId, visuel.SupprimeParId);
    }

    [Fact]
    public void L_etablissement_choisit_entre_signature_numerique_et_zone_vide()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        Assert.False(etablissement.SignatureNumeriqueCarte);

        etablissement.ModifierSignatureNumeriqueCarte(true, Maintenant);

        Assert.True(etablissement.SignatureNumeriqueCarte);
        Assert.Equal(Maintenant, etablissement.DateModification);
    }
}

using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Le serveur revérifie chaque document d'enseignant déposé (2026-10-27) : jusqu'ici il croyait sur parole le type annoncé par
/// l'envoi et gardait le nom de fichier tel quel. Mêmes règles que ValidationDocumentEnseignant sur le poste.</summary>
public class DocumentEnseignantTests
{
    private static readonly byte[] Pdf = [.. "%PDF-1.7\n"u8.ToArray(), 1, 2, 3];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 16, 0x4A, 0x46];
    private static readonly byte[] Executable = [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0];

    private static DocumentEnseignant Deposer(string nomFichier, byte[] contenu) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "diplome", nomFichier, contenu);

    [Theory]
    [InlineData("diplome.pdf", "application/pdf")]
    [InlineData("scan.PNG", "image/png")]
    [InlineData("photo.jpeg", "image/jpeg")]
    public void Le_type_enregistre_vient_du_contenu_reel(string nomFichier, string typeAttendu)
    {
        var contenu = typeAttendu switch { "application/pdf" => Pdf, "image/png" => Png, _ => Jpeg };

        var document = Deposer(nomFichier, contenu);

        Assert.Equal(typeAttendu, document.TypeContenu);
    }

    [Fact]
    public void Un_executable_deguise_en_pdf_est_refuse()
    {
        var erreur = Assert.Throws<DomainException>(() => Deposer("diplome.pdf", Executable));

        Assert.Equal("Le contenu de « diplome.pdf » ne correspond pas à un fichier PDF, JPG ou PNG valide.", erreur.Message);
    }

    [Fact]
    public void Une_extension_qui_ne_correspond_pas_au_contenu_est_refusee()
    {
        var erreur = Assert.Throws<DomainException>(() => Deposer("diplome.pdf", Png));

        Assert.Equal("L'extension de « diplome.pdf » ne correspond pas à son contenu.", erreur.Message);
    }

    [Theory]
    [InlineData("../../etc/diplome.pdf", "diplome.pdf")]
    [InlineData(@"C:\Users\Moussa\Documents\diplôme.pdf", "diplôme.pdf")]
    [InlineData("contrat\u0000\u0007.pdf", "contrat.pdf")]
    [InlineData("  contrat.pdf  ", "contrat.pdf")]
    public void Le_nom_garde_seulement_le_fichier_sans_dossier_ni_caractere_de_controle(string nomEnvoye, string nomAttendu)
    {
        Assert.Equal(nomAttendu, Deposer(nomEnvoye, Pdf).NomFichier);
    }

    [Fact]
    public void Un_nom_trop_long_est_raccourci_en_gardant_l_extension()
    {
        var document = Deposer(new string('a', 300) + ".pdf", Pdf);

        Assert.Equal(255, document.NomFichier.Length);
        Assert.EndsWith(".pdf", document.NomFichier);
    }

    [Fact]
    public void Un_fichier_de_plus_de_10_mo_est_refuse()
    {
        var contenu = new byte[(10 * 1024 * 1024) + 1];
        Pdf.CopyTo(contenu, 0);

        Assert.Throws<DomainException>(() => Deposer("diplome.pdf", contenu));
    }

    [Fact]
    public void Un_nom_vide_une_fois_nettoye_est_refuse()
    {
        Assert.Throws<DomainException>(() => Deposer("../", Pdf));
    }
}

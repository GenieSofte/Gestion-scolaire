using System.Buffers.Binary;
using System.Security.Cryptography;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>
/// La signature ou le cachet de l'établissement (RAPPORT.md §127.5, lot 4), apposés sur les cartes scolaires. Ce sont les images les plus sensibles
/// de l'établissement : elles suffisent à fabriquer un faux document. Le poste les reçoit déjà traitées (fond retiré, recadrées, réduites, réencodées
/// en PNG, ce qui élimine métadonnées et contenu caché) ; le domaine revérifie d'après les octets que c'est un PNG, borne son poids et ses dimensions,
/// et garde son empreinte SHA-256 pour le journal d'audit (jamais l'image elle-même). Une seule image de chaque type par établissement : la remplacer
/// garde la même ligne ; la retirer l'archive.
/// </summary>
public sealed class VisuelOfficiel : EntiteEtablissement
{
    /// <summary>Plus grand côté de l'image, en pixels.</summary>
    public const int DimensionMax = 1200;

    /// <summary>Poids maximal de l'image réencodée : 1 Mo.</summary>
    public const int TailleMaxOctets = 1_000_000;

    private static readonly byte[] SignaturePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public TypeVisuelOfficiel Type { get; private set; }
    public byte[] Contenu { get; private set; } = [];
    public int Largeur { get; private set; }
    public int Hauteur { get; private set; }

    /// <summary>SHA-256 du contenu, en hexadécimal minuscule.</summary>
    public string Empreinte { get; private set; } = string.Empty;

    public DateTime DeposeLe { get; private set; }
    public Guid? DeposeParId { get; private set; }

    private VisuelOfficiel()
    {
    }

    public static VisuelOfficiel Deposer(Guid etablissementId, TypeVisuelOfficiel type, byte[] contenu, Guid? deposeParId, DateTime maintenant)
    {
        var (largeur, hauteur) = Verifier(type, contenu);
        return new VisuelOfficiel
        {
            Id = Guid.NewGuid(),
            EtablissementId = etablissementId,
            Type = type,
            Contenu = contenu,
            Largeur = largeur,
            Hauteur = hauteur,
            Empreinte = Convert.ToHexStringLower(SHA256.HashData(contenu)),
            DeposeLe = maintenant,
            DeposeParId = deposeParId,
            DateCreation = maintenant,
        };
    }

    public void Remplacer(byte[] contenu, Guid? deposeParId, DateTime maintenant)
    {
        var (largeur, hauteur) = Verifier(Type, contenu);
        Contenu = contenu;
        Largeur = largeur;
        Hauteur = hauteur;
        Empreinte = Convert.ToHexStringLower(SHA256.HashData(contenu));
        DeposeLe = maintenant;
        DeposeParId = deposeParId;
        MarquerModifie(maintenant);
    }

    /// <summary>Retire l'image : la carte retrouve la zone vide, à signer et tamponner à la main.</summary>
    public void Retirer(Guid? retireParId, DateTime maintenant) => MarquerSupprime(retireParId, maintenant);

    /// <summary>Revérifie une image reçue d'un poste (RAPPORT.md §127.5) : un PNG valide, dont les dimensions et l'empreinte sont bien les siennes.</summary>
    public void VerifierCoherence()
    {
        var (largeur, hauteur) = Verifier(Type, Contenu);
        if (largeur != Largeur || hauteur != Hauteur || Empreinte != Convert.ToHexStringLower(SHA256.HashData(Contenu)))
            throw new DomainException($"L'image {(Type == TypeVisuelOfficiel.Cachet ? "du cachet" : "de la signature")} est incohérente : déposez-la de nouveau.");
    }

    /// <summary>« la signature » ou « le cachet », pour les messages.</summary>
    public static string Designation(TypeVisuelOfficiel type) => type == TypeVisuelOfficiel.Cachet ? "le cachet" : "la signature";

    /// <summary>Un PNG (signature et en-tête IHDR lus dans les octets), d'au plus <see cref="TailleMaxOctets"/> et <see cref="DimensionMax"/> pixels de
    /// côté ; rend ses dimensions.</summary>
    public static (int Largeur, int Hauteur) Verifier(TypeVisuelOfficiel type, byte[]? contenu)
    {
        var de = type == TypeVisuelOfficiel.Cachet ? "du cachet" : "de la signature";
        if (contenu is null || contenu.Length < 33 || !contenu.AsSpan(0, 8).SequenceEqual(SignaturePng) || !contenu.AsSpan(12, 4).SequenceEqual("IHDR"u8))
            throw new DomainException($"L'image {de} n'est pas une image PNG valide.");
        if (contenu.Length > TailleMaxOctets)
            throw new DomainException($"L'image {de} est trop lourde : 1 Mo au plus.");

        var largeur = BinaryPrimitives.ReadUInt32BigEndian(contenu.AsSpan(16, 4));
        var hauteur = BinaryPrimitives.ReadUInt32BigEndian(contenu.AsSpan(20, 4));
        if (largeur is 0 or > DimensionMax || hauteur is 0 or > DimensionMax)
            throw new DomainException($"L'image {de} doit mesurer au plus {DimensionMax} pixels de côté.");

        return ((int)largeur, (int)hauteur);
    }
}

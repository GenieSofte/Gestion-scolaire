using System.Buffers.Binary;
using System.Security.Cryptography;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>
/// La photo d'identité d'un élève (RAPPORT.md §127.6, lot 5), rangée dans la base (chiffrée sur le poste) et synchronisée : la carte imprimée sur un
/// autre poste a la même photo, et aucune photo de mineur ne reste en clair sur le disque. Le poste la reçoit déjà normalisée (3:4, 600 × 800 px,
/// réencodée en JPEG, ce qui élimine métadonnées et position GPS) ; le domaine revérifie d'après les octets que c'est un JPEG de ces dimensions,
/// borne son poids et garde son empreinte SHA-256. Une seule photo active par élève : la remplacer garde la même ligne ; la retirer l'archive.
/// </summary>
public sealed class PhotoEleve : EntiteEtablissement
{
    public const int LargeurPhoto = 600;
    public const int HauteurPhoto = 800;

    /// <summary>Poids maximal accepté : 200 Ko (le poste vise 120 Ko ; la marge couvre les photos très détaillées).</summary>
    public const int TailleMaxOctets = 200 * 1024;

    public Guid EleveId { get; private set; }
    public byte[] Contenu { get; private set; } = [];
    public int Largeur { get; private set; }
    public int Hauteur { get; private set; }

    /// <summary>SHA-256 du contenu, en hexadécimal minuscule.</summary>
    public string Empreinte { get; private set; } = string.Empty;

    public DateTime DeposeLe { get; private set; }
    public Guid? DeposeParId { get; private set; }

    private PhotoEleve()
    {
    }

    public static PhotoEleve Deposer(Guid etablissementId, Guid eleveId, byte[] contenu, Guid? deposeParId, DateTime maintenant)
    {
        var (largeur, hauteur) = Verifier(contenu);
        return new PhotoEleve
        {
            Id = Guid.NewGuid(),
            EtablissementId = etablissementId,
            EleveId = eleveId,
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
        var (largeur, hauteur) = Verifier(contenu);
        Contenu = contenu;
        Largeur = largeur;
        Hauteur = hauteur;
        Empreinte = Convert.ToHexStringLower(SHA256.HashData(contenu));
        DeposeLe = maintenant;
        DeposeParId = deposeParId;
        MarquerModifie(maintenant);
    }

    /// <summary>Retire la photo : la carte retrouve le cadre vide, pour une photo collée.</summary>
    public void Retirer(Guid? retireParId, DateTime maintenant) => MarquerSupprime(retireParId, maintenant);

    /// <summary>Revérifie une photo reçue d'un poste : un JPEG 600 × 800 dont les dimensions et l'empreinte sont bien les siennes.</summary>
    public void VerifierCoherence()
    {
        var (largeur, hauteur) = Verifier(Contenu);
        if (largeur != Largeur || hauteur != Hauteur || Empreinte != Convert.ToHexStringLower(SHA256.HashData(Contenu)))
            throw new DomainException("La photo de l'élève est incohérente : déposez-la de nouveau.");
    }

    /// <summary>Un JPEG (SOI puis segments lus jusqu'au SOF), d'au plus <see cref="TailleMaxOctets"/>, de 600 × 800 px ; rend ses dimensions.</summary>
    public static (int Largeur, int Hauteur) Verifier(byte[]? contenu)
    {
        if (contenu is null || LireDimensionsJpeg(contenu) is not { } dimensions)
            throw new DomainException("La photo de l'élève n'est pas une image JPEG valide.");
        if (contenu.Length > TailleMaxOctets)
            throw new DomainException("La photo de l'élève est trop lourde : 200 Ko au plus.");
        if (dimensions != (LargeurPhoto, HauteurPhoto))
            throw new DomainException($"La photo de l'élève doit mesurer {LargeurPhoto} × {HauteurPhoto} pixels.");

        return dimensions;
    }

    /// <summary>Parcourt les segments d'un JPEG jusqu'au premier SOF (C0 à CF, sauf C4 DHT, C8 JPG, CC DAC) ; null si la structure est invalide.</summary>
    private static (int, int)? LireDimensionsJpeg(byte[] octets)
    {
        if (octets.Length < 4 || octets[0] != 0xFF || octets[1] != 0xD8) return null;

        var i = 2;
        while (i + 4 <= octets.Length)
        {
            if (octets[i] != 0xFF) return null;
            var marqueur = octets[i + 1];
            if (marqueur == 0xFF) { i++; continue; }
            if (marqueur is 0xD9 or 0xDA) return null;

            var longueur = BinaryPrimitives.ReadUInt16BigEndian(octets.AsSpan(i + 2, 2));
            if (longueur < 2 || i + 2 + longueur > octets.Length) return null;
            if (marqueur is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
            {
                if (longueur < 7) return null;
                var hauteur = BinaryPrimitives.ReadUInt16BigEndian(octets.AsSpan(i + 5, 2));
                var largeur = BinaryPrimitives.ReadUInt16BigEndian(octets.AsSpan(i + 7, 2));
                return (largeur, hauteur);
            }

            i += 2 + longueur;
        }

        return null;
    }
}

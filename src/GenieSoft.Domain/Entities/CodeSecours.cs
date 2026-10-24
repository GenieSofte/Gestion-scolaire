using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

/// <summary>Un code de secours d'un administrateur (voir <see cref="CodesSecours"/>). Propre au serveur : jamais synchronisé vers les postes,
/// n'hérite donc pas d'EntiteBase. Une nouvelle série remplace l'ancienne (les anciens codes sont supprimés, pas archivés).</summary>
public sealed class CodeSecours
{
    public Guid Id { get; private set; }
    public Guid EtablissementId { get; private set; }
    public Guid UtilisateurId { get; private set; }
    public string Empreinte { get; private set; } = null!;
    public DateTime GenereLe { get; private set; }
    public DateTime? UtiliseLe { get; private set; }

    private CodeSecours()
    {
    }

    public CodeSecours(Guid etablissementId, Guid utilisateurId, string empreinte, DateTime genereLe)
    {
        if (string.IsNullOrWhiteSpace(empreinte))
            throw new DomainException("L'empreinte du code de secours est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        UtilisateurId = utilisateurId;
        Empreinte = empreinte;
        GenereLe = genereLe;
    }

    public bool EstUtilise => UtiliseLe.HasValue;

    /// <summary>Vrai si la saisie est CE code et qu'il n'a pas encore servi.</summary>
    public bool Correspond(string saisie) =>
        !EstUtilise
        && CodesSecours.Normaliser(saisie).Length == CodesSecours.Longueur
        && CodesSecours.EmpreintesEgales(Empreinte, CodesSecours.Empreinte(UtilisateurId, saisie));

    public void Utiliser(DateTime maintenant)
    {
        if (EstUtilise)
            throw new DomainException("Ce code de secours a déjà été utilisé.");

        UtiliseLe = maintenant;
    }
}

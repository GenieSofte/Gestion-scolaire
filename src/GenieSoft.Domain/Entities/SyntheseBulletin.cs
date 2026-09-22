using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class SyntheseBulletin : EntiteEtablissement
{
    public Guid BulletinId { get; private set; }
    public decimal? MoyenneGenerale { get; private set; }
    public decimal? MoyenneClasse { get; private set; }
    public int? Rang { get; private set; }
    public int? EffectifClasse { get; private set; }
    public string? CommentaireDirection { get; private set; }
    public string? Decision { get; private set; }

    private SyntheseBulletin()
    {
    }

    public SyntheseBulletin(Guid etablissementId, Guid bulletinId, decimal? moyenneGenerale, decimal? moyenneClasse, int? rang, int? effectifClasse)
    {
        if (bulletinId == Guid.Empty)
            throw new DomainException("Le bulletin est obligatoire.");
        if (moyenneGenerale.HasValue)
            Garde.Montant(moyenneGenerale.Value, 5, 2, "La moyenne générale");
        if (moyenneClasse.HasValue)
            Garde.Montant(moyenneClasse.Value, 5, 2, "La moyenne de la classe");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        BulletinId = bulletinId;
        MoyenneGenerale = moyenneGenerale;
        MoyenneClasse = moyenneClasse;
        Rang = rang;
        EffectifClasse = effectifClasse;
        DateCreation = DateTime.UtcNow;
    }

    public void RenseignerDecision(string? commentaireDirection, string? decision, DateTime maintenant)
    {
        Garde.Longueur(commentaireDirection, 1000, "Le commentaire de la direction");
        Garde.Longueur(decision, 500, "La décision");

        CommentaireDirection = commentaireDirection;
        Decision = decision;
        MarquerModifie(maintenant);
    }
}

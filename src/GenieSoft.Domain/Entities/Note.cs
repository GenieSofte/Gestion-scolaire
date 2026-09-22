using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Entities;

public sealed class Note : EntiteEtablissement
{
    public Guid EvaluationId { get; private set; }
    public Guid EleveId { get; private set; }
    public decimal? Valeur { get; private set; }
    public bool Absent { get; private set; }
    public Guid? CreePar { get; private set; }
    public Guid? ModifiePar { get; private set; }

    private Note()
    {
    }

    public Note(Guid etablissementId, Guid evaluationId, Guid eleveId, decimal? valeur = null, bool absent = false, Guid? creePar = null)
    {
        if (valeur.HasValue)
            Garde.Montant(valeur.Value, 5, 2, "La valeur");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EvaluationId = evaluationId;
        EleveId = eleveId;
        Valeur = valeur;
        Absent = absent;
        CreePar = creePar;
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(decimal? nouvelleValeur, bool absent, Guid modifiePar, DateTime maintenant)
    {
        if (nouvelleValeur.HasValue)
            Garde.Montant(nouvelleValeur.Value, 5, 2, "La valeur");

        Valeur = nouvelleValeur;
        Absent = absent;
        ModifiePar = modifiePar;
        MarquerModifie(maintenant);
    }
}

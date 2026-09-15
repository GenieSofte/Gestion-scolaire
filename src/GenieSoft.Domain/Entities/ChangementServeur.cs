using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Journal append-only des changements appliqués côté serveur —
/// jamais fusionné ni supprimé, n'hérite pas d'EntiteBase (voir la spec de
/// synchronisation, section "Côté serveur"). Sert de source à
/// GET /api/sync/pull?curseur=N.</summary>
public sealed class ChangementServeur
{
    private static readonly string[] TypesOperationValides = ["Creation", "Modification"];

    public Guid Id { get; private set; }
    public Guid EtablissementId { get; private set; }
    public long NumeroSequence { get; private set; }
    public string NomTable { get; private set; } = null!;
    public Guid EnregistrementId { get; private set; }
    public string TypeOperation { get; private set; } = null!;
    public Guid IdChangementClient { get; private set; }
    public DateTime DateApplication { get; private set; }

    private ChangementServeur()
    {
    }

    public ChangementServeur(
        Guid etablissementId, string nomTable, Guid enregistrementId, string typeOperation,
        Guid idChangementClient, DateTime dateApplication)
    {
        if (string.IsNullOrWhiteSpace(nomTable))
            throw new DomainException("Le nom de la table est obligatoire.");
        if (Array.IndexOf(TypesOperationValides, typeOperation) < 0)
            throw new DomainException($"Type d'opération invalide : {typeOperation}");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NomTable = nomTable;
        EnregistrementId = enregistrementId;
        TypeOperation = typeOperation;
        IdChangementClient = idChangementClient;
        DateApplication = dateApplication;
        // NumeroSequence est généré par la base (colonne IDENTITY) — voir
        // ChangementServeurConfiguration : compteur global auto-incrémenté,
        // filtré par établissement à la lecture. Fonctionnellement équivalent
        // à un compteur par établissement, sans le risque de concurrence d'un
        // calcul manuel de max+1 (spec section "Côté serveur").
    }
}

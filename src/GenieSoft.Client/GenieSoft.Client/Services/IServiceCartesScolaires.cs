using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Une carte du registre d'un élève (RAPPORT.md §127.6-D) : numéro, rang, statut, émission (date, nom de l'émetteur) et fin de validité.</summary>
public sealed record CarteScolaireLigne(
    Guid Id, Guid EleveId, Guid AnneeScolaireId, int Rang, string Numero, StatutCarteScolaire Statut, DateTime EmiseLe, string? EmisePar,
    string? MotifFinValidite, DateTime? FinValiditeLe, string? Code = null);

/// <summary>Le registre des cartes scolaires (RAPPORT.md §127.6-D, lot 2) : tout s'écrit sur le poste et part au serveur à la synchronisation, qui
/// revalide le droit et l'unicité de la carte valable.</summary>
public interface IServiceCartesScolaires
{
    /// <summary>Les cartes de l'élève, de la plus récente à la plus ancienne.</summary>
    Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesEleveAsync(Guid eleveId, CancellationToken ct);

    /// <summary>Toutes les cartes de l'établissement (préparation d'une classe, registre de Documents : lot 3), de la plus récente à la plus ancienne.</summary>
    Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesAsync(CancellationToken ct);

    /// <summary>Établit la carte de l'élève pour l'année de l'inscription ; rend la carte valable existante s'il en a déjà une.</summary>
    Task<CarteScolaireLigne> EmettreAsync(Guid eleveId, Guid inscriptionId, Guid anneeScolaireId, CancellationToken ct);

    /// <summary>Met fin à la carte (motif obligatoire) et en établit une nouvelle au rang suivant.</summary>
    Task<CarteScolaireLigne> RemplacerAsync(Guid carteId, string? motif, CancellationToken ct);

    Task DeclarerPerdueAsync(Guid carteId, string? motif, CancellationToken ct);

    /// <summary>Consigne au journal qu'une carte a été exportée ou imprimée à nouveau, sous le même numéro.</summary>
    Task ConsignerReimpressionAsync(Guid carteId, CancellationToken ct);
}

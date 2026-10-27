using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>La signature ou le cachet actifs de l'établissement (RAPPORT.md §127.5, lot 4) : l'image PNG, sa date de dépôt et le nom de qui l'a
/// déposée.</summary>
public sealed record VisuelOfficielLigne(TypeVisuelOfficiel Type, byte[] Png, DateTime DeposeLe, string? DeposePar);

/// <summary>Signature et cachet de l'établissement (RAPPORT.md §127.5, lot 4). Tout s'écrit sur le poste, dans la base chiffrée, et part au serveur à
/// la synchronisation, qui revalide le droit et l'image. Chaque écriture exige le droit <c>etablissement.signature_gerer</c> ; le mot de passe est
/// redemandé par l'écran, juste avant l'appel.</summary>
public interface IServiceVisuelsOfficiels
{
    /// <summary>Les images actives (au plus une signature et un cachet).</summary>
    Task<IReadOnlyList<VisuelOfficielLigne>> ObtenirAsync(CancellationToken ct);

    /// <summary>Dépose l'image (déjà traitée : fond transparent, PNG), ou remplace celle du même type.</summary>
    Task DeposerAsync(TypeVisuelOfficiel type, byte[] png, CancellationToken ct);

    /// <summary>Retire l'image : les cartes retrouvent la zone vide, à signer et tamponner à la main.</summary>
    Task RetirerAsync(TypeVisuelOfficiel type, CancellationToken ct);

    /// <summary>« Signature et cachet numériques » (vrai) ou « Zone vide, signée et tamponnée à la main » (faux) sur les cartes.</summary>
    Task ChoisirSignatureNumeriqueAsync(bool numerique, CancellationToken ct);
}

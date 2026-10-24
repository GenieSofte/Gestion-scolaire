using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Tests.Parametres;

/// <summary>Doublures partagées par les tests de VUES de « Compte et sécurité » et du Journal d'audit (RAPPORT.md §102). Les tests de ViewModels ont les leurs, privées.</summary>
internal sealed class FauxUtilisateursSecurite : IUtilisateurRepository
{
    public ChangerMotDePasseApiRequest? DerniereDemande { get; private set; }

    public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct) => throw new NotSupportedException();
    public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();

    public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
    {
        DerniereDemande = requete;
        return Task.CompletedTask;
    }
}

internal sealed class FauxAppareilsSecurite : IAppareilRepository
{
    public List<AppareilApiDto> Postes { get; set; } = [];

    public Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AppareilApiDto>>(Postes.ToList());
}

internal sealed class FauxMonCompteSecurite : IServiceMonCompte
{
    public ProfilCompte? Profil { get; set; }

    public Task<ProfilCompte?> ObtenirAsync(CancellationToken ct) => Task.FromResult(Profil);
}

internal sealed class FauxJournalSecurite : IJournalAuditRepository
{
    public List<JournalAuditEntreeApiDto> Entrees { get; set; } = [];

    /// <summary>Total renvoyé ; -1 = le nombre d'entrées.</summary>
    public int Total { get; set; } = -1;

    public Exception? Echec { get; set; }

    public OptionsFiltreJournal Options { get; set; } = new([], [], []);

    public List<(FiltreJournal Filtre, int Page, int Taille)> Appels { get; } = [];

    /// <summary>Retient la lecture tant qu'on ne la libère pas (pour observer l'état « chargement »).</summary>
    public TaskCompletionSource? Retenir { get; set; }

    public Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<JournalAuditEntreeApiDto>>(Entrees.ToList());

    public async Task<PageJournal> ObtenirPageAsync(FiltreJournal filtre, int page, int taillePage, CancellationToken ct)
    {
        Appels.Add((filtre, page, taillePage));
        if (Retenir is not null)
        {
            await Retenir.Task;
        }

        if (Echec is not null)
        {
            throw Echec;
        }

        var entrees = Entrees.Take(taillePage).ToList();
        return new PageJournal(entrees, Total >= 0 ? Total : Entrees.Count, page, taillePage);
    }

    public Task<OptionsFiltreJournal> ObtenirOptionsFiltreAsync(CancellationToken ct) => Echec is not null ? throw Echec : Task.FromResult(Options);
}

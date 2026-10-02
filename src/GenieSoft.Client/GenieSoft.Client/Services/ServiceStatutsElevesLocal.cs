using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IStatutEleveRepository, en remplacement de ServiceStatutsEleves (HTTP).</summary>
public sealed class ServiceStatutsElevesLocal : IStatutEleveRepository
{
    public async Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStatutEleveRepository(contexte);
        var statuts = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        // CompteCommeActif ajouté le 2026-10-02 (même correctif que
        // ServiceStatutsEleves/HTTP, RAPPORT.md §39.18) : silencieusement
        // perdu ici aussi avant ce correctif — ArchiverAsync/ReactiverAsync
        // n'auraient jamais pu s'appuyer sur ce champ en fonctionnement
        // hors ligne (local-first), seulement en ligne.
        return statuts
            .Select(s => new StatutEleveApiDto(s.Id, s.Code, s.Libelle, s.Systeme, s.CompteCommeActif))
            .ToList();
    }

    /// <summary>Crée un statut d'élève propre à l'établissement du poste
    /// courant (2026-10-02, RAPPORT.md §39.19).</summary>
    public async Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStatutEleveRepository(contexte);
        var statut = new StatutEleve(
            requete.Code, requete.Libelle, systeme: false,
            ConfigurationClient.Actuelle.EtablissementId, requete.CompteCommeActif);

        repository.Ajouter(statut);
        await contexte.SaveChangesAsync(ct);

        return statut.Id;
    }
}

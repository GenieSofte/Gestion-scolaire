using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IAffectationEnseignantRepository.</summary>
public sealed class ServiceAffectationsEnseignantsLocal : IAffectationEnseignantRepository
{
    public async Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAffectationEnseignantRepository(contexte);
        var affectations = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return affectations.Select(a => new AffectationEnseignantApiDto(
            a.Id, a.EnseignantId, a.ClasseId, a.MatiereId, a.AnneeScolaireId,
            a.Coefficient, a.HeuresParSemaine, a.ProfesseurPrincipal)).ToList();
    }

    public async Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.AffectationEnseignantCreer, GardeDroits.MessageRefus("créer une affectation d'enseignant"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAffectationEnseignantRepository(contexte);
        var affectation = new AffectationEnseignant(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EnseignantId, requete.ClasseId, requete.MatiereId, requete.AnneeScolaireId,
            requete.Coefficient, requete.HeuresParSemaine, requete.ProfesseurPrincipal);

        repository.Ajouter(affectation);
        await contexte.SaveChangesAsync(ct);

        return affectation.Id;
    }
}

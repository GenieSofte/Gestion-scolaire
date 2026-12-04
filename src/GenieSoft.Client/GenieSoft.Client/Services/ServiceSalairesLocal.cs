using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Client.ViewModels.Finances;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ISalairesRepository. Un paiement est une dépense de la catégorie système « Salaires des
/// enseignants », au nom de l'enseignant ; le serveur rejoue les mêmes règles au push (PousserChangementsHandler.VerifierReglesMetier).</summary>
public sealed class ServiceSalairesLocal : ISalairesRepository
{
    public async Task<IReadOnlyList<RemunerationApiDto>> ObtenirRemunerationsAsync(CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseConsulter, GardeDroits.MessageRefus("voir les salaires"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.RemunerationsEnseignants.AsNoTracking()
            .Where(r => r.EtablissementId == etablissementId && !r.EstSupprime)
            .Select(r => new RemunerationApiDto(r.EnseignantId, r.Mode, r.Montant))
            .ToListAsync(ct);
    }

    public async Task<RemunerationApiDto?> ObtenirRemunerationAsync(Guid enseignantId, CancellationToken ct) =>
        (await ObtenirRemunerationsAsync(ct)).FirstOrDefault(r => r.EnseignantId == enseignantId);

    public async Task DefinirRemunerationAsync(Guid enseignantId, ModeRemuneration mode, decimal montant, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseCreer, GardeDroits.MessageRefus("définir un salaire"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        _ = await TrouverEnseignantAsync(contexte, enseignantId, etablissementId, ct);

        var nouvelles = Valeurs(mode, montant);
        var existante = await contexte.RemunerationsEnseignants.SingleOrDefaultAsync(r => r.Id == enseignantId, ct);
        if (existante is null)
        {
            var remuneration = new RemunerationEnseignant(etablissementId, enseignantId, mode, montant);
            remuneration.RattacherAnnee(AnneeScolaire.Active(await contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct), DateTime.UtcNow)?.Id); // Travail 12c
            contexte.RemunerationsEnseignants.Add(remuneration);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(RemunerationEnseignant), enseignantId, nouvelles,
                module: ModulesAudit.Depense);
        }
        else
        {
            var anciennes = Valeurs(existante.Mode, existante.Montant);
            existante.Modifier(mode, montant, DateTime.UtcNow);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(RemunerationEnseignant), enseignantId, nouvelles,
                anciennes, ModulesAudit.Depense);
        }

        await contexte.SaveChangesAsync(ct);
    }

    public async Task<Guid> PayerSalaireAsync(PayerSalaireApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseCreer, GardeDroits.MessageRefus("payer un salaire"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var enregistrePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer un salaire.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var enseignant = await TrouverEnseignantAsync(contexte, requete.EnseignantId, etablissementId, ct);
        var modePaiement = await new LocalModePaiementRepository(contexte).ObtenirParIdAsync(requete.ModePaiementId, ct)
            ?? throw new DomainException("Mode de paiement introuvable.");
        if (modePaiement.EstSupprime)
            throw new DomainException($"« {modePaiement.Libelle} » a été archivé et ne peut plus être utilisé pour une nouvelle dépense.");

        var moisPaye = CalculSalaires.Mois(requete.MoisPaye);
        var remuneration = await contexte.RemunerationsEnseignants.AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == enseignant.Id && r.EtablissementId == etablissementId && !r.EstSupprime, ct);
        if (remuneration?.Mode == ModeRemuneration.Mensuel)
        {
            var dejaPaye = (await contexte.Depenses.AsNoTracking()
                .Where(d => d.EtablissementId == etablissementId && d.EnseignantId == enseignant.Id && d.MoisPaye == moisPaye
                            && d.CategorieDepenseId == CategorieDepense.IdSalairesEnseignants && !d.Annulee && !d.EstSupprime)
                .Select(d => d.Montant).ToListAsync(ct)).Sum(); // somme côté client : SQLite ne somme pas les decimal
            Depense.VerifierPlafondSalaireMensuel(remuneration.Montant, dejaPaye, requete.Montant, moisPaye, $"{enseignant.Prenom} {enseignant.Nom}");
        }

        var depense = new Depense(
            etablissementId, CategorieDepense.IdSalairesEnseignants, requete.ModePaiementId, requete.Montant, requete.DatePaiement,
            $"{enseignant.Prenom} {enseignant.Nom}", requete.Reference, null, requete.Description, enregistrePar,
            enseignant.Id, moisPaye, requete.NombreHeures);
        depense.RattacherAnnee(AnneeScolaire.Active(await contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct), requete.DatePaiement)?.Id); // Travail 12c
        contexte.Depenses.Add(depense);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(Depense), depense.Id,
            new Dictionary<string, object?>
            {
                ["Enseignant"] = depense.Fournisseur,
                ["Mois"] = depense.MoisPaye?.ToString("MM/yyyy"),
                ["Montant"] = depense.Montant,
            },
            module: ModulesAudit.Depense);

        await contexte.SaveChangesAsync(ct);
        return depense.Id;
    }

    private static async Task<Enseignant> TrouverEnseignantAsync(GenieSoftLocalDbContext contexte, Guid enseignantId, Guid etablissementId, CancellationToken ct) =>
        await contexte.Enseignants.SingleOrDefaultAsync(e => e.Id == enseignantId && e.EtablissementId == etablissementId, ct)
        ?? throw new DomainException("Enseignant introuvable.");

    private static Dictionary<string, object?> Valeurs(ModeRemuneration mode, decimal montant) =>
        new() { ["Mode"] = mode.ToString(), ["Montant"] = montant };
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Le registre des cartes scolaires sur le poste (RAPPORT.md §127.6-D, lot 2). Tout s'écrit en SQLite et part au serveur à la
/// synchronisation, qui revalide le droit et refuse une seconde carte valable pour la même année (PousserChangementsHandler).</summary>
public sealed class ServiceCartesScolairesLocal : IServiceCartesScolaires
{
    public async Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesEleveAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var cartes = await CartesEleve(contexte, eleveId).AsNoTracking().OrderByDescending(c => c.EmiseLe).ToListAsync(ct);
        var emetteurs = await NomsEmetteursAsync(contexte, cartes, ct);
        return cartes.Select(c => Ligne(c, emetteurs)).ToList();
    }

    public async Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var cartes = await contexte.CartesScolaires.AsNoTracking()
            .Where(c => c.EtablissementId == etablissementId && !c.EstSupprime)
            .OrderByDescending(c => c.EmiseLe)
            .ToListAsync(ct);
        var emetteurs = await NomsEmetteursAsync(contexte, cartes, ct);
        return cartes.Select(c => Ligne(c, emetteurs)).ToList();
    }

    public async Task<CarteScolaireLigne> EmettreAsync(Guid eleveId, Guid inscriptionId, Guid anneeScolaireId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CarteScolaireEmettre, GardeDroits.MessageRefus("établir une carte scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var carte = await EmettreDansAsync(contexte, eleveId, inscriptionId, anneeScolaireId, ct);
        await contexte.SaveChangesAsync(ct);
        return Ligne(carte, await NomsEmetteursAsync(contexte, [carte], ct));
    }

    public async Task<CarteScolaireLigne> RemplacerAsync(Guid carteId, string? motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CarteScolaireRemplacer, GardeDroits.MessageRefus("remplacer une carte scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var ancienne = await CarteAsync(contexte, carteId, ct);
        ancienne.Remplacer(motif, DateTime.UtcNow);

        // Deux sauvegardes dans une transaction : la fin de validité de l'ancienne part AVANT la nouvelle carte, sinon le serveur verrait
        // deux cartes valables et refuserait la nouvelle.
        await using var transaction = await contexte.Database.BeginTransactionAsync(ct);
        await contexte.SaveChangesAsync(ct);
        var nouvelle = await EmettreDansAsync(contexte, ancienne.EleveId, ancienne.InscriptionId, ancienne.AnneeScolaireId, ct);
        await contexte.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Ligne(nouvelle, await NomsEmetteursAsync(contexte, [nouvelle], ct));
    }

    public async Task DeclarerPerdueAsync(Guid carteId, string? motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CarteScolaireRemplacer, GardeDroits.MessageRefus("déclarer une carte scolaire perdue"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var carte = await CarteAsync(contexte, carteId, ct);
        carte.DeclarerPerdue(motif, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ConsignerReimpressionAsync(Guid carteId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CarteScolaireEmettre, GardeDroits.MessageRefus("imprimer une carte scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var carte = await CarteAsync(contexte, carteId, ct);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Reimpression, nameof(CarteScolaire), carte.Id,
            new Dictionary<string, object?> { ["Numero"] = carte.Numero }, module: ModulesAudit.Eleve);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>La carte valable de l'élève pour l'année s'il en a une ; sinon une nouvelle au rang suivant, ajoutée au contexte (non enregistrée).</summary>
    private static async Task<CarteScolaire> EmettreDansAsync(
        GenieSoftLocalDbContext contexte, Guid eleveId, Guid inscriptionId, Guid anneeScolaireId, CancellationToken ct)
    {
        var cartes = await CartesEleve(contexte, eleveId).Where(c => c.AnneeScolaireId == anneeScolaireId).ToListAsync(ct);
        if (CarteScolaire.CarteValable(cartes, eleveId, anneeScolaireId) is { } existante)
        {
            return existante;
        }

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var eleve = await contexte.Eleves.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eleveId && e.EtablissementId == etablissementId, ct)
                    ?? throw new DomainException("Cet élève est introuvable sur ce poste : synchronisez, puis réessayez.");
        var annee = await contexte.AnneesScolaires.AsNoTracking()
                        .FirstOrDefaultAsync(a => a.Id == anneeScolaireId && a.EtablissementId == etablissementId, ct)
                    ?? throw new DomainException("L'année scolaire de l'inscription est introuvable sur ce poste : synchronisez, puis réessayez.");

        // §221 : un matricule corrigé peut être redonné à un autre élève. La vérification d'une carte la retrouve par son numéro :
        // le rang saute donc tout numéro déjà porté par une carte de l'école, quel que soit l'élève.
        var rang = CarteScolaire.RangSuivant(cartes, eleveId, anneeScolaireId);
        if (eleve.NumeroMatricule is { Length: > 0 } matricule)
        {
            var prefixe = CarteScolaire.ComposerNumero(matricule, annee.DateDebut.Year, 0)[..^1];
            var pris = (await contexte.CartesScolaires.AsNoTracking()
                .Where(c => c.EtablissementId == etablissementId && c.Numero.StartsWith(prefixe)).Select(c => c.Numero).ToListAsync(ct)).ToHashSet();
            while (pris.Contains(CarteScolaire.ComposerNumero(matricule, annee.DateDebut.Year, rang))) rang++;
        }

        // §231 : le code court vient de la clé de l'école (l'aperçu montre donc celui qui sera imprimé), au hasard tant que le poste n'a pas la clé ;
        // jamais deux fois le même dans l'école (le serveur revérifie).
        var cle = await contexte.Etablissements.AsNoTracking().Where(e => e.Id == etablissementId).Select(e => e.CleVerificationCarte)
            .FirstOrDefaultAsync(ct);
        var code = string.IsNullOrEmpty(cle) ? CodeVerificationCarte.NouveauCode() : CodeVerificationCarte.CodeCarte(cle, eleveId, anneeScolaireId, rang);
        while (await contexte.CartesScolaires.AnyAsync(c => c.EtablissementId == etablissementId && c.Code == code, ct))
            code = CodeVerificationCarte.NouveauCode();

        var carte = CarteScolaire.Emettre(etablissementId, eleveId, inscriptionId, anneeScolaireId, eleve.NumeroMatricule, annee.DateDebut.Year,
            rang, SessionUtilisateur.UtilisateurId, DateTime.UtcNow, code);
        contexte.CartesScolaires.Add(carte);
        return carte;
    }

    private static IQueryable<CarteScolaire> CartesEleve(GenieSoftLocalDbContext contexte, Guid eleveId)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        return contexte.CartesScolaires.Where(c => c.EleveId == eleveId && c.EtablissementId == etablissementId && !c.EstSupprime);
    }

    private static async Task<CarteScolaire> CarteAsync(GenieSoftLocalDbContext contexte, Guid carteId, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        return await contexte.CartesScolaires.FirstOrDefaultAsync(c => c.Id == carteId && c.EtablissementId == etablissementId && !c.EstSupprime, ct)
               ?? throw new DomainException("Cette carte est introuvable sur ce poste : synchronisez, puis réessayez.");
    }

    private static async Task<IReadOnlyDictionary<Guid, string>> NomsEmetteursAsync(
        GenieSoftLocalDbContext contexte, IReadOnlyCollection<CarteScolaire> cartes, CancellationToken ct)
    {
        var ids = cartes.Where(c => c.EmiseParId is not null).Select(c => c.EmiseParId!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await contexte.Utilisateurs.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NomComplet, ct);
    }

    private static CarteScolaireLigne Ligne(CarteScolaire c, IReadOnlyDictionary<Guid, string> emetteurs) => new(
        c.Id, c.EleveId, c.AnneeScolaireId, c.Rang, c.Numero, c.Statut, c.EmiseLe,
        c.EmiseParId is { } id && emetteurs.TryGetValue(id, out var nom) ? nom : null,
        c.MotifFinValidite, c.FinValiditeLe, c.Code);
}

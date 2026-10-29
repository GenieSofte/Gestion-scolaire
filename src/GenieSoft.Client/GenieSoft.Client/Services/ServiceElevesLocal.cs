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

/// <summary>
/// Implémentation locale (SQLite) d'IEleveRepository, en remplacement de
/// ServiceEleves (HTTP) — même patron que ServiceAuthLocale : compose un
/// repository local sur GenieSoftLocalDbContext et adapte les entités du
/// domaine vers les DTO attendus par ce contrat.
/// </summary>
public sealed class ServiceElevesLocal : IEleveRepository
{
    public async Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleves = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        if (await PerimetreSession.ElevesVisiblesAsync(contexte, ct) is { } visibles)
            eleves = eleves.Where(e => visibles.Contains(e.Id)).ToList();

        return eleves
            .Select(e => new EleveApiDto(e.Id, e.NumeroMatricule, e.Prenom, e.Nom, e.StatutEleveId, e.Actif, e.Sexe, e.DateNaissance,
                e.LieuNaissance, e.EtablissementPrecedent, e.PhotoNomFichier, e.Adresse))
            .ToList();
    }

    public async Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EleveCreer, GardeDroits.MessageRefus("enregistrer un élève"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);

        // Numérotation automatique (RAPPORT.md §139) : un matricule vide est attribué ici, dans la même transaction que l'élève. Un matricule
        // fourni (import d'élèves déjà numérotés) est gardé.
        var numero = requete.NumeroMatricule?.Trim() ?? string.Empty;
        if (numero.Length == 0)
        {
            var etablissement = await contexte.Etablissements.AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == ConfigurationClient.Actuelle.EtablissementId, ct);
            if (etablissement is null || !etablissement.GenerationMatriculeAutomatique)
                throw new DomainException("Le matricule est obligatoire : la numérotation des matricules est manuelle.");
            numero = await ServiceMatriculesLocal.ReserverAsync(contexte, etablissement, ct);
        }

        // Matricule unique par établissement (RAPPORT.md §136) : refusé ici avec un message clair, plutôt qu'à la synchronisation.
        var matricule = numero.ToUpperInvariant();
        var porteur = await contexte.Eleves.AsNoTracking()
            .Where(e => e.EtablissementId == ConfigurationClient.Actuelle.EtablissementId && e.NumeroMatricule.Trim().ToUpper() == matricule)
            .Select(e => e.Prenom + " " + e.Nom)
            .FirstOrDefaultAsync(ct);
        if (porteur is not null)
            throw new DomainException($"Le matricule {numero} est déjà attribué à {porteur}.");

        var eleve = new Eleve(
            ConfigurationClient.Actuelle.EtablissementId,
            numero, requete.Prenom, requete.Nom,
            requete.DateNaissance, requete.StatutEleveId, requete.Sexe,
            requete.LieuNaissance, requete.EtablissementPrecedent, requete.PhotoNomFichier, requete.Adresse);

        repository.Ajouter(eleve);
        await contexte.SaveChangesAsync(ct);

        return eleve.Id;
    }

    /// <summary>
    /// Miroir local de ChangerStatutEleveHandler (Application) : change le
    /// statut et écrit l'entrée HistoriqueStatutEleve (codes ancien/nouveau)
    /// dans la même sauvegarde, donc dans la même transaction que l'outbox.
    /// </summary>
    public async Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
    {
        // RAPPORT.md §106 : ce garde manquait — tout utilisateur connecté pouvait archiver ou réactiver, seul le serveur refusait, à la synchronisation.
        GardeDroits.Exiger(CodesPermission.EleveChangerStatut, GardeDroits.MessageRefus("archiver ou réactiver un élève"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var statuts = new LocalStatutEleveRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var eleve = await repository.ObtenirParIdAsync(eleveId, etablissementId, ct)
            ?? throw new DomainException("Élève introuvable.");

        var ancien = await statuts.ObtenirParIdAsync(eleve.StatutEleveId, ct)
            ?? throw new DomainException("Statut introuvable.");
        var nouveau = await statuts.ObtenirParIdAsync(nouveauStatutId, ct)
            ?? throw new DomainException("Statut introuvable.");

        var maintenant = DateTime.UtcNow;
        eleve.ChangerStatut(nouveauStatutId, nouveau.CompteCommeActif, maintenant);
        contexte.HistoriquesStatutsEleves.Add(new HistoriqueStatutEleve(
            etablissementId, eleveId, ancien.Code, nouveau.Code, maintenant, SessionUtilisateur.UtilisateurId));

        // Trace lisible dans le Journal d'audit (noms, jamais d'identifiants), dans la même transaction que le changement.
        var action = ancien.CompteCommeActif && !nouveau.CompteCommeActif ? ActionsAudit.Archivage
            : !ancien.CompteCommeActif && nouveau.CompteCommeActif ? ActionsAudit.Restauration
            : ActionsAudit.Modification;
        JournalAuditDecisions.Ajouter(contexte, action, nameof(Eleve), eleveId,
            new Dictionary<string, object?> { ["Eleve"] = $"{eleve.Prenom} {eleve.Nom}", ["Matricule"] = eleve.NumeroMatricule, ["Statut"] = nouveau.Libelle },
            new Dictionary<string, object?> { ["Statut"] = ancien.Libelle }, ModulesAudit.Eleve);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EleveModifier, GardeDroits.MessageRefus("modifier un élève"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleve = await repository.ObtenirParIdAsync(eleveId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Élève introuvable.");

        var champsModifies = ChampsModifies(eleve, requete);
        var nomAvant = $"{eleve.Prenom} {eleve.Nom}";
        eleve.Modifier(
            requete.Prenom, requete.Nom, requete.DateNaissance, requete.Sexe,
            requete.LieuNaissance, requete.EtablissementPrecedent, requete.PhotoNomFichier, requete.Adresse, DateTime.UtcNow);

        // Seuls les NOMS des champs modifiés sont consignés, jamais leurs valeurs (adresse, date de naissance : données personnelles d'un mineur). L'élève est désigné par son nom d'AVANT la
        // modification (celui qu'on retrouve dans les autres entrées) et son matricule, qui ne change jamais.
        if (champsModifies.Count > 0)
        {
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Eleve), eleveId,
                new Dictionary<string, object?> { ["Eleve"] = nomAvant, ["Matricule"] = eleve.NumeroMatricule, ["Champs"] = string.Join(", ", champsModifies) },
                module: ModulesAudit.Eleve);
        }

        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Noms lisibles des champs d'identité que la requête va réellement changer (comparaison avant l'écriture).</summary>
    private static List<string> ChampsModifies(Eleve eleve, ModifierEleveApiRequest requete)
    {
        static string? Vide(string? texte) => string.IsNullOrWhiteSpace(texte) ? null : texte.Trim();

        var champs = new List<string>();
        if (eleve.Prenom != requete.Prenom) champs.Add("Prénom");
        if (eleve.Nom != requete.Nom) champs.Add("Nom");
        if (eleve.DateNaissance.Date != requete.DateNaissance.Date) champs.Add("Date de naissance");
        if (Vide(eleve.Sexe) != Vide(requete.Sexe)) champs.Add("Sexe");
        if (Vide(eleve.LieuNaissance) != Vide(requete.LieuNaissance)) champs.Add("Lieu de naissance");
        if (Vide(eleve.EtablissementPrecedent) != Vide(requete.EtablissementPrecedent)) champs.Add("Établissement précédent");
        if (Vide(eleve.PhotoNomFichier) != Vide(requete.PhotoNomFichier)) champs.Add("Photo");
        if (Vide(eleve.Adresse) != Vide(requete.Adresse)) champs.Add("Adresse");
        return champs;
    }
}

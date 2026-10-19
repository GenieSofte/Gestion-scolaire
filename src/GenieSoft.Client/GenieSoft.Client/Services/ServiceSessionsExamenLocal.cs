using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ISessionExamenRepository. CreerSessionExamenAsync
/// reproduit fidèlement CreerSessionExamenHandler (Application, côté serveur) : tout élève actif
/// inscrit dans l'une des classes choisies devient candidat, sa classe capturée telle quelle (voir
/// CandidatExamen) — chaque classe doit appartenir à un niveau dont TypeExamenAssocie correspond au
/// type d'examen demandé (paramétré par établissement, voir NiveauClasse), jamais déduit d'un nom de
/// niveau codé en dur. EnregistrerResultatCandidatAsync reproduit de même EnregistrerResultatCandidatHandler :
/// la session bascule automatiquement à ResultatsRecus dès que tous ses candidats ont un résultat.
///
/// Ne revérifie PAS l'existence de l'année scolaire ni des classes via des exceptions applicatives
/// dédiées (RessourceReferenceeIntrouvableException/ErreurValidationException) — GenieSoft.Client ne
/// référence pas GenieSoft.Application (celui-ci dépend de MediatR/FluentValidation, inutiles côté
/// client) ; DomainException joue ce rôle ici, comme dans les autres services *Local.</summary>
public sealed class ServiceSessionsExamenLocal : ISessionExamenRepository
{
    public async Task<IReadOnlyList<SessionExamenApiDto>> ObtenirSessionsExamenAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalSessionExamenRepository(contexte);
        var sessions = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return sessions.Select(s => new SessionExamenApiDto(
            s.Id, (TypeExamenApi)s.Type, s.AnneeScolaireId, (EtapeSessionExamenApi)s.Etape)).ToList();
    }

    public async Task<IReadOnlyList<CandidatExamenApiDto>> ObtenirCandidatsAsync(Guid sessionId, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCandidatExamenRepository(contexte);
        var candidats = await repository.ObtenirParSessionAsync(sessionId, etablissementId, ct);

        return candidats.Select(c => new CandidatExamenApiDto(
            c.Id, c.EleveId, c.ClasseId, (ResultatExamenApi)c.Resultat)).ToList();
    }

    public async Task<Guid> CreerSessionExamenAsync(CreerSessionExamenApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.SessionExamenCreer, GardeDroits.MessageRefus("créer une session d'examen"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var anneesScolaires = new LocalAnneeScolaireRepository(contexte);
        var classes = new LocalClasseRepository(contexte);
        var niveauxClasses = new LocalNiveauClasseRepository(contexte);
        var inscriptions = new LocalInscriptionRepository(contexte);
        var eleves = new LocalEleveRepository(contexte);
        var sessions = new LocalSessionExamenRepository(contexte);
        var candidats = new LocalCandidatExamenRepository(contexte);

        var anneeScolaire = await anneesScolaires.ObtenirParIdAsync(requete.AnneeScolaireId, etablissementId, ct)
            ?? throw new DomainException("Année scolaire introuvable.");

        var typeDemande = (TypeExamen)requete.Type;
        var classesChoisies = new HashSet<Guid>(requete.ClasseIds);
        foreach (var classeId in classesChoisies)
        {
            var classe = await classes.ObtenirParIdAsync(classeId, etablissementId, ct)
                ?? throw new DomainException("Classe introuvable.");

            var niveau = await niveauxClasses.ObtenirParIdAsync(classe.NiveauClasseId, etablissementId, ct);
            if (niveau is null || niveau.TypeExamenAssocie != typeDemande)
                throw new DomainException($"La classe « {classe.Nom} » n'est pas associée à l'examen {typeDemande} — configurez l'association dans Paramètres → Académique.");
        }

        var toutesInscriptions = await inscriptions.ObtenirToutesAsync(etablissementId, ct);
        var tousEleves = await eleves.ObtenirTousAsync(etablissementId, ct);
        var elevesParId = tousEleves.ToDictionary(e => e.Id);

        var candidatsParEleve = new Dictionary<Guid, Guid>();
        foreach (var inscription in toutesInscriptions)
        {
            if (!classesChoisies.Contains(inscription.ClasseId)) continue;
            if (!elevesParId.TryGetValue(inscription.EleveId, out var eleve) || !eleve.Actif) continue;

            candidatsParEleve.TryAdd(inscription.EleveId, inscription.ClasseId);
        }

        if (candidatsParEleve.Count == 0)
            throw new DomainException("Aucun élève actif trouvé dans les classes sélectionnées.");

        var session = new SessionExamen(etablissementId, (TypeExamen)requete.Type, requete.AnneeScolaireId);
        sessions.Ajouter(session);

        foreach (var (eleveId, classeId) in candidatsParEleve)
        {
            candidats.Ajouter(new CandidatExamen(etablissementId, session.Id, eleveId, classeId));
        }

        await contexte.SaveChangesAsync(ct);

        return session.Id;
    }

    public async Task ExporterListeCandidatsAsync(Guid sessionId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.SessionExamenTransmettre, GardeDroits.MessageRefus("transmettre une liste de candidats"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var sessions = new LocalSessionExamenRepository(contexte);
        var session = await sessions.ObtenirParIdAsync(sessionId, etablissementId, ct)
            ?? throw new DomainException("Session d'examen introuvable.");

        session.Exporter(DateTime.UtcNow);

        await contexte.SaveChangesAsync(ct);
    }

    public async Task MarquerCandidatsConvoquesAsync(Guid sessionId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.SessionExamenConvoquer, GardeDroits.MessageRefus("convoquer des candidats"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var sessions = new LocalSessionExamenRepository(contexte);
        var session = await sessions.ObtenirParIdAsync(sessionId, etablissementId, ct)
            ?? throw new DomainException("Session d'examen introuvable.");

        session.MarquerConvoques(DateTime.UtcNow);

        await contexte.SaveChangesAsync(ct);
    }

    public async Task EnregistrerResultatCandidatAsync(Guid sessionId, Guid candidatId, ResultatExamenApi resultat, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CandidatExamenEnregistrerResultat, GardeDroits.MessageRefus("enregistrer le résultat d'un candidat"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var sessions = new LocalSessionExamenRepository(contexte);
        var candidats = new LocalCandidatExamenRepository(contexte);

        var session = await sessions.ObtenirParIdAsync(sessionId, etablissementId, ct)
            ?? throw new DomainException("Session d'examen introuvable.");

        if (session.Etape is not (EtapeSessionExamen.Convoques or EtapeSessionExamen.ResultatsRecus))
            throw new DomainException("Les candidats doivent d'abord être marqués convoqués.");

        var candidat = await candidats.ObtenirParIdAsync(candidatId, etablissementId, ct);
        if (candidat is null || candidat.SessionExamenId != session.Id)
            throw new DomainException("Candidat introuvable.");

        var maintenant = DateTime.UtcNow;
        candidat.DefinirResultat((ResultatExamen)resultat, maintenant);

        if (session.Etape == EtapeSessionExamen.Convoques)
        {
            var tousLesCandidats = await candidats.ObtenirParSessionAsync(session.Id, etablissementId, ct);
            if (tousLesCandidats.All(c => c.Resultat != ResultatExamen.EnAttente))
                session.MarquerResultatsRecus(maintenant);
        }

        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Point 12.1 de l'audit (retour en arrière) — même permission que la transmission
    /// elle-même. Ne touche jamais aux candidats (voir SessionExamen.AnnulerTransmission).</summary>
    public async Task AnnulerTransmissionAsync(Guid sessionId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.SessionExamenTransmettre, GardeDroits.MessageRefus("annuler la transmission d'une liste de candidats"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var sessions = new LocalSessionExamenRepository(contexte);
        var session = await sessions.ObtenirParIdAsync(sessionId, etablissementId, ct)
            ?? throw new DomainException("Session d'examen introuvable.");

        session.AnnulerTransmission(DateTime.UtcNow);

        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Point 12.1 de l'audit (retour en arrière) — même permission que la convocation
    /// elle-même. Ne touche jamais aux candidats (voir SessionExamen.AnnulerConvocation).</summary>
    public async Task AnnulerConvocationAsync(Guid sessionId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.SessionExamenConvoquer, GardeDroits.MessageRefus("annuler la convocation des candidats"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var sessions = new LocalSessionExamenRepository(contexte);
        var session = await sessions.ObtenirParIdAsync(sessionId, etablissementId, ct)
            ?? throw new DomainException("Session d'examen introuvable.");

        session.AnnulerConvocation(DateTime.UtcNow);

        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Point 12.2 de l'audit (ajout de classe après création) — même permission que la
    /// création (même opération, différée dans le temps) ; réplique le même filtre "élève actif
    /// inscrit" que CreerSessionExamenAsync ci-dessus.</summary>
    public async Task<int> AjouterClasseAsync(Guid sessionId, Guid classeId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.SessionExamenCreer, GardeDroits.MessageRefus("ajouter une classe à une session d'examen"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var classes = new LocalClasseRepository(contexte);
        var niveauxClasses = new LocalNiveauClasseRepository(contexte);
        var inscriptions = new LocalInscriptionRepository(contexte);
        var eleves = new LocalEleveRepository(contexte);
        var sessions = new LocalSessionExamenRepository(contexte);
        var candidats = new LocalCandidatExamenRepository(contexte);

        var session = await sessions.ObtenirParIdAsync(sessionId, etablissementId, ct)
            ?? throw new DomainException("Session d'examen introuvable.");

        if (session.Etape != EtapeSessionExamen.ListeConstituee)
            throw new DomainException("Une classe ne peut être ajoutée qu'avant la transmission de la liste des candidats.");

        var classe = await classes.ObtenirParIdAsync(classeId, etablissementId, ct)
            ?? throw new DomainException("Classe introuvable.");

        var niveau = await niveauxClasses.ObtenirParIdAsync(classe.NiveauClasseId, etablissementId, ct);
        if (niveau is null || niveau.TypeExamenAssocie != session.Type)
            throw new DomainException($"La classe « {classe.Nom} » n'est pas associée à l'examen {session.Type} — configurez l'association dans Paramètres → Académique.");

        var toutesInscriptions = await inscriptions.ObtenirToutesAsync(etablissementId, ct);
        var tousEleves = await eleves.ObtenirTousAsync(etablissementId, ct);
        var elevesParId = tousEleves.ToDictionary(e => e.Id);

        var candidatsExistants = await candidats.ObtenirParSessionAsync(session.Id, etablissementId, ct);
        var eleveIdsExistants = candidatsExistants.Select(c => c.EleveId).ToHashSet();

        var nouveauxCandidats = new Dictionary<Guid, Guid>();
        foreach (var inscription in toutesInscriptions)
        {
            if (inscription.ClasseId != classeId) continue;
            if (eleveIdsExistants.Contains(inscription.EleveId)) continue;
            if (!elevesParId.TryGetValue(inscription.EleveId, out var eleve) || !eleve.Actif) continue;

            nouveauxCandidats.TryAdd(inscription.EleveId, inscription.ClasseId);
        }

        if (nouveauxCandidats.Count == 0)
            throw new DomainException("Aucun nouvel élève actif trouvé dans cette classe.");

        foreach (var (eleveId, idClasse) in nouveauxCandidats)
        {
            candidats.Ajouter(new CandidatExamen(etablissementId, session.Id, eleveId, idClasse));
        }

        await contexte.SaveChangesAsync(ct);

        return nouveauxCandidats.Count;
    }

    /// <summary>Point 12.3 de l'audit (détection automatique des inscriptions) — lecture seule,
    /// aucune permission requise (même convention qu'ObtenirSessionsExamenAsync/ObtenirCandidatsAsync
    /// ci-dessus). Toujours vide une fois la session transmise.</summary>
    public async Task<IReadOnlyList<NouveauCandidatDetecteApiDto>> ObtenirCandidatsDetectesAsync(Guid sessionId, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var sessions = new LocalSessionExamenRepository(contexte);
        var session = await sessions.ObtenirParIdAsync(sessionId, etablissementId, ct);
        if (session is null || session.Etape != EtapeSessionExamen.ListeConstituee)
            return [];

        var candidats = new LocalCandidatExamenRepository(contexte);
        var inscriptions = new LocalInscriptionRepository(contexte);
        var eleves = new LocalEleveRepository(contexte);

        var detectes = await DetecterNouveauxCandidatsAsync(etablissementId, session, candidats, inscriptions, eleves, ct);

        return detectes.Select(kv => new NouveauCandidatDetecteApiDto(kv.Key, kv.Value)).ToList();
    }

    /// <summary>Point 12.3 de l'audit (détection automatique des inscriptions) — même permission
    /// que la création (même famille d'opération : constituer la liste de candidats). Re-détecte
    /// ici plutôt que de faire confiance à un instantané potentiellement périmé.</summary>
    public async Task<int> AjouterCandidatsDetectesAsync(Guid sessionId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.SessionExamenCreer, GardeDroits.MessageRefus("ajouter des candidats détectés automatiquement"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var sessions = new LocalSessionExamenRepository(contexte);
        var session = await sessions.ObtenirParIdAsync(sessionId, etablissementId, ct)
            ?? throw new DomainException("Session d'examen introuvable.");

        if (session.Etape != EtapeSessionExamen.ListeConstituee)
            throw new DomainException("De nouveaux candidats ne peuvent être ajoutés qu'avant la transmission de la liste.");

        var candidats = new LocalCandidatExamenRepository(contexte);
        var inscriptions = new LocalInscriptionRepository(contexte);
        var eleves = new LocalEleveRepository(contexte);

        var detectes = await DetecterNouveauxCandidatsAsync(etablissementId, session, candidats, inscriptions, eleves, ct);
        if (detectes.Count == 0)
            throw new DomainException("Aucun nouveau candidat détecté.");

        foreach (var (eleveId, classeId) in detectes)
        {
            candidats.Ajouter(new CandidatExamen(etablissementId, session.Id, eleveId, classeId));
        }

        await contexte.SaveChangesAsync(ct);

        return detectes.Count;
    }

    /// <summary>Logique partagée par ObtenirCandidatsDetectesAsync/AjouterCandidatsDetectesAsync —
    /// même filtre "élève actif inscrit dans une classe déjà représentée dans la session" que
    /// DetectionNouveauxCandidats côté Application (dupliqué ici, pas référencé : ce fichier ne
    /// dépend pas de GenieSoft.Application, voir le commentaire de tête de cette classe).</summary>
    private static async Task<Dictionary<Guid, Guid>> DetecterNouveauxCandidatsAsync(
        Guid etablissementId, SessionExamen session, LocalCandidatExamenRepository candidats,
        LocalInscriptionRepository inscriptions, LocalEleveRepository eleves, CancellationToken ct)
    {
        var candidatsExistants = await candidats.ObtenirParSessionAsync(session.Id, etablissementId, ct);
        var classesDejaIncluses = candidatsExistants.Select(c => c.ClasseId).ToHashSet();
        var eleveIdsExistants = candidatsExistants.Select(c => c.EleveId).ToHashSet();

        var toutesInscriptions = await inscriptions.ObtenirToutesAsync(etablissementId, ct);
        var tousEleves = await eleves.ObtenirTousAsync(etablissementId, ct);
        var elevesParId = tousEleves.ToDictionary(e => e.Id);

        var detectes = new Dictionary<Guid, Guid>();
        foreach (var inscription in toutesInscriptions)
        {
            if (!classesDejaIncluses.Contains(inscription.ClasseId)) continue;
            if (eleveIdsExistants.Contains(inscription.EleveId)) continue;
            if (!elevesParId.TryGetValue(inscription.EleveId, out var eleve) || !eleve.Actif) continue;

            detectes.TryAdd(inscription.EleveId, inscription.ClasseId);
        }

        return detectes;
    }
}

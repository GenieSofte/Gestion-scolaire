using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>
/// Lance un cycle de synchronisation immédiatement, puis un cycle par
/// intervalle tant que le service tourne. Chaque cycle ouvre son PROPRE
/// GenieSoftLocalDbContext (jamais celui de l'UI) pour ne jamais entrer en
/// collision avec ApplicationDistanteEnCours pendant qu'un ViewModel écrit
/// dans son propre contexte — les deux contextes pointent vers le même
/// fichier SQLite, dont le fournisseur gère nativement la concurrence
/// multi-connexions. Un cycle qui échoue (réseau indisponible, absence de
/// jeton en cache) ne fait jamais planter l'application : il est
/// simplement ignoré, le cycle suivant réessaiera.
/// </summary>
public sealed class ServiceSynchronisationArrierePlan
{
    private readonly TimeSpan _intervalle;
    private readonly Guid _appareilId;
    private readonly SemaphoreSlim _verrouCycle = new(1, 1);
    private CancellationTokenSource? _cts;
    private Task? _boucle;
    private long _curseurActuel;

    /// <summary>Résultat du dernier cycle de synchronisation abouti (aucun affichage).</summary>
    public ResultatSynchronisation? DernierResultat { get; private set; }

    /// <summary>Message de la dernière erreur d'un cycle, ou null si le dernier cycle a réussi.</summary>
    public string? DerniereErreur { get; private set; }

    /// <summary>Vrai si <see cref="DerniereErreur"/> vient spécifiquement d'une session
    /// expirée (2026-10-10, signalement réel sur ce poste) — jusqu'ici ce cas précis ne
    /// posait jamais de message du tout, laissant l'écran afficher le générique "vérifiez
    /// votre connexion" alors que le réseau n'y est pour rien. Permet à l'appelant (AppShell)
    /// de proposer une action "Se reconnecter" plutôt qu'un diagnostic réseau trompeur.</summary>
    public bool DerniereErreurEstSessionExpiree { get; private set; }

    public const string MessageConnexionHorsLigne =
        "Vous êtes connecté hors ligne : reconnectez-vous avec le serveur joignable pour envoyer vos modifications.";

    /// <summary>Vrai si le jeton gardé sur ce poste est celui de la personne connectée — seule condition pour synchroniser avec lui.</summary>
    public static bool JetonAppartientAuConnecte(Guid titulaireDuJeton, Guid? utilisateurConnecte) =>
        utilisateurConnecte is { } connecte && connecte == titulaireDuJeton;

    public ServiceSynchronisationArrierePlan(TimeSpan intervalle)
    {
        _intervalle = intervalle;
        _appareilId = GestionnaireAppareil.ObtenirOuGenererId(DossierDonneesLocal.Resoudre());
    }

    public void Demarrer()
    {
        if (_cts is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _boucle = ExecuterBoucleAsync(_cts.Token);
    }

    public void Arreter()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _boucle = null;
    }

    /// <summary>Déclenche un cycle immédiatement, sans attendre le prochain
    /// tour de la boucle automatique — "Synchroniser maintenant" du pied de
    /// sidebar (RAPPORT.md §78). Passe par le même verrou que la boucle
    /// automatique (<see cref="_verrouCycle"/>) : si un cycle automatique est
    /// déjà en cours, celui-ci attend simplement son tour plutôt que de
    /// s'exécuter en parallèle sur le même curseur.</summary>
    public Task SynchroniserMaintenantAsync(CancellationToken ct) => ExecuterUnCycleAsync(ct);

    private async Task ExecuterBoucleAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await ExecuterUnCycleAsync(ct);

            try
            {
                await Task.Delay(_intervalle, ct);
            }
            catch (TaskCanceledException)
            {
                return;
            }
        }
    }

    private async Task ExecuterUnCycleAsync(CancellationToken ct)
    {
        await _verrouCycle.WaitAsync(ct);
        EtatSynchronisation.DemarrerCycle();
        DerniereErreurEstSessionExpiree = false;
        try
        {
            await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            var session = await new GestionnaireSessionLocale(contexte).ObtenirAsync(ct);

            if (session is null)
            {
                return;
            }

            if (session.DateExpiration <= DateTime.UtcNow)
            {
                // Session en cache mais jeton expiré (JWT de 8h, jamais
                // rafraîchi par une connexion hors ligne) : distinct de
                // "jamais connecté" (session null, ci-dessus, laissé
                // inchangé) — sans ce cas, l'indicateur restait bloqué sur
                // son dernier état affiché indéfiniment (ou sur "Jamais
                // synchronisé" toute une session démarrée hors ligne).
                //
                // DerniereErreur posé ici depuis le 2026-10-10 (signalement
                // réel : "la synchronisation a un problème", poste resté
                // hors ligne plus de 24h après l'expiration du jeton) — ce
                // cas précis ne posait auparavant AUCUN message, laissant
                // AppShell afficher son texte générique "vérifiez votre
                // connexion" alors que le réseau et le serveur étaient tous
                // les deux parfaitement joignables, vérifié en reproduisant
                // ce même cycle depuis ce poste.
                DerniereErreur = "Votre session a expiré — reconnectez-vous en ligne pour reprendre la synchronisation.";
                DerniereErreurEstSessionExpiree = true;
                EtatSynchronisation.EnregistrerEchec(CauseEchecSynchro.Session);
                return;
            }

            if (!JetonAppartientAuConnecte(session.UtilisateurId, SessionUtilisateur.UtilisateurId))
            {
                // Connexion hors ligne (2026-10-27) : elle ne renouvelle pas le jeton gardé, qui peut être celui du compte précédent sur
                // ce poste. Synchroniser avec lui enverrait les changements de la personne connectée sous l'identité et les droits d'une
                // autre — d'où les acceptations des conditions refusées par le serveur. On attend une connexion en ligne.
                DerniereErreur = MessageConnexionHorsLigne;
                DerniereErreurEstSessionExpiree = true;
                EtatSynchronisation.EnregistrerEchec(CauseEchecSynchro.Session);
                return;
            }

            using var client = new HttpClient { BaseAddress = new Uri(ConfigurationClient.Actuelle.ApiBaseUrl) };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Jeton);
            client.DefaultRequestHeaders.Add("X-GenieSoft-Version", MiseAJourPoste.VersionActuelle); // Travail 14b : version minimale

            // « *complet » : un enseignant ne reçoit que ses classes ; un compte non enseignant doit donc re-tirer ce qu'il a filtré.
            string[] droits = [.. SessionUtilisateur.Permissions, .. SessionUtilisateur.EstEnseignant ? Array.Empty<string>() : ["*complet"]];
            _curseurActuel = await StockageCurseur.AjusterAuxDroitsAsync(contexte, droits, ct);

            var moteur = new MoteurSynchronisation(contexte);
            var resultat = await moteur.SynchroniserAsync(_appareilId, client, _curseurActuel, ct, session.UtilisateurId);
            await StockageCurseur.EcrireAsync(contexte, resultat.NouveauCurseur, ct);
            _curseurActuel = Math.Max(_curseurActuel, resultat.NouveauCurseur);
            DernierResultat = resultat;
            PerimetreSession.Invalider(); // nouvelles affectations ou fiche liée arrivées avec ce cycle (RAPPORT.md §143)

            // Matricules automatiques (RAPPORT.md §139) : après le push, le serveur connaît le mode choisi sur ce poste. Un échec ici
            // (serveur ancien, réseau coupé) ne fait pas échouer la synchronisation : le cycle suivant réessaiera.
            try
            {
                await ServiceMatriculesLocal.ReapprovisionnerAsync(contexte, client, _appareilId, ct);
            }
            catch (Exception) when (ct.IsCancellationRequested is false)
            {
            }

            // Finances, Travail 3 (§4.3) : un frais obligatoire ajouté sur un autre poste pendant qu'on inscrivait hors ligne est appliqué ici,
            // sans doublon (clé métier). Réservé à qui peut créer des frais : le serveur refuserait l'envoi des autres. Un échec ne fait pas
            // échouer la synchronisation : le cycle suivant réessaiera.
            if (GardeDroits.Autorise(CodesPermission.EcheancierCreer))
            {
                try
                {
                    await FacturationAutomatiqueLocale.RattraperAsync(contexte, ConfigurationClient.Actuelle.EtablissementId, "rattrapage après synchronisation", ct);
                    await contexte.SaveChangesAsync(ct);
                }
                catch (Exception) when (ct.IsCancellationRequested is false)
                {
                }
            }

            DerniereErreur = null;
            EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow);
        }
        catch (HttpRequestException e) when (ct.IsCancellationRequested is false)
        {
            DerniereErreur = MessageEchecReseau(e.StatusCode);
            EtatSynchronisation.EnregistrerEchec(CauseReseau(e.StatusCode));
        }
        catch (Exception e) when (ct.IsCancellationRequested is false)
        {
            // Travail 10e : jamais un message technique à l'écran ; nos propres messages (poste trop ancien…) passent tels quels.
            DerniereErreur = e is InvalidOperationException && e.Message == MoteurSynchronisation.MessagePosteTropAncien
                ? e.Message
                : TraducteurErreurs.VersMessageHumain(e);
            var trop = e is InvalidOperationException && e.Message == MoteurSynchronisation.MessagePosteTropAncien;
            // Un cycle qui échoue (réseau, serveur indisponible, jeton
            // expiré entre l'instant de la lecture et l'appel) ne doit
            // jamais faire planter l'application — le prochain cycle
            // réessaiera. Voir la doc de classe. EtatSynchronisation ne
            // stocke jamais le détail de l'exception, seulement le binaire.
            EtatSynchronisation.EnregistrerEchec(trop ? CauseEchecSynchro.PosteTropAncien : CauseEchecSynchro.Autre);
        }
        finally
        {
            // Filet de sécurité pour le retour anticipé "session absente"
            // (ci-dessus) : ce chemin ne passe par aucun des deux catch ni
            // par EnregistrerReussite, donc rien d'autre ne lèverait
            // EstEnCours — TerminerCycle() est idempotent (sans effet si
            // EnregistrerReussite/EnregistrerEchec l'a déjà fait).
            EtatSynchronisation.TerminerCycle();
            _verrouCycle.Release();
        }
    }

    /// <summary>Travail 10e : le message affiché quand le serveur refuse ou ne répond pas. Jamais le texte technique de l'exception.</summary>
    /// <summary>Travail 17d : injoignable, surchargé ou en redémarrage = hors ligne ; 401/403 = session ; le reste = refus.</summary>
    public static CauseEchecSynchro CauseReseau(System.Net.HttpStatusCode? statut) => statut switch
    {
        null or System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.RequestTimeout => CauseEchecSynchro.HorsLigne,
        System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden => CauseEchecSynchro.Session,
        >= System.Net.HttpStatusCode.InternalServerError => CauseEchecSynchro.HorsLigne,
        _ => CauseEchecSynchro.Refus,
    };

    public static string MessageEchecReseau(System.Net.HttpStatusCode? statut) => statut switch
    {
        System.Net.HttpStatusCode.TooManyRequests => "Le serveur reçoit beaucoup de demandes : la synchronisation reprendra seule dans une minute. Vos saisies sont conservées.",
        System.Net.HttpStatusCode.RequestEntityTooLarge => "Un envoi était trop volumineux pour le serveur. Vos saisies sont conservées ; contactez l'assistance si cela se répète.",
        System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden => "Le serveur a refusé la synchronisation pour ce compte. Reconnectez-vous ; vos saisies sont conservées.",
        null => "Réseau ou serveur indisponible : la synchronisation reprendra dès que la connexion revient. Vos saisies sont conservées.",
        _ => "Le serveur n'a pas pu traiter la synchronisation pour le moment. Elle reprendra seule ; vos saisies sont conservées.",
    };
}

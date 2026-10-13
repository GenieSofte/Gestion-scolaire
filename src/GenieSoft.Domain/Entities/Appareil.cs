using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Appareil : EntiteEtablissement
{
    public string NomAppareil { get; private set; } = null!;
    public string TypeAppareil { get; private set; } = null!;
    public DateTime? DerniereSync { get; private set; }
    public string? EmpreinteMaterielle { get; private set; }
    public StatutLicenceAppareil StatutLicence { get; private set; }
    public DateTime? DateDebutAttente { get; private set; }
    public DateTime? DateValidation { get; private set; }
    public string? EmpreinteSecondaire { get; private set; }
    public StatutLicenceAppareil StatutSecondaire { get; private set; } = StatutLicenceAppareil.EnAttente;
    public DateTime? DateDebutAttenteSecondaire { get; private set; }
    public DateTime? DateValidationSecondaire { get; private set; }

    private Appareil()
    {
    }

    public Appareil(Guid etablissementId, string nomAppareil, string typeAppareil)
    {
        if (string.IsNullOrWhiteSpace(nomAppareil))
            throw new DomainException("Le nom de l'appareil est obligatoire.");
        if (string.IsNullOrWhiteSpace(typeAppareil))
            throw new DomainException("Le type d'appareil est obligatoire.");
        Garde.Longueur(nomAppareil, 150, "Le nom de l'appareil");
        Garde.Longueur(typeAppareil, 50, "Le type d'appareil");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NomAppareil = nomAppareil;
        TypeAppareil = typeAppareil;
        DateCreation = DateTime.UtcNow;
        StatutLicence = StatutLicenceAppareil.EnAttente;
        DateDebutAttente = DateCreation;
    }

    /// <summary>Réutilise l'identifiant déjà généré côté client (GestionnaireAppareil) plutôt que
    /// d'en générer un second côté serveur — un appareil physique doit garder une seule identité
    /// cohérente partout (push/pull, tag des conflits, et maintenant cet enregistrement).</summary>
    public Appareil(Guid id, Guid etablissementId, string nomAppareil, string typeAppareil)
        : this(etablissementId, nomAppareil, typeAppareil)
    {
        if (id == Guid.Empty)
            throw new DomainException("L'identifiant de l'appareil est obligatoire.");

        Id = id;
    }

    public void MarquerSynchronise(DateTime dateSync, DateTime maintenant)
    {
        DerniereSync = dateSync;
        MarquerModifie(maintenant);
    }

    /// <summary>Met à jour l'empreinte matérielle connue pour cet appareil — appelée à
    /// chaque cycle de synchronisation et à chaque connexion (voir CreerAppareilHandler,
    /// EnregistrerContactLicenceAppareilHandler). Une empreinte vide (ancien client non mis
    /// à jour) ne modifie rien. Le poste PRINCIPAL (EmpreinteMaterielle/StatutLicence/
    /// DateDebutAttente/DateValidation) n'est plus jamais modifié par une empreinte
    /// différente — correction du défaut C4 (revue finale du 2026-10-13) : deux machines
    /// alternant leurs synchronisations sous le même AppareilId maintenaient sinon le délai
    /// de grâce perpétuellement repoussé. Une empreinte différente de la principale va dans
    /// un second emplacement dédié, avec son propre cycle en-attente/délai-de-grâce/bloqué,
    /// SAUF si elle est strictement identique à l'empreinte secondaire déjà connue (sinon la
    /// même "copie" reconnue à chaque synchro repousserait sans fin son propre délai, le
    /// même bug que ci-dessus, juste décalé d'un emplacement) ou si cet emplacement est déjà
    /// Refuse (refus permanent, jamais réinitialisé). L'emplacement secondaire ne peut
    /// contenir qu'une seule empreinte : tant qu'il est occupé (EnAttente ou Refuse), une
    /// empreinte distincte n'est pas persistée et ne peut pas l'évincer.</summary>
    public void EnregistrerContact(string empreinteMaterielle, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(empreinteMaterielle))
        {
            return;
        }

        if (EmpreinteMaterielle is null)
        {
            EmpreinteMaterielle = empreinteMaterielle;
            MarquerModifie(maintenant);
            return;
        }

        if (empreinteMaterielle == EmpreinteMaterielle)
        {
            MarquerModifie(maintenant);
            return;
        }

        if (EmpreinteSecondaire is null)
        {
            EmpreinteSecondaire = empreinteMaterielle;
            StatutSecondaire = StatutLicenceAppareil.EnAttente;
            DateDebutAttenteSecondaire = maintenant;
        }
        // Sinon : l'emplacement secondaire est déjà occupé. Si c'est la même empreinte, on
        // ne touche ni à son statut (Refuse reste Refuse) ni à son délai de grâce (EnAttente
        // garde sa date d'origine) — cas déjà couvert, rien à faire de plus ici. Si c'est une
        // TROISIÈME empreinte distincte, on ne persiste rien pour elle : un seul emplacement
        // secondaire en V1 (voir EvaluerLicencePour, qui la bloque déjà par défaut) — sinon
        // elle évincerait l'occupant actuel et réinitialiserait un Refuse déjà posé, rouvrant
        // exactement le défaut C4 d'un cran plus loin (trouvé par la revue de cette tâche).

        MarquerModifie(maintenant);
    }

    public void Valider(DateTime maintenant)
    {
        StatutLicence = StatutLicenceAppareil.Autorise;
        DateValidation = maintenant;
        MarquerModifie(maintenant);
    }

    public void Refuser(DateTime maintenant)
    {
        StatutLicence = StatutLicenceAppareil.Refuse;
        DateValidation = maintenant;
        MarquerModifie(maintenant);
    }

    /// <summary>Promeut l'empreinte secondaire en poste principal — le système ne sait pas
    /// laquelle des deux machines est "la vraie", seulement qu'une seule à la fois peut être
    /// liée : autoriser la secondaire revient à transférer la liaison vers elle.</summary>
    public void ValiderSecondaire(DateTime maintenant)
    {
        if (EmpreinteSecondaire is null)
            throw new DomainException("Aucune empreinte secondaire en attente pour cet appareil.");

        EmpreinteMaterielle = EmpreinteSecondaire;
        StatutLicence = StatutLicenceAppareil.Autorise;
        DateValidation = maintenant;
        EmpreinteSecondaire = null;
        StatutSecondaire = StatutLicenceAppareil.EnAttente;
        DateDebutAttenteSecondaire = null;
        DateValidationSecondaire = null;
        MarquerModifie(maintenant);
    }

    public void RefuserSecondaire(DateTime maintenant)
    {
        if (EmpreinteSecondaire is null)
            throw new DomainException("Aucune empreinte secondaire en attente pour cet appareil.");

        StatutSecondaire = StatutLicenceAppareil.Refuse;
        DateValidationSecondaire = maintenant;
        MarquerModifie(maintenant);
    }

    /// <summary>Évalue le statut et le blocage du point de vue de l'empreinte qui appelle
    /// (correction C4) : l'empreinte principale suit les règles historiques
    /// (<see cref="EstBloque"/>), l'empreinte secondaire connue suit son propre cycle
    /// indépendant, et toute AUTRE empreinte (une troisième machine, cas limite non finement
    /// géré en V1 — un seul emplacement secondaire) est bloquée par défaut tant qu'aucun
    /// opérateur n'a statué.</summary>
    public (StatutLicenceAppareil Statut, bool EstBloque) EvaluerLicencePour(
        string? empreinteAppelant, DateTime maintenant, TimeSpan delaiDeGrace)
    {
        if (string.IsNullOrWhiteSpace(empreinteAppelant) || empreinteAppelant == EmpreinteMaterielle)
        {
            return (StatutLicence, EstBloque(maintenant, delaiDeGrace));
        }

        if (empreinteAppelant == EmpreinteSecondaire)
        {
            var bloque = StatutSecondaire switch
            {
                StatutLicenceAppareil.Refuse => true,
                StatutLicenceAppareil.EnAttente => DateDebutAttenteSecondaire is { } debut
                    && maintenant - debut > delaiDeGrace,
                _ => false,
            };
            return (StatutSecondaire, bloque);
        }

        return (StatutLicenceAppareil.EnAttente, true);
    }

    /// <summary>Un appareil refusé est toujours bloqué. Un appareil en attente est bloqué
    /// seulement après <paramref name="delaiDeGrace"/> (72h en production) écoulées depuis
    /// <see cref="DateDebutAttente"/> — le temps que l'opérateur traite la demande sans
    /// interrompre un établissement en plein fonctionnement. Un appareil autorisé n'est
    /// jamais bloqué par cette méthode. DateDebutAttente null (ligne reconstruite par
    /// synchronisation générique sans ce champ, voir Task 17) ferme par défaut sur
    /// DateCreation plutôt que de ne jamais bloquer (défense en profondeur de C3/C4).</summary>
    public bool EstBloque(DateTime maintenant, TimeSpan delaiDeGrace) => StatutLicence switch
    {
        StatutLicenceAppareil.Refuse => true,
        StatutLicenceAppareil.EnAttente => maintenant - (DateDebutAttente ?? DateCreation) > delaiDeGrace,
        _ => false,
    };
}

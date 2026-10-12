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
    /// chaque cycle de synchronisation (voir CreerAppareilHandler). Une empreinte vide
    /// (ancien client non mis à jour) ne modifie rien. Une empreinte différente de celle
    /// déjà connue (copie du dossier d'installation sur un autre poste, ou changement
    /// matériel légitime) repasse l'appareil en attente avec un nouveau délai de grâce —
    /// les deux cas méritent le même traitement : un nouveau regard de l'opérateur.</summary>
    public void EnregistrerContact(string empreinteMaterielle, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(empreinteMaterielle))
        {
            return;
        }

        if (EmpreinteMaterielle is not null && EmpreinteMaterielle != empreinteMaterielle)
        {
            StatutLicence = StatutLicenceAppareil.EnAttente;
            DateDebutAttente = maintenant;
        }

        EmpreinteMaterielle = empreinteMaterielle;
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

    /// <summary>Un appareil refusé est toujours bloqué. Un appareil en attente est bloqué
    /// seulement après <paramref name="delaiDeGrace"/> (72h en production) écoulées depuis
    /// <see cref="DateDebutAttente"/> — le temps que l'opérateur traite la demande sans
    /// interrompre un établissement en plein fonctionnement. Un appareil autorisé n'est
    /// jamais bloqué par cette méthode.</summary>
    public bool EstBloque(DateTime maintenant, TimeSpan delaiDeGrace) => StatutLicence switch
    {
        StatutLicenceAppareil.Refuse => true,
        StatutLicenceAppareil.EnAttente => DateDebutAttente is { } debut && maintenant - debut > delaiDeGrace,
        _ => false,
    };
}

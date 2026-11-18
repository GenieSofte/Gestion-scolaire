using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

public sealed class Utilisateur : EntiteEtablissement
{
    public string NomUtilisateur { get; private set; } = null!;
    public string MotDePasseHash { get; private set; } = null!;
    public string NomComplet { get; private set; } = null!;
    public string? Telephone { get; private set; }
    public string? Email { get; private set; }
    public bool Actif { get; private set; }
    /// <summary>Le compte qui a créé l'école, ou celui à qui il l'a transmis : un seul par établissement. Personne d'autre ne peut
    /// changer son rôle, le désactiver ni réinitialiser son mot de passe, et lui-même ne peut que transmettre ce titre (RAPPORT.md §154).</summary>
    public bool EstAdministrateurPrincipal { get; private set; }
    public DateTime? DerniereConnexion { get; private set; }
    public int TentativesEchec { get; private set; }
    public DateTime? VerrouilleJusquA { get; private set; }
    public bool DoitChangerMotDePasse { get; private set; }
    public int Version { get; private set; }

    /// <summary>Repris dans chaque jeton de connexion : le changer invalide tous les jetons déjà émis (mot de passe changé ou
    /// réinitialisé, compte désactivé, rôle modifié). Distinct de <see cref="Version"/>, qui change aussi à chaque connexion.</summary>
    public Guid TamponSecurite { get; private set; }

    /// <summary>Date limite d'usage du mot de passe temporaire ; null quand l'utilisateur a choisi son mot de passe.</summary>
    public DateTime? MotDePasseTemporaireExpireLe { get; private set; }

    /// <summary>Renseigné quand le support GénieSchool a réinitialisé ce mot de passe (récupération assistée) : affiché au titulaire à sa
    /// connexion suivante, pour qu'aucune intervention ne passe inaperçue. Effacé dès qu'il choisit son mot de passe.</summary>
    public DateTime? ReinitialiseParSupportLe { get; private set; }

    private Utilisateur()
    {
    }

    public Utilisateur(
        Guid etablissementId, string nomUtilisateur, string motDePasseHash, string nomComplet,
        string? telephone = null, string? email = null, bool doitChangerMotDePasse = false)
    {
        if (string.IsNullOrWhiteSpace(nomUtilisateur))
            throw new DomainException("Le nom d'utilisateur est obligatoire.");
        if (nomUtilisateur.Length > 100)
            throw new DomainException("Le nom d'utilisateur ne doit pas dépasser 100 caractères.");
        if (string.IsNullOrWhiteSpace(motDePasseHash))
            throw new DomainException("Le mot de passe est obligatoire.");
        if (string.IsNullOrWhiteSpace(nomComplet))
            throw new DomainException("Le nom complet est obligatoire.");
        if (nomComplet.Length > 200)
            throw new DomainException("Le nom complet ne doit pas dépasser 200 caractères.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NomUtilisateur = nomUtilisateur;
        MotDePasseHash = motDePasseHash;
        NomComplet = nomComplet;
        Telephone = telephone;
        Email = email;
        DoitChangerMotDePasse = doitChangerMotDePasse;
        Actif = true;
        TentativesEchec = 0;
        Version = 1;
        TamponSecurite = Guid.NewGuid();
        DateCreation = DateTime.UtcNow;
        if (doitChangerMotDePasse)
            MotDePasseTemporaireExpireLe = DateCreation + PolitiqueConnexion.DureeValiditeMotDePasseTemporaire;
    }

    public bool EstVerrouille(DateTime maintenant) =>
        VerrouilleJusquA.HasValue && VerrouilleJusquA.Value > maintenant;

    public bool MotDePasseTemporaireExpire(DateTime maintenant) =>
        DoitChangerMotDePasse && MotDePasseTemporaireExpireLe.HasValue && MotDePasseTemporaireExpireLe.Value <= maintenant;

    public void RenouvelerTamponSecurite(DateTime maintenant)
    {
        TamponSecurite = Guid.NewGuid();
        Version++;
        MarquerModifie(maintenant);
    }

    public void EnregistrerEchecConnexion(DateTime maintenant, int seuilTentatives, TimeSpan dureeVerrouillage)
    {
        if (seuilTentatives <= 0)
            throw new ArgumentOutOfRangeException(nameof(seuilTentatives), "Le seuil de tentatives doit être positif.");

        // AUDIT Z3 : un verrouillage expiré remet le compteur à zéro ; sinon un seul échec toutes les 15 minutes gardait le compte bloqué.
        if (VerrouilleJusquA.HasValue && VerrouilleJusquA.Value <= maintenant)
        {
            TentativesEchec = 0;
            VerrouilleJusquA = null;
        }

        TentativesEchec++;
        if (TentativesEchec >= seuilTentatives)
            VerrouilleJusquA = maintenant.Add(dureeVerrouillage);

        Version++;
        MarquerModifie(maintenant);
    }

    public void EnregistrerConnexionReussie(DateTime maintenant)
    {
        TentativesEchec = 0;
        VerrouilleJusquA = null;
        DerniereConnexion = maintenant;
        Version++;
        MarquerModifie(maintenant);
    }

    public void ChangerMotDePasse(string nouveauHash, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nouveauHash))
            throw new DomainException("Le mot de passe est obligatoire.");
        if (nouveauHash == MotDePasseHash)
            throw new DomainException("Le nouveau mot de passe doit être différent de l'actuel.");

        MotDePasseHash = nouveauHash;
        DoitChangerMotDePasse = false;
        MotDePasseTemporaireExpireLe = null;
        ReinitialiseParSupportLe = null;
        TentativesEchec = 0;
        VerrouilleJusquA = null;
        TamponSecurite = Guid.NewGuid();
        Version++;
        MarquerModifie(maintenant);
    }

    public void ReinitialiserMotDePasse(string hashTemporaire, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(hashTemporaire))
            throw new DomainException("Le mot de passe est obligatoire.");

        MotDePasseHash = hashTemporaire;
        DoitChangerMotDePasse = true;
        MotDePasseTemporaireExpireLe = maintenant + PolitiqueConnexion.DureeValiditeMotDePasseTemporaire;
        ReinitialiseParSupportLe = null;
        TentativesEchec = 0;
        VerrouilleJusquA = null;
        TamponSecurite = Guid.NewGuid();
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Récupération assistée par le support GénieSchool (administrateur ayant perdu mot de passe ET codes de secours) : mot de passe
    /// temporaire valable 24 h, à remplacer dès la connexion, et marque <see cref="ReinitialiseParSupportLe"/> montrée au titulaire.</summary>
    public void ReinitialiserMotDePasseParSupport(string hashTemporaire, DateTime maintenant)
    {
        ReinitialiserMotDePasse(hashTemporaire, maintenant);
        MotDePasseTemporaireExpireLe = maintenant + PolitiqueConnexion.DureeValiditeMotDePasseSupport;
        ReinitialiseParSupportLe = maintenant;
    }

    public void Desactiver(DateTime maintenant)
    {
        Actif = false;
        TamponSecurite = Guid.NewGuid();
        Version++;
        MarquerModifie(maintenant);
    }

    public void Activer(DateTime maintenant)
    {
        Actif = true;
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Appelé seulement par l'amorçage de l'école et par la transmission (qui retire le titre à l'ancien titulaire).</summary>
    public void DefinirAdministrateurPrincipal(bool estPrincipal, DateTime maintenant)
    {
        EstAdministrateurPrincipal = estPrincipal;
        Version++;
        MarquerModifie(maintenant);
    }
}

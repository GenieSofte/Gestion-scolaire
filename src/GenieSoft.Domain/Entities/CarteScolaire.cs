using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

/// <summary>Une carte d'identité scolaire émise (RAPPORT.md §127.6-D, lot 2). Le numéro « matricule · année · rang » (« CSB-0142 · 26 · 1 ») est unique
/// sans compteur partagé : le matricule l'est déjà dans l'établissement, et le rang compte les cartes de l'élève pour l'année. Deux postes hors ligne
/// ne peuvent donc pas émettre deux numéros différents pour la même carte ; le serveur refuse une seconde carte valable au push.
/// Une carte « Valable » devient « Remplacée » (motif obligatoire) ou « Perdue », jamais l'inverse : la suivante prend le rang suivant.</summary>
public sealed class CarteScolaire : EntiteEtablissement
{
    public const int LongueurNumeroMax = 80;
    public const int LongueurMotifMax = 300;
    public const int LongueurCode = CodeVerificationCarte.LongueurCode;

    public Guid EleveId { get; private set; }
    public Guid InscriptionId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public int Rang { get; private set; }
    public string Numero { get; private set; } = string.Empty;
    public StatutCarteScolaire Statut { get; private set; }
    public DateTime EmiseLe { get; private set; }
    public Guid? EmiseParId { get; private set; }

    /// <summary>Pourquoi la carte n'est plus valable (remplacement ou perte) ; null tant qu'elle l'est.</summary>
    public string? MotifFinValidite { get; private set; }

    public DateTime? FinValiditeLe { get; private set; }

    /// <summary>Le code court de la carte (RAPPORT.md §231) : 8 signes sans 0, O, 1, I ni L, imprimé sous le QR et dans son lien
    /// (<see cref="CodeVerificationCarte.Lien"/>). Null pour une carte établie avant : elle garde son ancien QR et son code de contrôle.</summary>
    public string? Code { get; private set; }

    private CarteScolaire()
    {
    }

    /// <summary>Établit une carte. Sans matricule (facultatif depuis §221), le numéro est le code de la carte, unique dans l'école lui aussi.
    /// <paramref name="code"/> : celui de l'aperçu (<see cref="CodeVerificationCarte.CodeCarte"/>) ; à défaut, un code tiré au hasard.</summary>
    public static CarteScolaire Emettre(
        Guid etablissementId, Guid eleveId, Guid inscriptionId, Guid anneeScolaireId, string? matricule, int anneeDebut, int rang,
        Guid? emiseParId, DateTime maintenant, string? code = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (inscriptionId == Guid.Empty)
            throw new DomainException("L'inscription est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (rang < 1)
            throw new DomainException("Le rang d'émission d'une carte commence à 1.");

        code ??= CodeVerificationCarte.NouveauCode();
        if (!CodeVerificationCarte.EstCode(code, LongueurCode))
            throw new DomainException("Le code d'une carte compte 8 signes, sans 0, O, 1, I ni L.");

        var numero = string.IsNullOrWhiteSpace(matricule) ? code : ComposerNumero(matricule, anneeDebut, rang);
        Garde.Longueur(numero, LongueurNumeroMax, "Le numéro de carte");

        return new CarteScolaire
        {
            Id = Guid.NewGuid(),
            EtablissementId = etablissementId,
            EleveId = eleveId,
            InscriptionId = inscriptionId,
            AnneeScolaireId = anneeScolaireId,
            Rang = rang,
            Numero = numero,
            Code = code,
            Statut = StatutCarteScolaire.Valable,
            EmiseLe = maintenant,
            EmiseParId = emiseParId,
            DateCreation = maintenant,
        };
    }

    /// <summary>« CSB-0142-26-1 » : l'année de début sur deux chiffres. Les cartes émises avant le §208 gardent leur « CSB-0142 · 26 · 1 » : leur QR et
    /// leur code de contrôle portent ce numéro exact ; la saisie à la main ignore les séparateurs (<see cref="Common.CodeVerificationCarte.NormaliserNumero"/>).</summary>
    public static string ComposerNumero(string matricule, int anneeDebut, int rang) =>
        $"{matricule.Trim()}-{anneeDebut % 100:00}-{rang}";

    /// <summary>Le rang de la prochaine carte de l'élève pour l'année : une de plus que toutes celles déjà émises, quel que soit leur statut.</summary>
    public static int RangSuivant(IEnumerable<CarteScolaire> cartes, Guid eleveId, Guid anneeScolaireId) =>
        cartes.Where(c => c.EleveId == eleveId && c.AnneeScolaireId == anneeScolaireId && !c.EstSupprime)
            .Select(c => c.Rang).DefaultIfEmpty(0).Max() + 1;

    /// <summary>La carte valable de l'élève pour l'année ; null s'il n'en a pas.</summary>
    public static CarteScolaire? CarteValable(IEnumerable<CarteScolaire> cartes, Guid eleveId, Guid anneeScolaireId) =>
        cartes.FirstOrDefault(c => c.EleveId == eleveId && c.AnneeScolaireId == anneeScolaireId && !c.EstSupprime
                                   && c.Statut == StatutCarteScolaire.Valable);

    public void Remplacer(string? motif, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(motif))
            throw new DomainException("Indiquez le motif du remplacement.");

        MettreFin(StatutCarteScolaire.Remplacee, motif, maintenant);
    }

    public void DeclarerPerdue(string? motif, DateTime maintenant) => MettreFin(StatutCarteScolaire.Perdue, motif, maintenant);

    private void MettreFin(StatutCarteScolaire nouveauStatut, string? motif, DateTime maintenant)
    {
        if (Statut != StatutCarteScolaire.Valable)
        {
            var etat = Statut == StatutCarteScolaire.Perdue ? "déclarée perdue" : "remplacée";
            throw new DomainException($"La carte n° {Numero} n'est plus valable ({etat}) : elle ne peut plus changer de statut.");
        }

        var propre = TexteNormalise.Nettoyer(motif);
        Garde.Longueur(propre, LongueurMotifMax, "Le motif");

        Statut = nouveauStatut;
        MotifFinValidite = propre.Length == 0 ? null : propre;
        FinValiditeLe = maintenant;
        MarquerModifie(maintenant);
    }
}

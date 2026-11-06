using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

/// <summary>Ce que le conseil de classe a décidé pour un élève, une classe et une période (RAPPORT.md §121, lot 4 du §114.9) : la conduite et le travail
/// (cases du bulletin), la distinction, la décision (Passe, Redouble…) et l'appréciation générale. Une ligne existe dès que le conseil a été enregistré
/// pour cet élève : le bulletin affiche alors ces choix (vides compris) et non plus les propositions automatiques du moteur.
/// <see cref="MotifEcart"/> : pourquoi la distinction ou la décision retenues diffèrent de la proposition automatique (obligatoire dans ce cas).</summary>
public sealed class DecisionConseilClasse : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid ClasseId { get; private set; }
    public Guid PeriodeId { get; private set; }
    public string? Conduite { get; private set; }
    public string? Travail { get; private set; }
    public string? Distinction { get; private set; }
    public string? Decision { get; private set; }
    public string? AppreciationGenerale { get; private set; }
    public string? MotifEcart { get; private set; }

    /// <summary>Note de conduite baissée au conseil (spec 2026-11-06) ; vide : l'élève garde la note de conduite par défaut de l'école.</summary>
    public decimal? NoteConduite { get; private set; }

    public string? MotifConduite { get; private set; }
    public Guid? AuteurId { get; private set; }

    private DecisionConseilClasse()
    {
    }

    public DecisionConseilClasse(
        Guid etablissementId, Guid eleveId, Guid classeId, Guid periodeId,
        string? conduite, string? travail, string? distinction, string? decision, string? appreciationGenerale, string? motifEcart, Guid? auteurId,
        decimal? noteConduite = null, string? motifConduite = null, decimal? noteConduiteParDefaut = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        if (periodeId == Guid.Empty)
            throw new DomainException("La période est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        ClasseId = classeId;
        PeriodeId = periodeId;
        DateCreation = DateTime.UtcNow;
        Appliquer(conduite, travail, distinction, decision, appreciationGenerale, motifEcart, auteurId, noteConduite, motifConduite, noteConduiteParDefaut);
    }

    /// <summary>Remplace les choix du conseil. Le motif d'écart n'est gardé que s'il est renseigné ; sa présence obligatoire se contrôle avec les propositions
    /// (<see cref="ReglesConseilClasse.ValiderMotifEcart"/>), que seul l'appelant connaît.</summary>
    public void Enregistrer(
        string? conduite, string? travail, string? distinction, string? decision, string? appreciationGenerale, string? motifEcart,
        Guid? auteurId, DateTime maintenant, decimal? noteConduite = null, string? motifConduite = null, decimal? noteConduiteParDefaut = null)
    {
        Appliquer(conduite, travail, distinction, decision, appreciationGenerale, motifEcart, auteurId, noteConduite, motifConduite, noteConduiteParDefaut);
        MarquerModifie(maintenant);
    }

    private void Appliquer(
        string? conduite, string? travail, string? distinction, string? decision, string? appreciationGenerale, string? motifEcart, Guid? auteurId,
        decimal? noteConduite, string? motifConduite, decimal? noteConduiteParDefaut)
    {
        ReglesConseilClasse.ValiderAppreciationGenerale(appreciationGenerale).LeverSiInvalide();
        Garde.Longueur(conduite, ReglesConseilClasse.LongueurChoixMax, "La conduite");
        Garde.Longueur(travail, ReglesConseilClasse.LongueurChoixMax, "Le travail");
        Garde.Longueur(distinction, ReglesConseilClasse.LongueurChoixMax, "La distinction");
        Garde.Longueur(decision, ReglesConseilClasse.LongueurChoixMax, "La décision");
        Garde.Longueur(motifEcart, ReglesConseilClasse.LongueurMotifEcartMax, "Le motif");
        if (noteConduite is { } note && noteConduiteParDefaut is { } defaut && note == defaut)
        {
            noteConduite = null;
        }

        ReglesConseilClasse.ValiderNoteConduite(noteConduite, motifConduite, noteConduiteParDefaut).LeverSiInvalide();

        Conduite = Vide(conduite);
        Travail = Vide(travail);
        Distinction = Vide(distinction);
        Decision = Vide(decision);
        AppreciationGenerale = Vide(appreciationGenerale);
        MotifEcart = Vide(motifEcart);
        AuteurId = auteurId;
        NoteConduite = noteConduite;
        MotifConduite = noteConduite is null ? null : Vide(motifConduite);
    }

    private static string? Vide(string? texte)
    {
        var propre = TexteNormalise.Nettoyer(texte);
        return propre.Length == 0 ? null : propre;
    }
}

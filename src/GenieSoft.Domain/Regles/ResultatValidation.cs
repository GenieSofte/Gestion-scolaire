using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Regles;

/// <summary>Un message rattaché à UN champ du formulaire (« DateFin », « Libelle »…) : l'interface l'affiche sous le champ
/// concerné, un service local ou un handler n'en retient que le premier.</summary>
public sealed record ErreurChamp(string Champ, string Message);

/// <summary>Résultat d'une règle de validation de l'onglet Paramètres &gt; Académique (RAPPORT.md §96, Phase 1) : des
/// <see cref="Erreurs"/> qui BLOQUENT l'enregistrement et des <see cref="Avertissements"/> qui informent sans bloquer
/// (durée inhabituelle d'une année, trou entre deux périodes…). Les règles sont des fonctions pures : la MÊME règle sert à
/// l'interface (message sous le champ), au service local hors ligne et au handler serveur, donc le même texte partout.</summary>
public sealed class ResultatValidation
{
    private readonly List<ErreurChamp> _erreurs = [];
    private readonly List<ErreurChamp> _avertissements = [];

    public IReadOnlyList<ErreurChamp> Erreurs => _erreurs;

    public IReadOnlyList<ErreurChamp> Avertissements => _avertissements;

    public bool EstValide => _erreurs.Count == 0;

    /// <summary>Premier message d'erreur du champ, ou null.</summary>
    public string? Erreur(string champ) => _erreurs.FirstOrDefault(e => e.Champ == champ)?.Message;

    /// <summary>Premier avertissement du champ, ou null.</summary>
    public string? Avertissement(string champ) => _avertissements.FirstOrDefault(e => e.Champ == champ)?.Message;

    internal ResultatValidation AjouterErreur(string champ, string message)
    {
        _erreurs.Add(new ErreurChamp(champ, message));
        return this;
    }

    internal ResultatValidation AjouterAvertissement(string champ, string message)
    {
        _avertissements.Add(new ErreurChamp(champ, message));
        return this;
    }

    /// <summary>Lève une <see cref="DomainException"/> portant le PREMIER message d'erreur (déjà rédigé pour l'utilisateur).</summary>
    public void LeverSiInvalide()
    {
        if (_erreurs.Count > 0)
        {
            throw new DomainException(_erreurs[0].Message);
        }
    }
}

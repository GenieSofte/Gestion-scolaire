namespace GenieSoft.Application.Common.Exceptions;

public sealed class ErreurValidationException : Exception
{
    public IReadOnlyList<string> Erreurs { get; }

    public ErreurValidationException(IEnumerable<string> erreurs)
        : base("Une ou plusieurs règles de validation ont échoué.")
    {
        Erreurs = erreurs.ToList();
    }
}

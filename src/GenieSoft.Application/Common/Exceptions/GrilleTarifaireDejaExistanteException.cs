namespace GenieSoft.Application.Common.Exceptions;

public sealed class GrilleTarifaireDejaExistanteException : Exception
{
    public GrilleTarifaireDejaExistanteException()
        : base("Une grille tarifaire existe déjà pour ce type de frais, cette période, ce secteur et ce type d'enseignement.")
    {
    }
}

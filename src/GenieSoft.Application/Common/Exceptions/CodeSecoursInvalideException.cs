using GenieSoft.Domain.Regles;

namespace GenieSoft.Application.Common.Exceptions;

/// <summary>Une seule réponse pour identifiant inconnu, code faux ou déjà utilisé, compte bloqué : rien à apprendre en essayant.</summary>
public sealed class CodeSecoursInvalideException : Exception
{
    public CodeSecoursInvalideException() : base(PolitiqueConnexion.MessageCodeSecoursInvalide)
    {
    }
}

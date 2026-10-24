using GenieSoft.Domain.Regles;

namespace GenieSoft.Application.Common.Exceptions;

public sealed class MotDePasseTemporaireExpireException : Exception
{
    public MotDePasseTemporaireExpireException() : base(PolitiqueConnexion.MessageMotDePasseTemporaireExpire)
    {
    }
}

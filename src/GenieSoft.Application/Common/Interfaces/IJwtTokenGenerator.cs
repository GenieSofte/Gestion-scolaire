using GenieSoft.Domain.Entities;

namespace GenieSoft.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenererToken(Utilisateur utilisateur, IReadOnlyList<string> permissions);
}

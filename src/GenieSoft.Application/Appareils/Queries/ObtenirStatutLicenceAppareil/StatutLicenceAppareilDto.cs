using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;

public sealed record StatutLicenceAppareilDto(StatutLicenceAppareil Statut, bool EstBloque);

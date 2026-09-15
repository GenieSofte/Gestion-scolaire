using System.Text.Json;

namespace GenieSoft.Contracts.Synchronisation;

public sealed record ChangementEntrantDto(
    Guid IdChangementClient,
    string NomTable,
    Guid EnregistrementId,
    string TypeOperation,
    Dictionary<string, JsonElement> Champs,
    Dictionary<string, DateTime> HorodatagesChamps);

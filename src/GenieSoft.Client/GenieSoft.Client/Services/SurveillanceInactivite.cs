using System;

namespace GenieSoft.Client.Services;

/// <summary>AUDIT S-2 : retient le dernier geste de l'utilisateur. L'horloge murale, pas un chronomètre : le temps de veille du poste compte.</summary>
public sealed class SurveillanceInactivite
{
    public static readonly TimeSpan DelaiParDefaut = TimeSpan.FromMinutes(15);

    private readonly TimeSpan _delai;
    private readonly Func<DateTime> _horloge;
    private DateTime _dernierGeste;

    public SurveillanceInactivite(TimeSpan delai, Func<DateTime> horloge)
    {
        _delai = delai;
        _horloge = horloge;
        _dernierGeste = horloge();
    }

    public bool EstExpiree => _horloge() - _dernierGeste >= _delai;

    public void Signaler() => _dernierGeste = _horloge();
}

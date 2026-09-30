using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace GenieSoft.Client.Converters;

/// <summary>Vrai (mot de passe visible) → caractère par défaut ('\0', pas de
/// masquage) ; faux → '•'. Pilote TextBox.PasswordChar plutôt que
/// TextBox.RevealPassword (Connexion/PremièreConnexion/Amorçage/
/// MotDePasseOublié, bug signalé le 2026-10-01 : cliquer l'œil pour
/// remasquer restait sans effet) — confirmé dans les sources d'Avalonia
/// 12.1.2 (TextBox : "IsPasswordBox => PasswordChar != default &amp;&amp;
/// !RevealPassword", et RevealPassword est remis à faux tout seul dès que
/// le TextBox perd le focus). Cliquer le bouton œil déplace justement le
/// focus DU TextBox VERS le bouton, ce qui déclenche ce reset interne avant
/// même l'exécution de la commande ; la liaison OneWay RevealPassword ne
/// revenait ensuite plus jamais en phase avec le booléen du ViewModel.
/// PasswordChar n'est concerné par aucun reset interne de ce genre : piloter
/// le masquage par cette seule propriété élimine la désynchronisation à la
/// source plutôt que de contourner un symptôme.</summary>
public sealed class VisibiliteMotDePasseEnCaractereConverter : IValueConverter
{
    public static readonly VisibiliteMotDePasseEnCaractereConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? default(char) : '•';

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

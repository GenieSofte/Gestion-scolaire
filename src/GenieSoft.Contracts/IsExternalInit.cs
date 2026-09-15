// netstandard2.0 n'inclut pas ce type (introduit avec .NET 5), requis par le
// compilateur pour les setters `init` des record C# 9 — polyfill standard,
// jamais utilisé directement par le code applicatif.
namespace System.Runtime.CompilerServices;

internal static class IsExternalInit
{
}

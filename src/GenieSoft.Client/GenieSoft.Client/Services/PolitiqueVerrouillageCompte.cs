using System;

namespace GenieSoft.Client.Services;

/// <summary>Politique de verrouillage d'un compte après des mots de passe erronés — UNE seule définition
/// pour la connexion (<see cref="ServiceAuthLocale"/>) et la ré-authentification des décisions définitives
/// (<see cref="ServiceReverificationMotDePasse"/>) : les deux devinent le MÊME mot de passe, elles doivent donc
/// partager le MÊME compteur d'échecs et le même seuil. Mêmes valeurs que celles annoncées à l'utilisateur sur
/// l'écran de connexion (« Après 5 tentatives, l'accès est bloqué 15 minutes »).</summary>
public static class PolitiqueVerrouillageCompte
{
    public const int SeuilTentatives = 5;

    public static readonly TimeSpan DureeVerrouillage = TimeSpan.FromMinutes(15);
}

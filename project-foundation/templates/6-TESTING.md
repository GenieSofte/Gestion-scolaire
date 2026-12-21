# TESTING.md

## Philosophie de test
[Teste-t-on tout à 100%, ou seulement la logique critique ? Éviter le sur-testing (contraire à KISS) et le sous-testing dangereux.]

## Types de tests utilisés
- Unitaires : 
- Intégration : 
- End-to-end : 

## Outils
- Framework : 
- Assertions : 
- Mocks : 

## Couverture minimale attendue
- Logique métier : 
- Utilitaires purs : 
- Composants UI : 

## Quand écrire les tests
[Immédiatement après chaque fonctionnalité — jamais "plus tard, si j'ai le temps"]

## Definition of Done
Une fonctionnalité est "terminée" seulement si :
- Le code fonctionne pour le cas nominal
- Les tests unitaires/intégration associés passent
- Les cas d'erreur principaux sont gérés et testés
- La documentation (DOCUMENTATION.md) est mise à jour
- Le code respecte CONVENTIONS.md

## Cas à toujours tester
- Entrée vide ou manquante
- Valeur invalide (type incorrect, hors limites)
- Échec réseau / timeout d'API externe
- Utilisateur non authentifié / non autorisé
- Cas limite numérique (zéro, négatif, très grand nombre)

## Exemple de test type
```
[Un modèle concret que Claude Code peut reproduire pour toute nouvelle fonctionnalité similaire]
```

---

## Planification des tests (avant le code)
Pour chaque fonctionnalité à risque, lister AVANT d'écrire le code :
- opérations simultanées (deux postes, deux clics) ;
- panne au milieu d'une écriture (que reste-t-il ? doublon possible ?) ;
- accès aux données d'une autre école ou sans le droit ;
- cas limites (zéro, vide, dernier élément, très long, dates de fin d'année) ;
- états Chargement / Vide / Erreur de l'écran.

## Vérification visuelle (chaque écran, composant, modale touché)
- Captures headless : 1100, 1280 et 1500 px pour les écrans, 700 px pour les modales.
- Zoom ×2 sur les zones denses (en-têtes de tableau, boutons, montants).
- Données de torture : nom de 40 caractères, montant 999 999 999 FCFA, liste vide, 500 lignes.
- Les 4 états capturés : Chargement, Vide, Erreur, Contenu.
- Test automatique de débordement : chaque élément tient dans son conteneur (l'œil rate, le test non).
- Les captures restent HORS du dépôt Git (dossier temporaire).
- Ajout à la Definition of Done : captures vues et test de débordement au vert pour tout écran modifié.

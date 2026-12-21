# AGENTS.md

> Qui fait quoi, ce que chacun reçoit et rend, ses limites, et la condition pour passer la main. Un agent ne juge jamais seul son propre travail.

## Le circuit

| # | Rôle | Outil | Reçoit | Rend | Limite stricte | Passe la main quand |
|---|---|---|---|---|---|---|
| 1 | Planificateur de tests | `ecc:planner` | Demande, VISION, TECH_SPEC | Scénarios à risque (TESTING.md) | N'écrit aucun code | Scénarios relus |
| 2 | Rédacteur de tests | `ecc:tdd-guide` | Scénarios | Tests qui ÉCHOUENT avant le code | Ne touche pas au code de production | Tests compilent et échouent pour la bonne raison |
| 3 | Développeur | Claude + Ponytail | Demande, tests, CONVENTIONS, DESIGN | Code + tests au vert | Interdit de modifier ou affaiblir un test du rôle 2 sans le signaler par écrit | Tous les tests passent |
| 4 | Relecteurs (en parallèle) | `ecc:csharp-reviewer`, `ecc:security-reviewer`, `ecc:silent-failure-hunter`, `ponytail-review` | Le diff et le code autour | Rapport : problème, cas concret, risque | Signalent, ne corrigent pas | Aucun problème bloquant |
| 4 bis | Relecture autre modèle | `ecc:astra-review` (Codex) | Diff à risque | Second avis indépendant | Seulement argent, droits, notes, synchronisation, import | Idem 4 |
| 5 | Vérificateur visuel | Captures headless + test de débordement | Écrans touchés | Captures + verdict (DESIGN.md : états, textes, anti-générique) | — | Rien ne déborde, 4 états vus |
| 6 | Sécurité installation et déploiement | `ecc:security-scan` | Seulement si `Dockerfile`, `docker-compose`, `installeur/` changent | Rapport | — | Aucun constat critique |
| 7 | Intégration | **L'humain** | Résumé + résultats | Commit, fusion | Aucun agent ne commite ni ne fusionne sans demande explicite | — |

## Règles
1. Au plus 3 allers-retours relecteurs ↔ développeur ; au-delà, on s'arrête et on demande à l'humain.
2. Chaque passage a une condition écrite (colonne « Passe la main quand »).
3. Agents qui écrivent en même temps : chacun dans sa copie de travail Git (worktree).
4. Effort selon le risque : circuit complet pour argent, droits, notes, synchronisation, import. Retouche d'écran : 3 → 4 → 5.
5. Deux modèles ne remplacent pas la relecture humaine : ils peuvent se tromper de la même façon.
6. Tout constat corrigé ou écarté est noté dans PROGRESS.md (ou RAPPORT.md) avec sa raison.

-- Inventaire des années scolaires en double (RAPPORT §214). LECTURE SEULE : rien n'est modifié.
-- Lancer : psql "<connexion>" -f scripts/inventaire-doublons-annees.sql
-- Une ligne par copie d'une année présente plusieurs fois dans une école (même libellé, espaces et casse ignorés),
-- avec le nombre de lignes non archivées qui s'y rattachent. « vide » = 0 partout : archivable sans perte.
WITH annees AS (
    SELECT a.*, lower(regexp_replace(a.libelle, '\s+', '', 'g')) AS cle
    FROM annee_scolaire a
    WHERE NOT a.est_supprime
),
doublons AS (
    SELECT etablissement_id, cle FROM annees GROUP BY etablissement_id, cle HAVING count(*) > 1
),
liens AS (
              SELECT annee_scolaire_id, 'classes'       AS quoi FROM classe                  WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'inscriptions'          FROM inscription             WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'periodes'              FROM periode_notation        WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'echeanciers'           FROM echeancier              WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'echeances_frais'       FROM echeance_frais          WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'grilles'               FROM grille_tarifaire        WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'affectations'          FROM affectation_enseignant  WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'coefficients'          FROM coefficient_matiere     WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'creneaux'              FROM creneau_edt             WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'periodes_edt'          FROM periode_edt             WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'stages'                FROM stage                   WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'examens'               FROM session_examen          WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'cartes'                FROM carte_scolaire          WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'depenses'              FROM depense                 WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'remboursements'        FROM remboursement           WHERE NOT est_supprime
    UNION ALL SELECT annee_scolaire_id, 'remunerations'         FROM remuneration_enseignant WHERE NOT est_supprime
)
SELECT a.etablissement_id,
       a.libelle,
       a.annee_scolaire_id,
       a.statut,
       a.date_debut::date AS debut,
       a.date_fin::date   AS fin,
       a.date_creation,
       coalesce((SELECT string_agg(quoi || '=' || n, ', ' ORDER BY quoi)
                 FROM (SELECT quoi, count(*) AS n FROM liens l WHERE l.annee_scolaire_id = a.annee_scolaire_id GROUP BY quoi) t), 'vide') AS rattache
FROM annees a
JOIN doublons d ON d.etablissement_id = a.etablissement_id AND d.cle = a.cle
ORDER BY a.etablissement_id, a.cle, a.date_creation;

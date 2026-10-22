#!/usr/bin/env bash
# donnees.sh — jeux de données de la démonstration (noms, lieux, catalogues).
# Contexte : établissement scolaire nigérien (Niamey), vocabulaire du projet.
# Sourcé par seed-demo-complet.sh.

PRENOMS_M=(Ibrahim Moussa Abdoulaye Souleymane Boubacar Issoufou Amadou Oumarou Rabiou Garba Yahaya Adamou Harouna Mahamadou Ali Idrissa Seydou Hamidou Kader Mohamed)
PRENOMS_F=(Aissata Fatima Hadiza Zeinabou Aminata Rakia Halima Mariama Salamatou Ramatou Balkissa Zara Habsou Nafissa Sahara Rahila Safiatou Hawa Aïcha Fati)
NOMS_FAMILLE=(Issoufou Moutari Abdou Sani Harouna Boureima Yacouba Tahirou Chaibou Adamou Illiassou Maiga Souley Idrissa Alkassoum Garba Ousmane Boubacar Amadou Hassane Seyni Moumouni Djibo Salifou Oumarou Mamane)
QUARTIERS=(Kalley Yantala Lazaret Plateau Gamkallé Bobiel "Koira Kano" "Dar-es-Salam" Boukoki Recasement Wadata Harobanda Francophonie Talladjé Saga Banifandou Goudel Karadjé Nouveau-Marché Poudrière)
LIEUX_NAISSANCE=(Niamey Zinder Maradi Tahoua Dosso Agadez Tillabéri Diffa Dogondoutchi Gaya Birni-N\'Konni)
ETABLISSEMENTS_PRECEDENTS=("École primaire Kouara Kano" "Collège Mariama" "CEG 3 Niamey" "Lycée Kassaï" "École Liboré" "Complexe scolaire Les Étoiles")
LIENS_PARENTE=(Père Mère Oncle Tante "Frère aîné" "Sœur aînée" Tuteur Grand-mère)
ENTREPRISES=("SORAZ" "NIGELEC" "Sonitel" "Orange Niger" "Total Énergies Niger" "Bank Of Africa" "Ecobank Niger" "Brigade Niger BTP" "Garage Moderne" "Menuiserie Alpha" "Boulangerie Awa" "Hôtel Gaweye" "Imprimerie du Sahel" "Ciments du Sahel")
THEMES_STAGE=("Maintenance électrique industrielle" "Comptabilité générale" "Gestion de la relation client" "Maintenance des véhicules" "Réseaux informatiques" "Vente et négociation commerciale" "Gestion de stock" "Sécurité au travail")
FOURNISSEURS=("Librairie Papeterie du Sahel" "NIGELEC" "SEEN (eau)" "Quincaillerie Moderne" "Imprimerie Nationale" "Garage Central" "Nigertel" "Entreprise Alpha Maintenance" "Pharmacie du Plateau" "Traiteur Teranga")

# Catalogue des matières : « code|nom ». Le code est la clé naturelle (idempotence).
MATIERES_CATALOGUE=(
  "MATH|Mathématiques" "FRA|Français" "ANG|Anglais" "SVT|Sciences de la Vie et de la Terre"
  "PC|Physique-Chimie" "HG|Histoire-Géographie" "EC|Éducation civique" "EPS|Éducation physique et sportive"
  "ARA|Arabe" "INF|Informatique" "ART|Arts plastiques" "MUS|Musique" "PHI|Philosophie"
  "ECO|Économie" "HAU|Hausa" "EVE|Éveil" "ELE|Électrotechnique" "COM|Comptabilité"
  "VEN|Techniques de vente" "MEC|Mécanique générale"
)
# Coefficient par matière (barème nigérien indicatif).
declare -A COEF_MATIERE=(
  [MATH]=4 [FRA]=4 [ANG]=2 [SVT]=2 [PC]=2 [HG]=2 [EC]=1 [EPS]=1 [ARA]=1 [INF]=2 [ART]=1 [MUS]=1
  [PHI]=3 [ECO]=2 [HAU]=1 [EVE]=2 [ELE]=5 [COM]=5 [VEN]=4 [MEC]=5
)

# Niveaux : « nom|cycle|type d'enseignement|examen associé|matières »
#   cycle : 0 Primaire, 1 Collège, 2 Lycée, 3 Préscolaire
#   type d'enseignement : 0 Général, 1 Professionnel
#   examen associé : 0 BEPC, 1 Baccalauréat, 2 CAP, 3 BEP, 4 Bac Pro, 5 BTS, vide = aucun
#   matières : codes (voir MATIERES_CATALOGUE) enseignés dans ce niveau
NIVEAUX_CATALOGUE=(
  "Petite section|3|0||EVE FRA EPS ART MUS"
  "Grande section|3|0||EVE FRA EPS ART MUS"
  "CI|0|0||MATH FRA SVT HG EC EPS"
  "CP|0|0||MATH FRA SVT HG EC EPS"
  "CE1|0|0||MATH FRA SVT HG EC EPS"
  "CE2|0|0||MATH FRA SVT HG EC EPS"
  "CM1|0|0||MATH FRA SVT HG EC EPS"
  "CM2|0|0||MATH FRA SVT HG EC EPS"
  "6ème|1|0||MATH FRA ANG SVT PC HG EC EPS"
  "5ème|1|0||MATH FRA ANG SVT PC HG EC EPS"
  "4ème|1|0||MATH FRA ANG SVT PC HG EC EPS"
  "3ème|1|0|0|MATH FRA ANG SVT PC HG EC EPS"
  "2nde|2|0||MATH FRA ANG PC SVT HG PHI EPS"
  "1ère|2|0||MATH FRA ANG PC SVT HG PHI EPS"
  "Terminale|2|0|1|MATH FRA ANG PC SVT HG PHI EPS"
  "CAP Électricité|2|1|2|MATH FRA ANG ELE EPS"
  "BEP Comptabilité|2|1|3|MATH FRA ANG COM EPS"
  "Bac Pro Commerce|2|1|4|MATH FRA ANG VEN COM EPS"
  "BTS Informatique de gestion|2|1|5|MATH FRA ANG INF COM"
)
# Niveaux retenus selon le volume (le reste du catalogue est ignoré).
NIVEAUX_RAPIDE=("CP" "CM2" "6ème" "3ème" "2nde" "Terminale" "CAP Électricité" "Bac Pro Commerce")
NIVEAUX_STANDARD=("Grande section" "CP" "CE2" "CM2" "6ème" "5ème" "3ème" "2nde" "1ère" "Terminale" "CAP Électricité" "BEP Comptabilité" "Bac Pro Commerce" "BTS Informatique de gestion")

# Pseudo-GUID déterministe à partir d'un texte (idempotence des appareils de démonstration).
guid_det() {
  local h
  h=$(printf '%s' "$1" | md5sum | cut -c1-32)
  printf '%s-%s-%s-%s-%s' "${h:0:8}" "${h:8:4}" "${h:12:4}" "${h:16:4}" "${h:20:12}"
}

# Génère un prénom/sexe/nom reproductibles : nom_aleatoire -> NOM_PRENOM, NOM_FAMILLE, NOM_SEXE
nom_aleatoire() {
  alea 2
  if [ "$R" -eq 0 ]; then choisir "${PRENOMS_M[@]}"; NOM_PRENOM="$CH"; NOM_SEXE="M"
  else choisir "${PRENOMS_F[@]}"; NOM_PRENOM="$CH"; NOM_SEXE="F"; fi
  choisir "${NOMS_FAMILLE[@]}"; NOM_FAMILLE="$CH"
}

# Téléphone nigérien plausible : telephone_aleatoire -> TEL
telephone_aleatoire() {
  alea 10000000
  TEL=$(printf '+227 9%d %02d %02d %02d' $((R % 10)) $(((R / 10) % 100)) $(((R / 1000) % 100)) $(((R / 100000) % 100)))
}

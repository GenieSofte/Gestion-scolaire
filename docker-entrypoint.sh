#!/bin/sh
# Applique les migrations EF serveur puis lance l'Api. Un échec de migration arrête le conteneur :
# l'Api ne démarre jamais sur un schéma périmé. Une seule instance Render, donc pas de verrou.
set -eu
cd /app
if [ -n "${ConnectionStrings__PostgreSql:-}" ]; then
    ./efbundle --connection "$ConnectionStrings__PostgreSql"
else
    # Sans la variable, le bundle lit la chaîne dans la configuration de l'Api (appsettings).
    ./efbundle
fi
exec dotnet GenieSoft.Api.dll

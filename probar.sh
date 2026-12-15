#!/usr/bin/env bash
# Ejecuta todas las pruebas: dominio + API (.NET, con Docker en marcha) y cliente (web).
set -euo pipefail
cd "$(dirname "$0")"
dotnet test
[ -d web/node_modules ] || npm --prefix web ci
npm --prefix web test

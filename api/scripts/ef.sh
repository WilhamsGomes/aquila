#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

PROJECT_ARGS=(-p src/Aquila.Infrastructure -s src/Aquila.Api)
export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"

usage() {
  echo "Uso: $0 <comando> [argumento]"
  echo ""
  echo "  add <Nome>         cria uma migration"
  echo "  remove             remove a última migration não aplicada"
  echo "  list               lista as migrations e o status"
  echo "  update [Nome]      aplica as pendentes ou volta até a migration informada"
  echo "  script [arquivo]   gera o SQL de todas as migrations"
  exit 1
}

[ $# -ge 1 ] || usage

dotnet tool restore > /dev/null

case "$1" in
  add)
    [ $# -ge 2 ] || usage
    dotnet ef migrations add "$2" "${PROJECT_ARGS[@]}" -o Persistence/Migrations
    ;;
  remove)
    dotnet ef migrations remove "${PROJECT_ARGS[@]}"
    ;;
  list)
    dotnet ef migrations list "${PROJECT_ARGS[@]}"
    ;;
  update)
    dotnet ef database update ${2:+"$2"} "${PROJECT_ARGS[@]}"
    ;;
  script)
    dotnet ef migrations script "${PROJECT_ARGS[@]}" --idempotent -o "${2:-schema.sql}"
    ;;
  *)
    usage
    ;;
esac

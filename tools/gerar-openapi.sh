#!/usr/bin/env bash
# Gera docs/openapi.json a partir do Swagger da API (fecho T7).
# Arranca a API em Development, sem migrações nem worker e sem base de dados real, lê /swagger/v1/swagger.json e pára-a.
# Uso (na raiz do repositório): tools/gerar-openapi.sh [porta]
# Precisa do SDK .NET 8 (por omissão usa /usr/lib/dotnet se existir; nunca DOTNET_ROLL_FORWARD=Major).
set -euo pipefail
RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
PORTA="${1:-5099}"
SAIDA="$RAIZ/docs/openapi.json"
if [ -x /usr/lib/dotnet/dotnet ]; then export DOTNET_ROOT=/usr/lib/dotnet PATH=/usr/lib/dotnet:$PATH; fi

export ASPNETCORE_ENVIRONMENT=Development
export ASPNETCORE_URLS="http://127.0.0.1:$PORTA"
export Swagger__Enabled=true
export Database__ApplyMigrationsOnStartup=false
export Trabalhos__WorkerActivo=false
export Inamet__ImportarNoArranque=false
export Eventos__GeracaoAutomaticaActiva=false
export FontesExternas__Era5Activo=false
export ConnectionStrings__Default="Host=nao-usado;Database=nao-usado"

dotnet build "$RAIZ/Backend/src/CadeLabs.Api/CadeLabs.Api.csproj" -v q -nologo >/dev/null
dotnet run --no-build --no-launch-profile --project "$RAIZ/Backend/src/CadeLabs.Api/CadeLabs.Api.csproj" >/tmp/gerar-openapi.log 2>&1 &
PID=$!
trap 'pkill -P $PID 2>/dev/null; kill $PID 2>/dev/null || true' EXIT
for _ in $(seq 1 60); do
  if curl -fsS "http://127.0.0.1:$PORTA/swagger/v1/swagger.json" -o "$SAIDA.tmp" 2>/dev/null; then
    python3 -m json.tool "$SAIDA.tmp" > "$SAIDA" && rm -f "$SAIDA.tmp"
    echo "Gerado: $SAIDA ($(grep -c '"/api/' "$SAIDA") caminhos)"
    exit 0
  fi
  sleep 1
done
echo "A API não respondeu em 60 s; ver /tmp/gerar-openapi.log" >&2
exit 1

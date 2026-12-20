# Contexto: a raiz do repositório (docker build -f Backend/Dockerfile .), para incluir data/ e tools/. Serve em qualquer servidor com Docker.

# Camadas do GGPN, geradas dos originais de data/GGPN. O NDVI anual, o relevo e o CHIRPS já vêm prontos em Backend/dados.
FROM python:3.12-slim AS camadas
RUN apt-get update && apt-get install -y --no-install-recommends libexpat1 && rm -rf /var/lib/apt/lists/*
WORKDIR /repo
COPY tools/requirements-camadas.txt tools/
RUN pip install --no-cache-dir -r tools/requirements-camadas.txt
COPY tools/*.py tools/
COPY data/GGPN/ data/GGPN/
COPY Backend/dados/ Backend/dados/
RUN python tools/ggpen_prep.py limites aptidao agroclima manifesto

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Backend/src/CadeLabs.Domain/*.csproj         src/CadeLabs.Domain/
COPY Backend/src/CadeLabs.Application/*.csproj    src/CadeLabs.Application/
COPY Backend/src/CadeLabs.Infrastructure/*.csproj src/CadeLabs.Infrastructure/
COPY Backend/src/CadeLabs.Api/*.csproj            src/CadeLabs.Api/
RUN dotnet restore src/CadeLabs.Api/CadeLabs.Api.csproj
COPY Backend/src/ src/
# Esquemas dos contratos (observacao_v1, ...), embutidos como recurso na Application.
COPY Backend/docs/contratos/ docs/contratos/
RUN dotnet publish src/CadeLabs.Api/CadeLabs.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
# Tudo o que a API lê em tempo de execução além do INAMET: províncias, limites, aptidão, agroclima, NDVI, relevo e CHIRPS.
COPY --from=camadas /repo/Backend/dados/ ./dados/
# Séries diárias das estações, importadas para a base no arranque (InametSeeder).
COPY data/INAMET/ ./data/INAMET/
ENTRYPOINT ["dotnet", "CadeLabs.Api.dll"]

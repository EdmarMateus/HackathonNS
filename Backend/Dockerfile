# Contexto: a raiz do repositório (docker build -f Backend/Dockerfile .), para incluir data/INAMET.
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
# Províncias (Lei 14/24) e limites provinciais, lidos em tempo de execução pelo seed das zonas.
COPY Backend/dados/ ./dados/
# Séries diárias das estações, importadas para a base no arranque (InametSeeder).
COPY data/INAMET/ ./data/INAMET/
ENTRYPOINT ["dotnet", "CadeLabs.Api.dll"]
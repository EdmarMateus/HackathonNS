FROM mcr.microsoft.com/dotnet/sdk:8.0 AS sdk
WORKDIR /source
COPY . .
RUN dotnet tool restore && dotnet restore --locked-mode && dotnet build --no-restore
RUN dotnet publish src/CadeLabs.Api -c Release -o /publish --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=sdk /publish .
USER app
ENTRYPOINT ["dotnet", "CadeLabs.Api.dll"]

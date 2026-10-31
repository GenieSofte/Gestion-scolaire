FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/GenieSoft.Api/*.csproj ./src/GenieSoft.Api/
COPY src/GenieSoft.Application/*.csproj ./src/GenieSoft.Application/
COPY src/GenieSoft.Domain/*.csproj ./src/GenieSoft.Domain/
COPY src/GenieSoft.Infrastructure/*.csproj ./src/GenieSoft.Infrastructure/
COPY src/GenieSoft.Contracts/*.csproj ./src/GenieSoft.Contracts/
COPY src/GenieSoft.Persistence.Commun/*.csproj ./src/GenieSoft.Persistence.Commun/

RUN dotnet restore src/GenieSoft.Api/GenieSoft.Api.csproj

COPY . .

RUN dotnet publish src/GenieSoft.Api/GenieSoft.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENV DOTNET_NOLOGO=true
ENV DOTNET_CLI_TELEMETRY_OPTOUT=true

# AUDIT Z16 : l'image aspnet fournit l'utilisateur non privilégié « app » ; le port 8080 ne demande pas root.
USER $APP_UID

ENTRYPOINT ["dotnet", "GenieSoft.Api.dll"]

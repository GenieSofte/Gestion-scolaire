FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY DashboardControle.Web.csproj ./
RUN dotnet restore DashboardControle.Web.csproj

COPY . .

RUN dotnet publish DashboardControle.Web.csproj \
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

ENTRYPOINT ["dotnet", "DashboardControle.Web.dll"]

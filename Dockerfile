# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
# Sources complètes avant le restore : le SDK n'ajoute le paquet fournissant blazor.web.js que s'il voit des .razor.
COPY src/Politeia.Web/ src/Politeia.Web/
RUN --mount=type=cache,target=/root/.nuget/packages dotnet publish src/Politeia.Web/Politeia.Web.csproj -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
# Dossiers persistants (montés en volumes) : bases SQLite et clés de protection des données.
RUN mkdir -p /data /home/app/.aspnet/DataProtection-Keys \
 && chown -R app:app /data /home/app/.aspnet
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__Politeia="Data Source=/data/politeia.db" \
    ConnectionStrings__News="Data Source=/data/news.db"
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Politeia.Web.dll"]

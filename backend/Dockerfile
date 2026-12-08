# syntax=docker/dockerfile:1
# Un'immagine per Api e Worker (il compose sceglie il comando); serve anche al servizio one-shot "migrator".
ARG DOTNET_VERSION=10.0

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY Dipemat.Domain/Dipemat.Domain.csproj Dipemat.Domain/
COPY Dipemat.Core/Dipemat.Core.csproj Dipemat.Core/
COPY Dipemat.Infrastructure/Dipemat.Infrastructure.csproj Dipemat.Infrastructure/
COPY Dipemat.Api/Dipemat.Api.csproj Dipemat.Api/
COPY Dipemat.Worker/Dipemat.Worker.csproj Dipemat.Worker/
RUN dotnet restore Dipemat.Api/Dipemat.Api.csproj && dotnet restore Dipemat.Worker/Dipemat.Worker.csproj
COPY Dipemat.Domain/ Dipemat.Domain/
COPY Dipemat.Core/ Dipemat.Core/
COPY Dipemat.Infrastructure/ Dipemat.Infrastructure/
COPY Dipemat.Api/ Dipemat.Api/
COPY Dipemat.Worker/ Dipemat.Worker/
RUN dotnet publish Dipemat.Api/Dipemat.Api.csproj -c Release -o /app/api --no-restore /p:UseAppHost=false \
 && dotnet publish Dipemat.Worker/Dipemat.Worker.csproj -c Release -o /app/worker --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_ENVIRONMENT=Production \
    DOTNET_CONTENTROOT=/app/api
COPY --from=build /app ./
# Utente non root predefinito delle immagini .NET 8+.
USER $APP_UID
EXPOSE 8080
CMD ["dotnet", "api/Dipemat.Api.dll"]

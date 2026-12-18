# Сборка и запуск сайта в контейнере. Контекст сборки: корень репозитория.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BugTracker.Api/BugTracker.Api.csproj BugTracker.Api/
RUN dotnet restore BugTracker.Api/BugTracker.Api.csproj
COPY BugTracker.Api/ BugTracker.Api/
RUN dotnet publish BugTracker.Api/BugTracker.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
EXPOSE 8080
ENTRYPOINT ["dotnet", "BugTracker.Api.dll"]

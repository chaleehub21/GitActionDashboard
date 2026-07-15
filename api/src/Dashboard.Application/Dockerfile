FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Dashboard.sln .
COPY src/Dashboard.Domain/Dashboard.Domain.csproj src/Dashboard.Domain/
COPY src/Dashboard.Infrastructure/Dashboard.Infrastructure.csproj src/Dashboard.Infrastructure/
COPY src/Dashboard.Application.Shared/Dashboard.Application.Shared.csproj src/Dashboard.Application.Shared/
COPY src/Dashboard.Application/Dashboard.Application.csproj src/Dashboard.Application/
COPY Directory.Packages.props .
RUN dotnet restore src/Dashboard.Application/Dashboard.Application.csproj

COPY src/ src/
RUN dotnet publish src/Dashboard.Application/Dashboard.Application.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Dashboard.Application.dll"]

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Domain/MiPymes.Domain.csproj src/Domain/
COPY src/Application/MiPymes.Application.csproj src/Application/
COPY src/Infrastructure/MiPymes.Infrastructure.csproj src/Infrastructure/
COPY src/Api/MiPymes.Api.csproj src/Api/
RUN dotnet restore src/Api/MiPymes.Api.csproj
COPY src/ src/
RUN dotnet publish src/Api/MiPymes.Api.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "MiPymes.Api.dll"]


# Build context je root solutiona (vidi docker-compose.yml).

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Prvo samo .csproj fajlovi: restore se kesira dok se ne promijene paketi.
COPY MediBook.API/MediBook.API.csproj MediBook.API/
COPY MediBook.Model/MediBook.Model.csproj MediBook.Model/
COPY MediBook.Services/MediBook.Services.csproj MediBook.Services/
COPY MediBook.Contracts/MediBook.Contracts.csproj MediBook.Contracts/
RUN dotnet restore MediBook.API/MediBook.API.csproj

COPY . .
RUN dotnet publish MediBook.API/MediBook.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Samo HTTP (upute za predaju): bez certifikata koji mogu isteci.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MediBook.API.dll"]

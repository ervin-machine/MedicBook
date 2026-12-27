# Build context je root solutiona (vidi docker-compose.yml).

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY MediBook.Worker/MediBook.Worker.csproj MediBook.Worker/
COPY MediBook.Contracts/MediBook.Contracts.csproj MediBook.Contracts/
RUN dotnet restore MediBook.Worker/MediBook.Worker.csproj

COPY . .
RUN dotnet publish MediBook.Worker/MediBook.Worker.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MediBook.Worker.dll"]

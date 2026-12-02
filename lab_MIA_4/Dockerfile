# ---------- Етап 1: збірка ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Спочатку копіюємо лише .csproj, щоб кешувалось відновлення пакетів
COPY RealEstateAgency/RealEstateAgency.csproj RealEstateAgency/
RUN dotnet restore RealEstateAgency/RealEstateAgency.csproj

# Потім копіюємо решту коду й публікуємо застосунок
COPY RealEstateAgency/ RealEstateAgency/
RUN dotnet publish RealEstateAgency/RealEstateAgency.csproj \
    -c Release -o /app/publish --no-restore

# ---------- Етап 2: запуск ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Railway передає порт у змінній PORT; локально використовується 8080
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet RealEstateAgency.dll"]

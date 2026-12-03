# ---------- Етап 1: збірка та тести ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Спочатку копіюємо лише .csproj, щоб кешувалось відновлення пакетів
COPY RealEstateAgency.csproj ./
COPY RealEstateAgency.UnitTests/RealEstateAgency.UnitTests.csproj RealEstateAgency.UnitTests/
RUN dotnet restore RealEstateAgency.UnitTests/RealEstateAgency.UnitTests.csproj

# Потім копіюємо решту коду
COPY . .

# Юніт-тести: якщо впадуть, збірка образу зупиниться і Railway не розгорне нову версію.
# Щоб вимкнути: змінна RUN_TESTS=false у Railway (Variables) або ARG нижче.
ARG RUN_TESTS=true
RUN if [ "$RUN_TESTS" = "true" ]; then \
      dotnet test RealEstateAgency.UnitTests/RealEstateAgency.UnitTests.csproj -c Release --no-restore; \
    fi

# Публікація застосунку
RUN dotnet publish RealEstateAgency.csproj -c Release -o /app/publish --no-restore

# ---------- Етап 2: запуск ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Railway передає порт у змінній PORT; локально використовується 8080
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet RealEstateAgency.dll"]

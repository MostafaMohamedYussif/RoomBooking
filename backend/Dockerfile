# ---- Build stage: the SDK image compiles and publishes the API ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy only the project files first, so "dotnet restore" is cached until a dependency changes.
COPY src/RoomBooking.Domain/RoomBooking.Domain.csproj src/RoomBooking.Domain/
COPY src/RoomBooking.Application/RoomBooking.Application.csproj src/RoomBooking.Application/
COPY src/RoomBooking.Infrastructure/RoomBooking.Infrastructure.csproj src/RoomBooking.Infrastructure/
COPY src/RoomBooking.Api/RoomBooking.Api.csproj src/RoomBooking.Api/
RUN dotnet restore src/RoomBooking.Api/RoomBooking.Api.csproj

COPY src/ src/
RUN dotnet publish src/RoomBooking.Api/RoomBooking.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- Runtime stage: the much smaller ASP.NET runtime image, no SDK ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

# curl is only for the container healthcheck (GET /health).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish .

# The SQLite file lives in /app/data, which docker-compose mounts as a volume.
# The folder belongs to the image's built-in non-root "app" user, so the API can write to it.
RUN mkdir -p /app/data && chown app:app /app/data
USER app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__RoomBooking="Data Source=/app/data/roombooking.db"
EXPOSE 8080

ENTRYPOINT ["dotnet", "RoomBooking.Api.dll"]

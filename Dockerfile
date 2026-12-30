# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ClinicBooking.slnx ./
COPY src/ClinicBooking.Domain/ClinicBooking.Domain.csproj src/ClinicBooking.Domain/
COPY src/ClinicBooking.Application/ClinicBooking.Application.csproj src/ClinicBooking.Application/
COPY src/ClinicBooking.Infrastructure/ClinicBooking.Infrastructure.csproj src/ClinicBooking.Infrastructure/
COPY src/ClinicBooking.Api/ClinicBooking.Api.csproj src/ClinicBooking.Api/
RUN dotnet restore src/ClinicBooking.Api/ClinicBooking.Api.csproj

COPY src/ src/
RUN dotnet publish src/ClinicBooking.Api/ClinicBooking.Api.csproj -c Release -o /app/publish --no-restore

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ClinicBooking.Api.dll"]

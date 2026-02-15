# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ClinicPOS.API/ClinicPOS.API.csproj ClinicPOS.API/
RUN dotnet restore ClinicPOS.API/ClinicPOS.API.csproj

COPY . .
WORKDIR /src/ClinicPOS.API

# Install EF Core tools and create migration
RUN dotnet tool install --global dotnet-ef
ENV PATH="$PATH:/root/.dotnet/tools"
RUN dotnet ef migrations add InitialCreate --output-dir Data/Migrations || true

RUN dotnet publish -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Development

ENTRYPOINT ["dotnet", "ClinicPOS.API.dll"]

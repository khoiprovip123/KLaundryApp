# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["LaundryAPI/LaundryAPI.csproj", "LaundryAPI/"]
COPY ["Application/Application.csproj", "Application/"]
COPY ["Domain/Domain.csproj", "Domain/"]
COPY ["Infrastucture/Infrastucture.csproj", "Infrastucture/"]
COPY ["LHK.Share/LHK.Share.csproj", "LHK.Share/"]
RUN dotnet restore "./LaundryAPI/LaundryAPI.csproj"
COPY . .
WORKDIR "/src/LaundryAPI"
RUN dotnet build "./LaundryAPI.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./LaundryAPI.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Frontend (Vite) — build rồi nhúng vào wwwroot của API → 1 service duy nhất, cùng origin, không CORS
FROM node:20-alpine AS frontend
WORKDIR /fe
COPY laundry-frontend/package*.json ./
RUN npm ci
COPY laundry-frontend/ ./
RUN npm run build

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY --from=frontend /fe/dist ./wwwroot
# PORT do platform inject (Render: 10000), local compose không có → mặc định 8080
ENTRYPOINT ["/bin/sh", "-c", "export ASPNETCORE_URLS=http://+:${PORT:-8080}; exec dotnet LaundryAPI.dll"]
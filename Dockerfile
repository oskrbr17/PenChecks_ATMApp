# syntax=docker/dockerfile:1

# 1) Build the Angular app. Its output path (../src/Atm.Api/wwwroot) resolves to /src/Atm.Api/wwwroot here.
FROM node:22-alpine AS web
WORKDIR /web
COPY frontend/package*.json ./
RUN npm install
COPY frontend/ ./
RUN npm run build

# 2) Publish the API with the built frontend as its static files.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
COPY --from=web /src/Atm.Api/wwwroot src/Atm.Api/wwwroot
RUN dotnet publish src/Atm.Api -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Atm.Api.dll"]

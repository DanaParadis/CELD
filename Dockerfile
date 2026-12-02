FROM node:26-alpine AS client-build
WORKDIR /src/client
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS publish
WORKDIR /src
COPY server/CELD.Api/CELD.Api.csproj server/CELD.Api/
RUN dotnet restore server/CELD.Api/CELD.Api.csproj
COPY server/CELD.Api/ server/CELD.Api/
COPY --from=client-build /src/client/dist/ server/CELD.Api/wwwroot/
RUN dotnet publish server/CELD.Api/CELD.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=publish /app/publish/ ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "CELD.Api.dll"]

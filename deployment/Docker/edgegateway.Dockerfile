# Edge gateway worker as a container. Normally the gateway runs on a computer next to the machines; this image is for
# development and for the OPC UA simulation in docker-compose.yml.
# Build context: repository root.  docker build -f deployment/Docker/edgegateway.Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/MES.EdgeGateway/MES.EdgeGateway.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
# EdgeGateway__ServerUrl and EdgeGateway__GatewayKey come from the environment.
ENV EdgeGateway__DataDirectory=/data
VOLUME /data
ENTRYPOINT ["dotnet", "MES.EdgeGateway.dll"]

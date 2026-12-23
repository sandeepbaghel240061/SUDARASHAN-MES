# Simulated OPC UA server and demo setup tool for the Machine Integrator. DEVELOPMENT AND TESTING ONLY.
# Build context: repository root.  docker build -f deployment/Docker/opcsimulator.Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/MES.OpcSimulator/MES.OpcSimulator.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 4840
# Default: run the simulator. The "provision" command sets up the MES (see docker-compose.yml, profile "simulation").
ENTRYPOINT ["dotnet", "MES.OpcSimulator.dll"]
CMD ["--url", "opc.tcp://0.0.0.0:4840/SudarashanSimulator"]

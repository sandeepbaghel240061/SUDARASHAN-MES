# MES.OpcSimulator

A simulated OPC UA server (a press with counters, temperatures, states, setpoints and writable command tags) and a setup
tool that creates a ready-made Machine Integrator demo in a running MES. **Development and demonstrations only.**

```bash
dotnet run --project src/MES.OpcSimulator                       # the simulator
dotnet run --project src/MES.OpcSimulator -- --list             # list node ids
dotnet run --project src/MES.OpcSimulator -- provision --confirm-simulation --api http://localhost:8081 --user admin --password '...'
```

Full how-to: `documentation/MachineIntegrator/OpcSimulation.md`.

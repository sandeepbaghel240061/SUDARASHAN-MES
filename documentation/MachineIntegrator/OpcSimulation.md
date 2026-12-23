# Machine Integrator with a simulated OPC UA server

For development, demonstrations and training: a **simulated OPC UA machine** that changes its values and accepts writes,
and a **ready-made Machine Integrator configuration** that uses every trigger type and every action type. The MES writes
tags to the simulator through the normal path (action, write command, edge gateway, OPC UA driver) and you can see the
new value on the OPC server.

> **Simulation is off by default.** Nothing here runs unless you start it. The setup tool refuses to run without
> `--confirm-simulation`. Never run it against a production MES: it creates a simulated machine, a gateway, a connection
> and action groups. Connections to real OPC servers are ordinary connections (see *Real OPC servers* below).

## What you get

| Part | Where |
|---|---|
| OPC UA simulator (a press called `Line1.Press1`, 24 tags) | `src/MES.OpcSimulator` |
| Demo setup (machine, gateway, OPC connection, point groups, process, 11 action groups) | `MES.OpcSimulator provision` |
| docker compose profile `simulation` (simulator + setup + edge gateway) | `docker-compose.yml` |
| Integration test: MI writes to the OPC server and reads back | `tests/MES.IntegrationTests/OpcSimulationApiTests.cs` |

## Run it locally (no Docker)

1. Start the MES API and the portal as usual. The MES needs one machine in a work center (the demo data of
   `Seed:DemoData=true` provides one).
2. Start the simulator (listens on `opc.tcp://localhost:4840/SudarashanSimulator`):

   ```bash
   dotnet run --project src/MES.OpcSimulator
   dotnet run --project src/MES.OpcSimulator -- --list      # print all node ids and exit
   ```

   Options: `--url`, `--tick <ms>` (default 500), `--idle` (start stopped), `--pki <folder>`.
3. Create the demo configuration in the MES (idempotent, safe to repeat):

   ```bash
   dotnet run --project src/MES.OpcSimulator -- provision --confirm-simulation \
       --api http://localhost:8081 --user admin --password '<admin password>' \
       --auto-release --key-file gateway.key
   ```

   Options: `--opc-endpoint` (what the gateway connects to), `--work-center <code>`, `--issue-key` (new gateway key even
   if the gateway exists), `--auto-release` (see *The demo process*), `--release-user/--release-password`.
4. Start the edge gateway with the key:

   ```bash
   EdgeGateway__ServerUrl=http://localhost:8081/ EdgeGateway__GatewayKey="$(cat gateway.key)" \
       dotnet run --project src/MES.EdgeGateway
   ```

The action processor runs in the API host (`MachineIntegration:Integrator:RunProcessor`). Log files of the *Log to
file* actions are in the configured log folder (`MachineIntegration:Integrator:LogDirectory`, default `integrator-logs`).

## Run it with Docker

```bash
docker compose --profile simulation up --build
```

Starts the simulator (port 4840, also reachable from outside with a client such as UaExpert), a one-shot
`simulation-setup` that waits for the API and creates the configuration, and an edge gateway that reads the simulator.
The gateway key travels through a volume, never through the repository. Without `--profile simulation` none of this
starts. (The Docker files were not run in the build environment of this change; the same steps were run without Docker.)

## The simulated machine

Node ids are `ns=2;s=Line1.Press1.{Group}.{Tag}`. The simulated press makes a part every `CycleTimeSeconds` (3 % are
rejects) while running, heats towards `TemperatureSetpoint`, cools down when stopped, and faults when the temperature
passes `TemperatureHighLimit`.

| Group | Tags | Notes |
|---|---|---|
| Status | State (0 stopped, 1 running, 2 fault, 3 idle), Running, Alarm, AlarmText | read only |
| Counters | GoodCount, RejectCount, TotalCount, CycleTimeSeconds | CycleTimeSeconds is writable (machine speed) |
| Process | Temperature, Pressure, MotorSpeedRpm, Vibration | change continuously |
| Setpoints | TemperatureSetpoint, SpeedSetpoint, TemperatureHighLimit, RecipeNumber | writable |
| Commands | StartCommand, StopCommand, ResetCommand (writable), CommandAck, OperatorMessage, AndonLamp, MesHeartbeat | handshake: write a command `true`, the machine acts, resets it and raises `CommandAck` |
| Simulation | InjectFault | writable; write `true` to fault the machine |

## The demo configuration

Connection `OPC-SIM` (protocol OPC UA, security off because the simulator offers only the unsecured endpoint),
machine `SIM-PRESS-1`, gateway `GW-OPC-SIM`. Each tag group is a **point group**, so aliases look like
`OPC-SIM\Counters\GoodCount`.

| Action group | Trigger | Actions |
|---|---|---|
| `SIM-LIFECYCLE` | start-up, shut-down, refresh | Log to file, write `OperatorMessage` |
| `SIM-HEARTBEAT` | interval 10 s | Log counters, write `MesHeartbeat = MesHeartbeat + 1` |
| `SIM-WARMUP` | interval 5 s **with formula** (running and 20 degrees below set-point) | Log, write `AndonLamp = 2` |
| `SIM-PART-MILESTONE` | point change on `GoodCount` **with formula** (every 10th part) | Log, **invoke process** `SIM-PART-MILESTONE` (persistent, own queue, 5 attempts) |
| `SIM-FAULT` | point change on `AlarmText` with formula (alarm active) | **Raise Andon** (maintenance), write red lamp and panel message, log |
| `SIM-FAULT-CLEARED` | point change on `Alarm` with formula (alarm went away) | Write green lamp and message |
| `SIM-STATE-LOG` | point change on `State` | Log `state 1 -> 0` using `.Previous` |
| `SIM-CMD-START`, `-STOP`, `-RESET` | manual (Run now) | Write the command tag, persistent, 5 attempts, queue `SIM-COMMANDS` |
| `SIM-RECIPE` | manual | Write recipe number, temperature and speed set-points in one action |

All write actions share the synchronization queue `SIM-COMMANDS`, so writes to the machine happen one at a time, in order.
Open **Machines > Machine Integrator** in the portal to see the tree, the live queue and the results.

### Try it

1. In the portal open **Action groups**, pick `SIM-CMD-STOP` and choose **Run now**. The processor queues the write, the
   gateway writes `StopCommand` on the OPC server, the simulator stops, resets the command and raises `CommandAck`.
   `State` changes to 0 and `SIM-STATE-LOG` writes `state 1 -> 0` to `sim-states.log`.
2. Run `SIM-CMD-START` to start it again.
3. Write `InjectFault = true` with an OPC UA client (or lower `TemperatureHighLimit` below the temperature): an Andon
   call appears, the lamp tag becomes 3 and the panel message changes. Run `SIM-CMD-RESET` to clear it.
4. Run `SIM-RECIPE` and read `TemperatureSetpoint` with your OPC client: it is now 185.

### The demo process

`SIM-PART-MILESTONE` is a tiny business process (started by the milestone group). The four-eyes rule forbids the person who
designed a process from releasing it, so setup leaves it as a draft unless `--auto-release` creates a short-lived user
`sim.releaser` (role Process engineer, deactivated again after the release) or you pass `--release-user`. Until it is
released the *Invoke process* action fails and retries; release it in the Process Builder to stop that.

### A note on triggers and sample order

A gateway upload holds many values; the MES applies them in time-stamp order. A trigger sees the values applied
before it. That is why `SIM-FAULT` triggers on `AlarmText`, which is applied after the `Alarm` flag in the same upload.
When a group needs several values of one event, trigger on the point that is written last or read the values with
conditions that tolerate either order.

## Real OPC servers

Simulation stays out of production by construction:

* The simulator and the setup tool are separate programs, started by a person or by compose profile `simulation`.
* Demo objects are named `SIM-*`/`OPC-SIM`, so they are easy to find and remove (switch the groups off or delete them).
* A real server is configured like any connection: protocol **OPC UA**, endpoint `opc.tcp://host:4840`, node ids as tag
  addresses (`ns=3;s=Line1.Counter`), and **security on** (`useSecurity` true is the default; set the user name with
  `userName` and `passwordEnvironmentVariable`, and trust the server certificate in the gateway's `pki/trusted` folder).
  See the edge gateway README.
* `EdgeGateway:AllowSimulation` is only for the built-in simulator protocol and stays false in production; it is not needed
  for the OPC UA simulator.

## Tests

* `OpcSimulatorTests` (unit): machine behaviour, handshakes, faults, valid node ids, every demo formula and action parses,
  every trigger and action type is used.
* `OpcSimulationApiTests` (integration, PostgreSQL): the simulator runs in the test, the setup creates the configuration
  through the REST API (and a second run changes nothing), the test plays the gateway with the real OPC UA driver, and
  proves start-up, interval, interval-with-formula, point-change, point-change-with-formula and manual triggers, and the
  four action types. Writes are checked in the simulator and by reading the tag back over OPC UA.

## Limits

Only the unsecured OPC UA endpoint, anonymous login, one machine. No alarm and condition events, history or methods.
Docker files untested. The OPC UA node ids of a real server must be entered by hand (no browse import yet).

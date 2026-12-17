# MES.MachineIntegration: Machine integration engine

**Status: PARTIAL (roadmap Phase 5). In development, not production-ready.**

Connects machines to the MES through edge gateways. The MES never controls safety functions: interlocks that protect
people stay in the machine's own safety system, and every write from the MES is supervised, audited and expires if
it cannot be delivered in time.

## What is in this project

| Part | Contents |
|---|---|
| `Drivers/` | Protocol drivers used by the edge gateway: OPC UA (OPC Foundation client 1.5), MQTT (MQTTnet 5, JSON path into payloads), Modbus TCP and Modbus RTU (serial or over TCP, block reads, word order), REST (JSON polling) and a simulator. The simulator is refused unless the MES and the gateway both allow simulated machines, which only development and test environments do. |
| `Edge/` | The gateway protocol: `GET /api/v1/edge/configuration` and `POST /api/v1/edge/upload`, authenticated with the `X-Gateway-Key` header. Uploads are idempotent by batch id. |
| `Services/` | Machine configuration (gateways, connections, tags, alarm rules, handshakes), upload processing (live values, history, machine state, production counts, alarms, Andon calls, handshake answers), monitoring, supervised writes, Andon and the Andon board, and background housekeeping. |

## How the data flows

1. An engineer creates an edge gateway for a plant and issues a key (shown once; only its SHA-256 hash is stored).
2. Connections are configured per machine: protocol, address, polling interval, reconnect delays, and tags. A tag
   has a data type, access, scaling (`raw × factor + offset`), a deadband, an optional signal role (running, fault,
   setup, good count, scrap count, cycle time) and an optional history flag.
3. The gateway downloads its configuration, polls the machines, buffers values on disk and uploads them.
4. The MES updates the live values, derives the machine state (offline, down, setup, running, idle), records state
   periods and events, raises and clears alarms (optionally with an Andon call), answers handshakes with a write
   command, and, when the connection reports production, confirms the counted parts on the operation running on the
   machine.
5. Write commands go back to the gateway in the upload response. They expire after
   `MachineIntegration:WriteCommandLifetimeSeconds` and a late write is never executed.

## Production database (PDS) and historical database (ODS)

Live values, recent history, alarms and events are written to the production database (connection string `Mes`).
The housekeeping job moves history older than `MachineIntegration:LiveHistoryDays` (7 days) to the historical
database (connection string `MesArchive`, schema `archive`) and only then deletes it from the production database.
Tag history queries read both and merge them. Without a `MesArchive` connection string, old history is deleted after
the retention days instead.

## Settings (section `MachineIntegration`)

| Setting | Default | Meaning |
|---|---|---|
| `AllowSimulatedMachines` | false | Allows simulator connections. Only in development and test environments. |
| `RunHousekeeping` | true in the API, false in the portal | Runs escalation, offline detection, write expiry, archiving and e-mail. One host only. |
| `GatewayOfflineAfterSeconds` | 90 | A gateway that has not been heard from is shown offline and its machines become Offline. |
| `WriteCommandLifetimeSeconds` | 60 | Writes not delivered in time expire. |
| `LiveHistoryDays` | 7 | History older than this moves to the historical database. |
| `TagHistoryRetentionDays` / `EventRetentionDays` | 90 / 365 | Retention when no historical database is configured. |

## Not implemented yet

Siemens S7, EtherNet/IP, PROFINET, IPC-CFX, IPC-Hermes, SECS/GEM and WebSocket drivers (they appear as planned and
cannot be configured), OPC UA subscriptions (values are polled), certificate management screens for OPC UA, mobile push
notifications, and the SQL Server migration has not been run against a SQL Server instance.

# MES.EdgeGateway: Edge gateway worker

**Status: PARTIAL (roadmap Phase 5). In development, not production-ready.**

An independent .NET worker installed on a computer near the machines. It talks to the machines with their own
protocols and forwards the data to the MES over HTTPS. It keeps working while the MES or the network is down.

## Features

- Remote configuration: downloads its connections and tags from the MES and caches them in `configuration.json`, so
  it can start without the MES.
- One runner per connection with automatic reconnect (delay doubles from the minimum to the maximum).
- Change detection with deadband, scaling to engineering units, a refresh of unchanged values every 5 minutes, and
  bad quality reported once.
- Store and forward: every value goes to a SQLite buffer (`buffer.db`) first and is deleted only after the MES
  confirms the batch. A retried batch keeps its id, so the MES never counts it twice. When the buffer is full the
  oldest values are dropped and counted.
- Urgent tags (handshake triggers) are uploaded at once.
- Write commands are executed once per command id, never after they expire, and their results are reported back.
- Health reporting: version, host name, buffer size, dropped values and connection states are visible in the MES.

## Install and run

1. In the MES portal, open **Machines → Edge gateways**, create a gateway and choose **Issue key**. Copy the key.
2. On the gateway computer set the settings (environment variables keep the key out of files):

   ```bash
   EdgeGateway__ServerUrl=https://mes.example.com/
   EdgeGateway__GatewayKey=<the key>
   EdgeGateway__DataDirectory=/var/lib/mes-edge
   ```

3. Run `dotnet MES.EdgeGateway.dll`, or install it as a Windows service or a systemd service.

Secrets for machines (for example an OPC UA or MQTT password) are never stored in the MES: the connection options name
an environment variable on the gateway computer, such as `"passwordEnvironmentVariable": "MES_PLC1_PASSWORD"`.

`EdgeGateway:AllowSimulation` must stay false outside development and test environments.

## Machine Integrator client

When the gateway is set to **Run action groups on: Edge gateway** in the MES, it also runs the action groups of its
connections (see `documentation/MachineIntegrator/README.md`): a local queue database `integrator.db`, local log files
and writes, and process/Andon actions forwarded to the MES. Settings: section `EdgeGateway:Integrator`.

# MES.Electronics: Electronics industry package (Phase 8)

**Status: PARTIAL (in development).**

* **Moisture sensitive components** (`MoistureSensitiveItem`): MSL 1 to 6 floor life, clock while out of the bag, dry
  storage pauses it, a bake (8 hours or more) resets it. `GET .../moisture-items/check/{code}` tells a line station
  whether a package may be placed.
* **Solder paste** (`SolderPasteJar`): refrigerator, warm-up before opening, time out of the refrigerator, time in use,
  expiry. `GET .../solder-paste/check/{code}`.

Permissions: `electronics.read`, `electronics.operate`, `electronics.manage`. API: `/api/v1/electronics`.

Not yet: board and panel serial traceability, feeder and stencil management, reflow profiles, automatic calls of the
checks from production, IPC-CFX.

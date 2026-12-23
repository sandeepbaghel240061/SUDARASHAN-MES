# Portal helper scripts

Browser helpers for shopfloor use in `src/MES.Web/wwwroot/js/`. They were designed after studying what the DELMIA Apriso portal scripts do (barcode entry with auto-advance, numeric fields, resizable grids, kiosk key blocking, idle timeout, on-screen keyboard). All code here is written from scratch for Blazor; nothing is copied from Apriso.

All helpers use event delegation or a `MutationObserver`, so they work on screens that Blazor renders later. Turn a feature on by adding the `data-mes-*` attribute to the element.

| Script | Attribute | What it does |
|---|---|---|
| `mes-scan-input.js` | `data-mes-scan`, `data-mes-scan-prefix`, `data-mes-scan-suffix`, `data-mes-autoadvance-group`, `data-mes-autoadvance-when-full`, `data-mes-submit` | Scanner Enter moves to the next field, strips prefix/suffix, last field presses the submit button |
| `mes-numeric-input.js` | `data-mes-numeric`, `data-mes-min`, `data-mes-max`, `data-mes-decimals`, `data-mes-allow-negative` | Numeric-only typing, range check on leave without alert boxes |
| `mes-keypad.js` | `data-mes-keypad` | On-screen numeric keypad for touch terminals |
| `mes-resizable-table.js` | `data-mes-resizable="key"` | Drag column edges, widths remembered in the browser |
| `mes-table-export.js` | `data-mes-export="file-name"` | Copy and CSV buttons (Excel-safe, formula-injection guarded) |
| `mes-keyboard-guard.js` | `<body data-mes-kiosk>` (setting `Portal:KioskMode`) | Blocks Backspace/Alt+arrows/context menu outside fields; `/` jumps to search |
| `mes-idle-warning.js` | setting `Portal:IdleTimeoutMinutes` (0 = off) | Warning banner then real sign-out |

Tests: `cd tests/MES.PortalScripts && npm test` (Node 20+, no packages needed) and `PortalScriptsTests` in MES.UnitTests (script files exist and are loaded; help topic exists).

Help for users: `/help/portal-tools`.

Not ported on purpose: third-party libraries in the Apriso folder (jQuery, jQuery UI, Kendo, DevExtreme, SignalR, PouchDB, annyang voice commands, Chinese IME virtual keyboard layouts), Apriso-specific screen/ASP.NET postback glue, and the Process Builder / Machine Integrator client code.

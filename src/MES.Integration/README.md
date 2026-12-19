# MES.Integration: ERP, PLM and external integration (Phase 9)

**Status: PARTIAL (in development).** See the gaps below.

Connects the MES to ERP, PLM and other systems over HTTPS and JSON.

* **Connections** (`IntegrationConnection`): address, authentication mode and the NAME of a secret. Secrets are never
  stored in the database; the host resolves `Integration:Secrets:{name}` (user secrets, environment variables, key vault).
* **Flows** (`IntegrationFlow`): one flow per connection, direction and kind of data, with a field list that translates
  names, units and formats (trim, upper/lower case, number, yes/no, date, lookup table, default value, required).
  An active outbound flow is the subscription that makes the MES send that kind of event.
* **Inbound** (ERP/PLM to MES): `POST /api/integration/inbound/{connectionCode}/{entityType}` with a service account
  that holds `integration.inbound`. Material master and production orders. The document is stored first, translated with
  the inbound flow, and applied through the normal services (all rules and permissions apply to the service account).
  The `Idempotency-Key` header makes a repeated delivery harmless. A document that cannot be applied stays as a failed
  message; fix the cause (for example create the missing unit) and retry it.
* **Outbound** (MES to ERP): production order status and production confirmations are written to the outbox in the
  same transaction as the production change. A sender (API host only) delivers them with retries
  (1, 5, 15 minutes, 1 and 6 hours; 6 attempts), HMAC signature, `Idempotency-Key`, and in order per production order.
  Permanent errors (4xx except 408/423/429) and exhausted retries become dead letters that a person can retry or discard.
* **Databases**: open and recent messages live in sudarashanPDS; finished messages older than 30 days move to
  SudarshanODS (`IntegrationMessages`) when the archive connection string is configured.

Security: only https is accepted unless `Integration:AllowInsecureHttp` is set; `Integration:AllowedHosts` limits the
hosts the server may call; redirects are not followed; outbound bodies can be signed.

Gaps (planned): BOM / routing / CAD import from PLM, ERP master data other than materials (customers, suppliers),
goods receipt and stock level exchange, file drop (CSV/XML/IDoc) and SFTP, SOAP, message queues, per-system adapters
(SAP, Oracle, Dynamics), webhooks signed by the sender (inbound signature check), API-key authentication for senders,
notification when a message becomes a dead letter, screens for field-mapping testing with live data.

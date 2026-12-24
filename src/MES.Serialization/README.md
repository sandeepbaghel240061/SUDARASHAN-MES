# MES.Serialization

- Serial number schemes per serial-controlled material: pattern with tokens {SEQ} {YYYY} {YY} {MM} {DD} {ORDER} {LINE} {PLANT} {MATERIAL}, sequence length, first number, reset policy (never, yearly, monthly, daily). Numbers are unique per material (unique index) and already used numbers are skipped.
- Whether a product is serialized is the material flag "serial-controlled" in the master data.
- Rules for the level at which defects are logged (order or unit), per plant, production line or product; the most specific rule wins. The rework module follows the rule.

API: `/api/v1/serialization`. Permissions: `serialization.read`, `serialization.manage`.

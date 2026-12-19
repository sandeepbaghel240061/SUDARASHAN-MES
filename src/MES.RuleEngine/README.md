# MES.RuleEngine: Business rule engine

**Status: IN DEVELOPMENT (roadmap Phase 3). Not production-ready.**

Business rules are asked at *trigger points* (operation start, production report, operation completion, material
consumption, process evaluation). A rule has a condition in the process expression language over the facts of the
trigger point (order, operation, machine with live tag values, operator, material, lot) and an action: **Block**,
**Warn**, **CreateNonconformance**, **StartProcess** or **Notify**. Messages can use `{{expression}}` values.

A rule starts as a draft; a second person activates it, and changing an active rule sends it back to draft.
A blocking rule refuses the action before anything is changed (the evaluation is still recorded). Evaluations older than
`RuleEngine:LiveEvaluationDays` (30) move to the ODS. API: `/api/v1/rules`.

# MES.ReasonCodes

One reason catalog for every module, and the link between those reasons and the quality module.

- **Catalog**: codes with category, hierarchy (parent group), the contexts in which they may be chosen, severity,
  "comment required", retire/reactivate and translations. `ReasonCodeDefaults` is the starter catalog.
- **Recorder** (`IReasonCodeRecorder`, defined in MES.Application): every module that asks for a reason calls it
  (production scrap/rework/hold/cancel/short close/pause, material lot status, maintenance hold/cancel, nonconformance
  report, inspection decision). It checks the code, stores one `ReasonCodeUsage` per event in the same unit of work and
  returns the text for the module's own reason field. Without this module the old free text keeps working.
- **Quality rule** per code (`QualityAction`): raise a nonconformance, or raise it and block the lot, from a minimum
  quantity. Implemented in MES.Quality (`ReasonQualityActions`). An open nonconformance for the same reason and
  order or lot is extended instead of duplicated.
- **Machine stops**: `DowntimeReasonService` lists down/idle periods and attaches a reason to each.
- **Analysis**: Pareto by occurrences, quantity or minutes across modules, context summary, event list, report dataset
  `reason-events`.
- **PDS / ODS**: events older than `ReasonCodes:LiveUsageDays` (365) move to the historical database
  (`archive.ReasonUsages`); analysis reads both. The catalog and nonconformances stay in the live database.
- **Required reasons**: `ReasonCodes:RequiredContexts` (list of context names) makes a code mandatory in those contexts.
- **Permissions**: `reasoncodes.read`, `reasoncodes.record` (assign machine stop reasons), `reasoncodes.manage`.

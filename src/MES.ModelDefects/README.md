# MES.ModelDefects

Quality defects recorded on the parts of a 3D model (module `MES.Models3D`), linked to the quality module.

- **Component mapping** (`ModelComponentMapping`): a named part of a GLB file stands for a BOM component, operation,
  machine part, tool or product. Suggestions come from `ComponentNameMatcher` (names against materials, tools, machines);
  nothing is saved until a person accepts.
- **Defects** (`ModelDefect`): part + marker position + defect type (quality defect catalog) + reason + severity +
  quantity + context (production order, lot, serial number, inspection lot) + optional photo + optional nonconformance
  (NCR) raised through `INonconformanceService`.
- **Analysis**: heat-map per part and Pareto (component, defect type, reason) from `DefectAnalysis`.
- **Reasons**: codes come from the shared reason-code catalog (`MES.ReasonCodes`, context `ModelDefect`) through
  `IDefectReasonCatalog`; recording goes through `IReasonCodeRecorder`, which checks the code, counts the event for the
  cross-module Pareto and runs the quality rule of the code (it can raise the nonconformance that the defect is linked to).
- Defects stay in the live database (low volume); there is no ODS archive for them yet.

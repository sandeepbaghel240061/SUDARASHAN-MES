# Help and demo data

## Help
- Every screen of the portal and the Process Builder has a **Help** button in the top bar. It opens the help of the
  current screen as HTML: purpose, steps for each operation, field meanings and a worked example with demo data.
- `/help` lists all topics, `/help/page?route=/master-data/materials` is one topic as a stand-alone HTML page
  (printable, no sign-in needed). Both the portal and the builder serve these.
- All text lives in one place: `src/MES.Shared/Help/Topics/*.cs`. A new screen needs a new topic; the unit test
  `HelpCatalogTests` reads every `@page` of both apps and fails when a screen has no help.

## Demo data
- Codes are in `src/MES.Shared/Help/DemoDataSet.cs` and all start with `DEMO-` (family, supplier, customer,
  3 materials, 1 product, 2 operators). The older development seed adds plant PUN1, line L1, work center WC10 and
  machine TRQ-0001.
- Switch on with `Seed:DemoData=true` (on in Development, **off** in appsettings.json). It is ignored, with a warning,
  when the environment is `Production`.
- Reset: start once with `Seed:ResetDemoData=true`. Only records whose code starts with `DEMO-` are removed and
  created again; a demo record that other data already uses is kept. Real data is never touched.

# MES.Models3D

3D models for the shop floor: upload a GLB file, link it to products, routings, operations, machines or tools,
add annotations (markers, highlighted parts, camera views) and play numbered annotations as a step-by-step work
instruction. The viewer itself is in the portal (`MES.Web/wwwroot/js/model-viewer.js`).

- Only GLB (binary glTF 2.0) is accepted. STEP, CATIA and similar CAD files must be converted outside the system.
- The file is stored in the production database in its own table (`models3d.Contents`); lists never read it.
  The default limit is 50 MB (`Models3D:MaxFileMegabytes`).
- Permissions: `models3d.read`, `models3d.manage`.

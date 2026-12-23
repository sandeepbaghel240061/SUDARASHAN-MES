# Sample 3D models for the viewer

Three binary glTF (GLB) assemblies for trying the 3D viewer. Each part is a separate named node with its own material,
so explode view and part highlighting work. Units are metres.

| File | Parts | Good for |
|---|---|---|
| `models/centrifugal-pump-assembly.glb` | 14 (base plate, housing, inlet flange, discharge pipe, impeller, shaft, rear cover, shaft seal, motor, coupling guard, 4 cover bolts) | Explode view: the impeller sits inside the housing |
| `models/two-stage-gearbox.glb` | 13 (housing parts, translucent cover plate, shafts, pinions, idler, output gear, bearings, filler cap) | Highlighting similar parts, annotations on gears |
| `models/clamping-fixture.glb` | 12 (base plate, locating blocks and pins, workpiece, clamp bracket, cylinder, rod, pad, sensor, fitting) | Operation work-instruction annotations |

Regenerate: `pip install numpy && python3 tools/sample-models/generate_sample_models.py tools/sample-models/models`

## How to upload

1. Sign in to the portal and open **3D Models** (`/models-3d`).
2. Click **Upload model**, enter a code and name, pick a `.glb` file and click Upload.
3. Optional: link the model to a routing operation (link code `ROUTINGCODE/OPNO`) so the 3D button appears on that routing.

## Things to try

- Explode: pump. Spread the parts and check the impeller comes out of the housing and the four cover bolts separate from the rear cover.
- Highlight: select "Impeller", "Shaft" and "Motor" in the part list and check only that part lights up.
- Annotation: pump, add "Torque cover bolts to 25 Nm" on a cover bolt and "Check seal for leaks" on the shaft seal.
- Annotation: fixture, add "Seat workpiece on both locating pins" and "Clamp pressure 5 bar" on the pneumatic cylinder.
- Transparency: gearbox, orbit through the translucent cover plate to see the gear train.
- Reload: save the annotations, reopen the model and confirm they are still there.

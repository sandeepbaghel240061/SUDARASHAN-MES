# MES.Dispensing

Weighing and dispensing of recipe ingredients (idea from the Apriso weigh and dispense documents, own design).

- Scales are registered with capacity, resolution and a calibration interval. An uncalibrated or expired scale is refused.
- A batch ingredient is dispensed in one or more weighings (containers) of one lot. The service checks the lot (right material, released, not expired), calculates net = gross - tare, and keeps the running total against the tolerance of the recipe.
- A weighing that would go above the upper tolerance limit is refused (material cannot be taken out of a batch).
- "Complete" writes the total into the batch record (a deviation note is needed below the lower limit).
- A second person confirms every weighing (four-eyes).
- Schema `dispensing`; permissions `dispensing.read`, `dispensing.operate`, `dispensing.verify`, `dispensing.manage`.

Gap: scale readings are typed or posted by an integration; there is no direct serial/TCP scale driver, and the stock of the lot is not reduced yet.

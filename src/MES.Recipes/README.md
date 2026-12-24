# MES.Recipes

Master recipes for batch and process manufacturing and the batch records made from them.

- Recipe: product, nominal batch size, ingredients with tolerance, phases in order, process parameters with target, limits and critical flag. Draft, Released (frozen), Obsolete; changes go into a new revision.
- Batch: made from a released recipe, scaled to the planned quantity; ingredient weighing with lot numbers, phases in order, recorded values. Values outside limits need a deviation note and count as deviations of the batch; critical parameters must be recorded before a phase completes.

API: `/api/v1/recipes`, `/api/v1/batches`. Permissions: `recipes.read`, `recipes.manage`, `recipes.release`, `recipes.execute`.

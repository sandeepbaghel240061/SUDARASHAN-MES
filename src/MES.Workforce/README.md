# MES.Workforce: Workforce and labor

**Status: Partial (roadmap Phase 7b). In development, not production-ready.**

- `IWorkforceService`: skill catalog, operator qualifications (grant, renew, revoke; nobody can qualify their own
  operator record), skill matrix, labor report from production reports, qualification check.
- `WorkforceReadinessCheck`: an `IOperationReadinessCheck` that refuses starting and reporting an operation that needs a
  skill (routing operation `SkillCode`) unless the operator holds a valid qualification of level Qualified or higher for
  it, at that work center. Skills that are not in the catalog or inactive are not enforced, so the check can be rolled
  out skill by skill.

The operator master itself stays in MasterData.

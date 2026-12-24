# Global Process Manager

See `src/MES.Deployment/README.md` for concepts, safety rules and configuration.

Typical flow: create a project, add processes and rules, generate a package, deploy it to an environment
(approval and scheduling optional), check the Global View, roll back if needed. The screens are in the separate Global Process Manager application (http://localhost:5103, `src/MES.GlobalProcessManager`); each has an HTML help topic.

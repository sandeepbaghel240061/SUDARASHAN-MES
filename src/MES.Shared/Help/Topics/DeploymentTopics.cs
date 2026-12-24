namespace MES.Shared.Help;

/// <summary>Help for the Global Process Manager (a separate application, like the Process Builder): projects, packages, deployments across sites, approval and rollback.</summary>
internal static class DeploymentTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/", "Global deployment view", "Which build of every project is in place on every environment, what waits for approval, what failed, and which items were changed locally after a package put them there.")
            .Operation("See where every project stands", "Read the table Deployed builds.", "Green means the environment has the newest build, yellow means it is behind, grey means the project was never deployed there.")
            .Operation("Find problems", "Look at the counters: waiting for approval, scheduled, failed.", "Open History to approve, redeploy or roll back.")
            .Operation("Check local overrides", "Read the list Local overrides.", "These items were changed on this system after a package put them here. The next deployment leaves them alone unless you choose to overwrite local changes.")
            .Field("Newest build", "The highest build number of any package of the project in this repository.")
            .Field("Behind", "The environment has an older build than the newest package.")
            .Example($"Project {DemoDataSet.DeploymentProjectCode} has build 2; the test system still has build 1, so its cell is yellow.")
            .InApplication(HelpApplication.GlobalProcessManager)
            .Build();

        yield return HelpTopicBuilder.For("/environments", "Deployment environments", "The places packages go: this system and other sites or stages. The primary environment collects the reports of the others.")
            .Operation("Register another system", "Press New environment.", "Enter a code, name and stage (development, test or production).", "Enter the API address of the other installation and a secret name; set the secret value in the server configuration under Deployment:Secrets, never here.", "Save.")
            .Operation("Require approval", "Tick Every deployment needs the approval of a second person. Use it for production.")
            .Operation("Switch a system off", "Press Switch off. Nothing can be sent there until you switch it on again.")
            .Field("This system", "Packages are deployed here directly. The other environments are reached by sending the package.")
            .Field("Primary", "The environment that gets a report whenever another system deploys a package.")
            .Example($"Register {DemoDataSet.PlantBEnvironmentCode} as a production system that needs approval, address https://mes-plant-b.example.test.")
            .InApplication(HelpApplication.GlobalProcessManager)
            .Build();

        yield return HelpTopicBuilder.For("/projects", "Deployment projects", "A project lists the processes and rules that are transported together. Packages are generated from a project.")
            .Operation("Make a project", "Press New project.", "Enter a code, a name and, if you like, a folder such as Release 2/Assembly.", "Save; the project opens.")
            .Operation("Find a project", "Type part of the code, name or folder and press Enter.")
            .Field("Made on", "The site the project was made on. A project that came from another site is read-only here.")
            .Field("Newest build", "The number of the last package generated from the project.")
            .Example($"Open {DemoDataSet.DeploymentProjectCode}, the demo project with a process and a rule.")
            .InApplication(HelpApplication.GlobalProcessManager)
            .Build();

        yield return HelpTopicBuilder.For("/projects/{Id}", "Deployment project", "The items of one project, the projects it needs, what changed since the last package, and the button that generates a package.")
            .Operation("Add an item", "Press Add item, pick a process or rule from the list and press Add.", "Items it needs are added by the system, for example the process that a rule starts. They are marked as added automatically.")
            .Operation("See what changed", "Press Detect changes.", "Each item shows New, Changed, Unchanged or Missing compared with the last package.")
            .Operation("Leave an item out", "Press Ignore on the item. It stays in the project but is not put into packages. Press Include to take it back.")
            .Operation("Require another project", "Press Add required project and pick it. Its package must be deployed first.")
            .Operation("Generate a package", "Press Generate package.", "Choose Everything for the first package, then Latest changes or All changes, or pick items yourself.", "Enter the case reference of your change request and press Generate.")
            .Field("Everything", "All items. It must be deployed on an environment before change packages can follow.")
            .Field("Latest changes", "Only items that are new or changed since the previous package.")
            .Field("All changes", "Everything that changed since the last Everything package.")
            .Field("Missing", "The item no longer exists or has no released version. Release it, remove it or ignore it before generating.")
            .Example($"In {DemoDataSet.DeploymentProjectCode} generate Everything, change the rule {DemoDataSet.BlockNokRuleCode}, press Detect changes and generate Latest changes.")
            .InApplication(HelpApplication.GlobalProcessManager)
            .Build();

        yield return HelpTopicBuilder.For("/packages", "Package repository", "All packages known to this system: made here, loaded from a file or received from another site. A package never changes after it was made.")
            .Operation("Look inside", "Press Details to see the items, the packages that must come first and where it was deployed.")
            .Operation("Compare with this system", "Press Compare.", "Each item shows whether this system lacks it, has the same, has a different one, or has one that was changed locally.")
            .Operation("Deploy on this system", "Press Deploy or send and pick this system.", "Keep With dependencies ticked so packages that must come first are deployed in order.", "Tick Overwrite local changes only if you want to replace items that were changed here.", "Press Deploy. On an environment that needs approval the deployment waits in History.")
            .Operation("Send to another system", "Press Deploy or send and pick the other system.", "Tick Have the other system deploy it if it should deploy at once, then press Send.")
            .Operation("Move by file", "Press Save file to download a package. On the other system press Load from file and pick it.")
            .Operation("Mark as deployed", "Pick this system, tick Only mark as deployed, give a reason and press Mark as deployed. Nothing is changed; later packages that depend on it can then be deployed.")
            .Field("Checksum", "Proves the package was not changed. A damaged or edited file is refused.")
            .Field("Built from", "Everything, Latest changes, All changes or From selection.")
            .Example($"Load the file {DemoDataSet.DeploymentProjectCode}-build-1.gpm.json that came from the head office, compare it, then deploy it with dependencies.")
            .InApplication(HelpApplication.GlobalProcessManager)
            .Build();

        yield return HelpTopicBuilder.For("/actions", "Deployment history", "Everything done with packages: who deployed what, where and when, what each item did, and what waits for approval.")
            .Operation("Approve a deployment", "Open an action that is Pending approval, read what it does and press Approve.", "Enter your password. The person who asked for the deployment cannot approve it.")
            .Operation("Reject", "Press Reject, give the reason and your password.")
            .Operation("Try again after a failure", "Open the failed action and press Redeploy. Only the failed or skipped items are tried again.")
            .Operation("Roll back", "Open a finished deployment and press Roll back, give a reason.", "Every item it created or changed is put back; created items are switched off. Only the latest deployment of a project can be rolled back.")
            .Operation("Cancel", "Open an action that is scheduled or waiting for approval and press Cancel.")
            .Field("Created, Updated, Unchanged", "What happened to the item.")
            .Field("Skipped", "The item was changed here after the last deployment, so it was left alone.")
            .Field("Scheduled", "Will run at the chosen time.")
            .Example($"A deployment of {DemoDataSet.DeploymentProjectCode} on {DemoDataSet.PlantBEnvironmentCode} waits for approval; the plant manager approves it with a password.")
            .InApplication(HelpApplication.GlobalProcessManager)
            .Build();

        yield return HelpTopicBuilder.For("/services", "Service hub", "Every service the Global Process Manager keeps in touch with: MES API instances, portal, Process Builder, edge gateway, integration services and other sites. It checks health, records versions, compares the builds each service holds with what is expected, and pushes packages to all of them.")
            .Operation("Register a service", "Press Register service.", "Enter a code, name, kind and the address, for example http://localhost:5102 for the Process Builder.", "Tick Holds packages for an MES API; enter the node (environment) it belongs to and the secret name for its token.", "Save; the hub checks it within a minute.")
            .Operation("Check health now", "Press Check all now, or Check on one row.", "The hub also checks every service by itself (Deployment:ServiceCheckIntervalSeconds, default 60 seconds) and the page refreshes every 15 seconds.")
            .Operation("Find drift", "Look at the column Builds: Drifted means the service holds other builds than expected. Press Drift to see each project: Behind, Ahead or Missing.", "Fix it by pushing or deploying the newest package.")
            .Operation("Push a package to every service", "Under Push a package to every service pick the package, tick Deploy it there too if wanted and press Push to all.", "Each service that holds packages answers Sent, Deployed, Skipped or Failed.")
            .Operation("See what happened", "Press Events on a row, or read Latest events: health changes, drift and pushes.")
            .Field("Health", "Healthy answers the health address. Degraded failed once. Down failed several times in a row.")
            .Field("Builds", "In step, Drifted, Unreachable (service down), Unknown (not reported yet) or Not applicable (it reads processes and rules from an API, so only its health counts).")
            .Field("Node", "The environment the service belongs to. Empty means this system.")
            .Example($"Register {DemoDataSet.ProcessBuilderServiceCode} at http://localhost:5102 and see it turn Healthy while the Process Builder runs.")
            .InApplication(HelpApplication.GlobalProcessManager)
            .Build();

        yield return HelpTopicBuilder.For("/signin", "Sign in", "Sign in to the Global Process Manager with your MES account.")
            .Operation("Sign in", "Enter user name and password and press Sign in.", "You need a deployment permission (read, design, generate, deploy, approve or manage) to see anything.")
            .Example("The same administrator you use in the portal.")
            .InApplication(HelpApplication.GlobalProcessManager)
            .Build();
    }
}

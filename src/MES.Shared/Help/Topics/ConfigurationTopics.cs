namespace MES.Shared.Help;

/// <summary>Help for the Configuration Manager, the separate application where everything the MES needs configured is viewed and saved.</summary>
internal static class ConfigurationTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/", "Configuration Manager", "One place for everything the MES needs configured: addresses of the servers, the two databases, security, e-mail, machines, analytics, integration, history and monitoring. Each tab holds the settings of one subject. Nothing is changed until you press Save.")
            .Operation("Change a setting", "Open the tab of the subject.", "Change the value. The marker Changed appears and the number of unsaved changes is shown at the top.", "Press Save. The values are checked first; an error stops the save and tells you which field to correct.", "Restart the services that read the setting (the field says Restart needed), unless the field says it applies at once.")
            .Operation("Reuse an address everywhere", "Open System settings and look at Variables.", "Change WebAddress or AppAddress, or press Add variable to make your own.", "In any other field write ${AppAddress} (with the dollar sign and braces) wherever the name belongs, for example http://${AppAddress}:5101.", "The line under the field shows the finished value.")
            .Operation("Set up the databases", "Open Database connections.", "Choose the database product, then fill server, database name and user for the production database (PDS) and for the history database (ODS).", "Type the password. It is stored encrypted and is never shown again; the field then reads Secret is set.", "Press Test production database and Test history database. The answer shows the server version, or the reason why it did not work.")
            .Operation("Test before you save", "Press the Test button of the tab. The test uses the values on the screen, also those that are not saved yet.", "A green answer means it works; a red answer says why not. The passwords never appear in the answer.")
            .Operation("Change a secret", "Press Change next to the secret, type the new value and press Save. Press Remove to delete a stored secret. Use Generate on the signing key to make a strong random key.")
            .Operation("Go back to the standard value", "Press the small Default button next to a field. The field uses the standard value of the product again.")
            .Operation("Reload", "Press Refresh to throw away your unsaved changes and read the saved file again. If somebody else saved in the meantime you are asked to refresh.")
            .Field("Changed", "The value differs from the saved one and is not saved yet.")
            .Field("Restart needed", "The service reads this setting at start. Restart it after saving. Services read the shared settings file when they start.")
            .Field("${Name}", "A variable from System settings, replaced by its value wherever it is written.")
            .Field("Secret is set", "A password or key is stored (encrypted). It cannot be read back; type a new value to change it.")
            .Field("Default", "The value the product uses when nothing is stored.")
            .Example("Open System settings, set AppAddress to your server name, open Database connections, choose SqlServer, enter ${AppAddress} as server, the databases sudarshanPDS and SudarshanODS, press both Test buttons, then Save.")
            .InApplication(HelpApplication.ConfigurationManager)
            .Build();

        yield return HelpTopicBuilder.For("/history", "Change history", "Every save of the settings, with what changed, and the earlier versions you can go back to. Secrets are only shown as changed, never with their value.")
            .Operation("See what changed", "Read the table Changes. Each save lists the settings, the old value and the new value.")
            .Operation("Go back to an earlier version", "Find the version in the list Earlier versions.", "Press Restore and confirm. The earlier values become the current ones as a new save, so nothing is lost.", "Restart the services that read the changed settings.")
            .Field("Version", "The number of the save. Each save adds one.")
            .Field("By", "The user of the computer who pressed Save.")
            .Example("After a wrong database password was saved, open History, press Restore on the version before it and restart the API.")
            .InApplication(HelpApplication.ConfigurationManager)
            .Build();

        yield return HelpTopicBuilder.For("/licence", "Licence", "Loads the licence that your supplier issued and shows what it allows: the modules, the number of users, plants and machines, and the end date. The services pick up a new licence within seconds; no restart is needed.")
            .Operation("Trust the licence authority (once)", "Your supplier gives you a public key file (licence-authority.pem) together with the first licence.", "Paste its text into Trusted licence authority and press Trust this authority.", "Compare the fingerprint with the one the supplier tells you. After this, the key cannot be changed from the screen.")
            .Operation("Load a licence", "Press Choose file and pick the .meslicence file, or paste its text.", "Press Check and load licence. The signature, the installation and the dates are checked first; a message tells you why a licence is refused and nothing is changed in that case.", "The new licence takes effect at once. The old one stays in Licences loaded before.")
            .Operation("Tie a licence to this installation", "Copy the Installation id and send it to your supplier. The licence they return only works on this installation.")
            .Field("Mode Full", "Everything in the licence works.")
            .Field("Mode Grace", "The licence has ended; everything still works for the grace days, with a warning.")
            .Field("Mode ReadOnly", "The licence has ended and the grace period is over: data can be read and exported but not changed. Nothing is deleted or hidden, and you can still sign in and load a licence.")
            .Field("Trial", "Without a licence the product runs as a trial for 60 days with every module and a limited size.")
            .Field("Not licensed", "The module is not part of the licence; its screens and API calls are refused with a clear message.")
            .Example("The licence ended last month and the grace period is over: the portal shows a red banner and saving is refused. Load the renewed licence here and work continues at once.")
            .InApplication(HelpApplication.ConfigurationManager)
            .Build();
    }
}

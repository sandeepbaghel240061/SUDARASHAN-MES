namespace MES.Shared.Help;

/// <summary>Help for the Licence Creator, the supplier's application that issues signed licences.</summary>
internal static class LicenceCreatorTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/", "Licence Creator", "Issues licences for SUDARASHAN-MES. The private key that signs licences stays in this application's folder (encrypted); the MES only knows the public key, so it can check a licence but cannot make one.")
            .Operation("Issue the first licence", "Open Authority key and create the key pair once.", "Open Customers and add the customer.", "Open New licence, choose the customer, the modules, the limits and the dates, type the passphrase and press Issue licence.", "Download the file and send it to the customer, together with the public key file the first time.")
            .Example("Create the key, add the customer ACME, choose Production execution and Quality management, 25 users, one plant, valid for one year, and issue.")
            .InApplication(HelpApplication.LicenceCreator)
            .Build();

        yield return HelpTopicBuilder.For("/authority", "Authority key", "The key pair that signs licences. The private key is encrypted with your passphrase; the public key goes to your customers.")
            .Operation("Create the key pair", "Type a passphrase of at least 12 characters twice and press Create key pair.", "Make a backup copy of the private key file shown on the screen and store it away from the MES servers.")
            .Operation("Give the public key to a customer", "Press Download licence-authority.pem and send it. The customer pastes it into the Configuration Manager, Licence page, once. Compare the fingerprint by phone if you want to be sure.")
            .Field("Fingerprint", "A short code of the public key. The customer sees the same code in the Configuration Manager.")
            .Field("Passphrase", "Protects the private key. If it is lost, no further licence can be issued; the key pair is never replaced from the screen.")
            .Example("Type a passphrase such as 'blue harbour 2026 tractor', create the key pair, download licence-authority.pem and copy the private key file to a USB stick kept in a safe.")
            .InApplication(HelpApplication.LicenceCreator)
            .Build();

        yield return HelpTopicBuilder.For("/customers", "Customers", "The customers that licences are issued to.")
            .Operation("Add or change a customer", "Fill code, name, contact and e-mail and press Save customer. The same code replaces the earlier entry.")
            .Operation("Issue a licence for a customer", "Press New licence on the row of the customer.")
            .Example("Code ACME, name Acme Works, contact Priya Shah, then press New licence on its row.")
            .InApplication(HelpApplication.LicenceCreator)
            .Build();

        yield return HelpTopicBuilder.For("/new", "New licence", "Chooses the modules, limits and validity of a licence and signs it.")
            .Operation("Issue a licence", "Choose the customer and the type.", "Set Valid from and Valid until (empty = no end date) and the Grace days.", "Set the limits for active users, plants and machines, or leave them empty for unlimited.", "Tick the modules. Platform, organization, master data and reason codes are always included.", "Type the passphrase and press Issue licence, then download the file.")
            .Operation("Tie a licence to one installation", "Ask the customer for the installation id shown in the Configuration Manager and type it into Installation id. The licence is then refused on every other installation.")
            .Field("Grace days", "After the end date everything keeps working with a warning for this many days. After that the customer can read and export data but not change it. Nothing is deleted or hidden.")
            .Field("Type", "Production for a paid licence, Evaluation for a trial by the customer, Development for tests; the application shows the type to the customer.")
            .Field("Limits", "Counted when something is added (a user, a plant, a machine). Existing data is never removed.")
            .Example("Renewal: issue a new licence with the same customer and modules and a later end date; the customer loads it in the Configuration Manager and the old one stays in the history.")
            .InApplication(HelpApplication.LicenceCreator)
            .Build();

        yield return HelpTopicBuilder.For("/issued", "Issued licences", "The record of every licence issued, and a check for licence files.")
            .Operation("Send a licence again", "Press Download on the row.")
            .Operation("Check a file", "Paste the text of a licence file and press Check. It says whether the file was signed by your key and what it contains.")
            .Example("A customer says the licence is refused: paste the file they hold and press Check; Genuine means it is yours and unchanged, anything else means the file was damaged or changed.")
            .InApplication(HelpApplication.LicenceCreator)
            .Build();
    }
}

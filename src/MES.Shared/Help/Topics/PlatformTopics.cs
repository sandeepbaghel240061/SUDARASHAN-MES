namespace MES.Shared.Help;

/// <summary>Help for sign-in, security, configuration, organization and system screens.</summary>
internal static class PlatformTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/", "Enterprise overview", "Shows live counts from the database for your tenant, so you can see at a glance what exists.")
            .Operation("Read the overview", "Open the menu on the left to go to a module.", "Click a tile to open the list behind a count.")
            .Field("Counts", "Number of records of that kind in your tenant. Demo records are included when demo data is on.")
            .Example("After demo data is seeded you see 1 company (DEMO), 1 plant (PUN1), 1 machine (TRQ-0001), 3 materials and 1 product (DEMO-PUMP-100).")
            .Build();

        yield return HelpTopicBuilder.For("/account/login", "Sign in", "Sign in with your user name and password. If multi-factor authentication is on, you also enter the code from your authenticator app.")
            .Operation("Sign in", "Type your user name and password.", "Press Sign in.", "If asked, type the 6-digit code from your authenticator app.")
            .Field("User name", "The name your administrator created for you.")
            .Example("In development the first administrator is the user named in the Seed settings (default: admin). The password is only in your local user-secrets, never in the repository.")
            .Build();

        yield return HelpTopicBuilder.For("/help/portal-tools", "Scanner, keypad and table tools", "Helpers built into every portal screen: barcode scanner entry, an on-screen keypad for touch terminals, numeric-only fields, resizable and exportable tables, an idle sign-out warning and kiosk protection.")
            .Operation("Scan codes one after another", "Click the first field and scan a barcode.", "The scanner's Enter moves the cursor to the next field.", "After the last field the Save button is pressed for you.")
            .Operation("Use the on-screen keypad", "Tap a quantity field marked for the keypad.", "Tap the digits, the point or the minus key.", "Press Done, or press Escape, to close the keypad.")
            .Operation("Resize a table column", "Drag the right edge of a column heading.", "The width is remembered in this browser.")
            .Operation("Copy or export a table", "Press Copy to paste the table into a spreadsheet.", "Press CSV to download a file that opens in Excel.")
            .Operation("Jump to search", "Press the / key when you are not typing in a field.")
            .Field("Idle sign-out", "When the administrator sets Portal:IdleTimeoutMinutes, a yellow banner counts down the last minute of inactivity. Press Stay signed in to continue.")
            .Field("Kiosk mode", "When Portal:KioskMode is on, Backspace outside a field, Alt+Left, Alt+Right and the right-click menu are blocked so a shared terminal cannot leave the screen by accident.")
            .Example("Scan lot L-2026-001 into a lot field: a scanner that adds the prefix ~ and suffix # is cleaned to L-2026-001 and the cursor moves on.")
            .Build();

        yield return HelpTopicBuilder.For("/account/access-denied", "Access denied", "You are signed in but your role does not include the permission this screen needs.")
            .Operation("Get access", "Ask an administrator to add the permission to your role under Security, Roles.")
            .Example("Operator role cannot open Security, Users. An administrator can grant security.users.view to a custom role.")
            .Build();

        yield return HelpTopicBuilder.For("/account/profile", "Profile and security", "Change your password and set up multi-factor authentication (MFA).")
            .Operation("Change password", "Type the current password.", "Type the new password twice.", "Press Change password.")
            .Operation("Set up MFA", "Press Set up MFA.", "Scan the QR code with an authenticator app.", "Type the 6-digit code and press Verify and turn on.", "Keep the recovery codes in a safe place.")
            .Operation("Turn off MFA", "Press Turn off MFA and confirm with your password.")
            .Field("Recovery codes", "One-time codes that let you sign in if you lose your phone.")
            .Example("Demo: set up MFA with any authenticator app, sign out and sign in again with a code.")
            .Build();

        yield return HelpTopicBuilder.For(["/not-found", "/Error"], "Page not found or error", "The address does not exist or something went wrong.")
            .Operation("Recover", "Use the menu to go to a known screen.", "If it repeats, give the time and what you did to your administrator; the audit trail and logs hold the details.")
            .Example("You opened /production/orders/123 but the order was deleted: use Production, Orders to find a valid one.")
            .Build();

        yield return HelpTopicBuilder.For("/audit", "Audit trail", "Immutable record of every change: who, what, when, old and new values.")
            .Operation("Find a change", "Pick the entity type or type a user name.", "Set the date range.", "Press Search and open a row to see old and new values.")
            .Field("Entity", "The kind of record that changed, such as Material.")
            .Field("Old / new values", "Field values before and after the change.")
            .Example("Search entity Material for today: you see the demo material DEMO-RM-STEEL being created by the seeder.")
            .Build();

        yield return HelpTopicBuilder.For("/notifications", "Notifications", "Messages for you, for example Andon calls and escalations for your role.")
            .Operation("Read a message", "Click Open to go to the item it is about.")
            .Operation("Mark read", "Press Mark read on one message, or Mark all as read.")
            .Example("An Andon call 'Torque tool jammed' on TRQ-0001 notifies the Team Leader role until someone acknowledges it.")
            .Build();

        yield return HelpTopicBuilder.For("/security/users", "Users", "Create accounts, assign roles, reset passwords and control access.")
            .Operation("Create a user", "Press New user.", "Enter user name, display name, e-mail and a first password.", "Choose one or more roles and press Save.")
            .Operation("Reset a password", "Open the user and press Reset password; give the temporary password in person.")
            .Operation("Deactivate a user", "Open the user and switch Active off. All sessions end immediately.")
            .Field("Roles", "Decide what the user may see and do. Permissions come from roles only.")
            .Example("Create user asha.patil, display name 'Asha Patil', role Operator. She can use the operator terminal but not Security.")
            .Build();

        yield return HelpTopicBuilder.For("/security/roles", "Roles and permissions", "Role-based access control. Changes apply to signed-in users within a minute.")
            .Operation("Create a role", "Press New role.", "Name it and tick the permissions.", "Save.")
            .Operation("Change a role", "Open the role, tick or untick permissions and save.")
            .Field("System role", "Delivered with the product; its name cannot change.")
            .Example("Create role 'Quality Viewer' with only quality.*.view permissions and give it to an auditor.")
            .Build();

        yield return HelpTopicBuilder.For("/security/organization-access", "Organization access", "Choose which companies, plants, factories and departments a role or a user can see and work with.")
            .Operation("Limit a role", "Choose A role and pick the role.", "Tick the units it may see, for example one plant.", "Save.")
            .Operation("Limit one user", "Choose A user, pick the person, tick the units and save. This adds to what their roles allow.")
            .Operation("Remove the limit", "Press No restriction and save. Someone with nothing ticked sees everything.")
            .Field("Units", "A ticked unit and everything under it. The path above it is shown so the tree still makes sense.")
            .Field("See the whole organization", "A permission that ignores these limits. Administrators have it.")
            .Example("Give the role PlantManager only plant BLR1: its users see only BLR1 and below, and the Company, Plant and Factory picker in the header offers only those.")
            .Build();

        yield return HelpTopicBuilder.For("/security/sessions", "Sessions", "Signed-in web and API sessions.")
            .Operation("End a session", "Find the session and press Revoke. The user is signed out within a minute.")
            .Example("Revoke the session of a lost shared terminal.")
            .Build();

        yield return HelpTopicBuilder.For("/security/login-history", "Login history", "Every sign-in attempt, successful or not.")
            .Operation("Investigate", "Filter by user or result.", "Look for repeated failures from one address.")
            .Example("Five failed attempts for user 'admin' within a minute point to password guessing; lock the account.")
            .Build();

        yield return HelpTopicBuilder.For("/configuration/parameters", "Configuration parameters", "Typed settings at global, plant, factory, line, work-center or machine scope. The most specific value wins.")
            .Operation("Add a parameter", "Press New parameter.", "Enter the key, data type, scope and value.", "Save.")
            .Operation("See the value that applies", "Press Resolve, pick a scope and read the winning value.")
            .Field("Key", "Dotted name such as production.oee.target.")
            .Field("Scope", "Where the value applies. A line value overrides the global value.")
            .Example("Demo: production.oee.target is 0.85 globally and 0.80 for line L1. Resolve for L1 returns 0.80.")
            .Build();

        yield return HelpTopicBuilder.For("/configuration/shifts", "Shifts and calendars", "Shift patterns in plant local time and calendar exceptions such as holidays.")
            .Operation("Create a shift", "Press New shift.", "Pick the plant, code, name, start and end time and work days.", "Save.")
            .Operation("Add a holiday", "Press New calendar, then Add an exception date with a reason.")
            .Field("Break minutes", "Unpaid time removed from the shift's available minutes.")
            .Example("Demo shifts for PUN1: A Morning 06:00-14:00, B Afternoon 14:00-22:00, C Night 22:00-06:00 (crosses midnight).")
            .Build();

        yield return HelpTopicBuilder.For("/organization", "Organization hierarchy", "Company, plant, factory, area, line, work center, workstation and machine, plus departments, warehouses and storage locations.")
            .Operation("Add a node", "Select the parent in the tree.", "Press New and fill code and name.", "Save.")
            .Operation("Edit or delete", "Select the node and press Edit or Delete. A node with children cannot be deleted.")
            .Field("Code", "Short unique code used in reports and on terminals.")
            .Example("Demo tree: DEMO company, PUN1 Pune Plant, F1 Assembly Building 1, FA Final Assembly, L1 Assembly Line 1, WC10 Station 10 - Torque, machine TRQ-0001.")
            .Build();

        yield return HelpTopicBuilder.For("/system/modules", "Modules and roadmap", "What is built today and what is planned.")
            .Operation("Check status", "Read the status column: Implemented, Partial or Planned.")
            .Example("Nothing is declared production-ready until the validation in documentation/Validation has been run on your site.")
            .Build();

        yield return HelpTopicBuilder.For("/system/licence", "Licence", "Shows what your licence covers: who it is for, until when, which modules are licensed and how many users, plants and machines are allowed. Licences are loaded in the Configuration Manager, not here.")
            .Operation("Check your licence", "Read the status at the top: Licensed, Licence ends soon, Grace period, Read only, Trial or Development mode.", "Check Valid until and the limits for users, plants and machines.", "Look at the module list: a module that is not licensed is shown as Not licensed and its screens and API calls are refused.")
            .Operation("Load a new or renewed licence", "Open the Configuration Manager on the server, choose Licence, and load the licence file you received from your supplier.", "The change applies within seconds in the API and the portal; no restart is needed.")
            .Field("Licensed", "Everything in the licence works.")
            .Field("Licence ends soon", "The end date is within 30 days. Everything works; ask for a renewal.")
            .Field("Grace period", "The licence has ended but everything still works for the grace days of your licence, with a warning.")
            .Field("Read only", "The licence has ended and the grace period is over. All data can be read, exported and reported, but cannot be changed. Nothing is deleted or hidden. Sign-in and loading a licence always work.")
            .Field("Trial", "No licence is loaded. Every module works for 60 days with limited size (25 users, 3 plants, 25 machines).")
            .Field("Installation id", "The identity of this installation. Send it to your supplier if the licence must be tied to this installation.")
            .Example("A message 'The module Quality management is not part of your licence' means the licence you hold does not include quality. Ask your supplier to add it.")
            .Build();
    }
}

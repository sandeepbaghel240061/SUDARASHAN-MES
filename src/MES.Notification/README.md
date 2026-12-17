# MES.Notification: Notifications

**Status: IN DEVELOPMENT (roadmap Phase 5). Not production-ready.**

In-app notifications per user and an e-mail outbox.

| Service | Responsibility |
|---|---|
| `INotificationService` | Notify every active user of a role (used by Andon escalation), list the signed-in user's notifications, unread count, mark read |
| `IEmailDispatcher` | Sends notifications flagged for e-mail through SMTP, up to three attempts, after the business transaction has been saved |

E-mail is off until `Notification:Smtp:Host` is set. Put the SMTP password in an environment variable
(`Notification__Smtp__Password`) or a secret store, never in `appsettings.json`.

Not yet: mobile push, SMS, Microsoft Teams / Slack webhooks, per-user notification preferences, notification
configuration screens (spec section 4, planned with Phase 9 integration configuration).

# MES.ShopSupport

Three shop floor support areas, ideas taken from the time and labor, label printing and issue management parts of
manufacturing operations systems; design, names and rules are our own.

- **Time and labor**: clock in/out on an order or an indirect activity (cleaning, training, waiting), clocking in again
  switches over, supervisor corrections keep the reason, approval by someone else, timesheet with direct and indirect time.
- **Label printing**: printers (raw TCP, ZPL or text), templates with `{{Field}}` placeholders filled from lots, serial
  numbers, locations and handling units, preview, print log. A printer without host only spools.
- **Issue management**: report, assign, comment, resolve, close (not by the resolver), reopen, due date by severity,
  escalation of overdue issues on request.

Not yet: shift calendars and overtime rules in time and labor, label designer, scheduled escalation, notification of owners.

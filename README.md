# 26. Subscription & Bill Reminder Service (.NET + React)

ASP.NET Core and React TypeScript clone for recurring subscriptions, renewal calendars, reminders, spending analytics, and timezone-correct scheduling.

## What is inside

- Minimal API for subscriptions, reminder preference calculation, UTC schedule projection, and analytics.
- React dashboard showing upcoming renewals, reminder channels, and monthly spend.
- Docs covering timezone-aware jobs, repeatable queues, notification preferences, and digest emails.

## Production architecture

- Store the user's IANA timezone and renewal dates as local calendar intent.
- Convert reminder fire times to UTC only when scheduling jobs.
- Use a worker queue for delayed and repeatable reminders.
- Keep notification preferences per user and channel.

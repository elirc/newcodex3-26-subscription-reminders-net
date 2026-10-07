# 26. Subscription & Bill Reminder Service (.NET + React)

ASP.NET Core minimal API and React TypeScript twin of the reminder service in [elirc/newcodex3-26-subscription-reminders](https://github.com/elirc/newcodex3-26-subscription-reminders): recurring subscriptions with a local renewal date and timezone, a renewal calendar, a computed reminder schedule in UTC, spend analytics, and a digest preview.

## What is actually inside

- **One server file.** [server/Program.cs](server/Program.cs) (73 lines): six endpoints, a reminder-time function using `TimeZoneInfo`, and the record types. Three seeded subscriptions for `u-ada`, all in `America/Los_Angeles`.
- **No packages.** [SubscriptionReminders.Api.csproj](server/SubscriptionReminders.Api.csproj) targets `net8.0` with only the Web SDK: no database, no queue, no email provider.
- **Reminders are computed, not scheduled.** `GET .../reminder-schedule` returns UTC run times labelled `"queued"`, but nothing is queued or sent. The digest endpoint returns a made-up job id.
- **One global preference record** (7 and 1 days before, 08:30 local) is applied to every user.
- **The React client is a static mock** with hard-coded subscriptions and labels; it never calls the API.

## Running it

Not run for this guide. With the .NET 8 SDK, `dotnet run --project server` should start the API. The client is a standalone Vite package whose `tsconfig.json` extends `../../../tsconfig.base.json` from the parent monorepo [elirc/newcodex3](https://github.com/elirc/newcodex3).

## Production direction (not implemented here)

- Store the user's IANA timezone and renewal dates as local calendar intent; convert to UTC only when scheduling.
- A worker queue for delayed and repeatable reminders, rebuilt when subscriptions or preferences change.
- Per-user, per-channel preferences, delivery logs, and retries.

[docs/upskill.md](docs/upskill.md) walks every endpoint with line references, lists verified defects, compares this twin with the TypeScript one, and gives exercises with Checks that run without `dotnet`.

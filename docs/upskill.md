# Subscription Reminders (.NET) Upskill Notes

This is the ASP.NET Core minimal API + React twin of the TypeScript `26-subscription-reminders` ([elirc/newcodex3-26-subscription-reminders](https://github.com/elirc/newcodex3-26-subscription-reminders)). The whole server is [Program.cs](../server/Program.cs) (73 lines). Read it top to bottom, then use this guide. Nothing was run with `dotnet`; framework-default behaviour is marked **(verify)**.

## What Is Actually Here

- Seed ([L6-L12](../server/Program.cs#L6-L12)): Netflix (2,299 cents monthly, renews 2026-07-12), Rent (245,000 monthly, 2026-08-01), Cloud Storage (9,999 yearly, 2026-09-15), all for `u-ada` in `America/Los_Angeles`; plus one `NotificationPreference` with email and push enabled, reminders 7 and 1 days before, local send time `08:30`.
- `NextRenewalOn` is a `DateOnly` ([L68](../server/Program.cs#L68)): a calendar date with no time or zone, which is the right type for renewal intent.
- `BillingCadence` has two values, `Monthly` and `Yearly` ([L73](../server/Program.cs#L73)).
- No queue, no persistence, no authentication.

## Endpoint Map

| Method + path | Lines | Behavior |
| --- | --- | --- |
| `GET /api/users/{userId}/subscriptions` | [L14-L15](../server/Program.cs#L14-L15) | The user's subscriptions ordered by renewal date |
| `POST /api/subscriptions` | [L17-L22](../server/Program.cs#L17-L22) | Adds `sub-{Count+1}` with whatever the body says; no validation |
| `GET /api/users/{userId}/calendar` | [L24-L29](../server/Program.cs#L24-L29) | Id, name, renewal date, amount per subscription |
| `GET /api/users/{userId}/reminder-schedule` | [L31-L36](../server/Program.cs#L31-L36) | One `ReminderJob` per subscription per `ReminderDaysBefore`, run time in UTC |
| `GET /api/users/{userId}/analytics` | [L38-L43](../server/Program.cs#L38-L43) | Monthly spend, `monthly * 12`, count |
| `POST /api/users/{userId}/digest` | [L45-L49](../server/Program.cs#L45-L49) | Subscriptions renewing on or before today + 14 days, plus a random "job" id |

## Trace: Computing A Reminder Time

`GET /api/users/u-ada/reminder-schedule` maps each subscription through `ToReminderJob(subscription, days, "08:30")` ([L53-L60](../server/Program.cs#L53-L60)):

1. Split `"08:30"` and `int.Parse` each part ([L55](../server/Program.cs#L55)).
2. Subtract the days **on the `DateOnly`** and attach the local time, producing a `DateTime` of kind `Unspecified` ([L56](../server/Program.cs#L56)). Subtracting calendar days before choosing a time is what keeps the reminder at 08:30 local across DST changes, the same idea the TS twin gets from Luxon.
3. Look up the zone with `FindZone` ([L62-L66](../server/Program.cs#L62-L66)), which falls back to `"Pacific Standard Time"` on any exception.
4. `TimeZoneInfo.ConvertTimeToUtc(local, zone)` ([L58](../server/Program.cs#L58)). For Netflix's 7-day reminder: 2026-07-05 08:30 PDT, i.e. 15:30Z. A local time that does not exist (inside a spring-forward gap) is expected to make `ConvertTimeToUtc` throw `ArgumentException` **(verify)**; with 08:30 that does not happen in US zones.
5. Wrap it as `ReminderJob(..., "queued")` ([L59](../server/Program.cs#L59)). The status is a string literal; nothing is queued.

## Compared With The TypeScript Twin

| Concern | TypeScript twin | This .NET twin |
| --- | --- | --- |
| Identity | `x-user-id` header | `userId` route value or body field |
| Cadences | Weekly, monthly, quarterly, yearly | Monthly, yearly |
| Renewal date type | ISO string validated late (after insert) | `DateOnly`, bound from JSON **(verify format)** |
| Time zones | Luxon + IANA ids; unknown ids are a 400 | `TimeZoneInfo`; unknown ids silently become Pacific |
| Send time | Hard-coded 09:00 | `LocalSendTime` from preferences (08:30) |
| Preferences | One row per user, editable | One hard-coded record, used for every user |
| Scheduling | `NotificationEvent` rows + BullMQ delayed jobs (worker never started) | Computed per request, labelled `"queued"` |
| Advancing renewals | `POST /:id/advance` with month clamping | None; seeded dates are already in the past |
| Delivery | Resend email; push marked sent without sending | None |
| Analytics | Annualize, round monthly per item, by category | Yearly `/ 12` with integer division; no categories |
| Digest | Hourly job that does nothing | Endpoint listing upcoming renewals with a fake job id |

## Findings Worth Discussing

1. **Unknown time zones silently become Pacific.** `FindZone` ([L62-L66](../server/Program.cs#L62-L66)) catches every exception and substitutes `"Pacific Standard Time"`. A subscription created with `"Europe/Lodnon"` gets reminders at Pacific times with no error. On .NET 6 and later both IANA and Windows ids are accepted on every OS when ICU is available **(verify)**, so the fallback id itself should resolve. Reject unknown ids with a 400 instead.
2. **Everyone gets Ada's preferences.** `preferences` is one record for `u-ada` ([L12](../server/Program.cs#L12)) and the schedule uses it for any `userId` ([L34](../server/Program.cs#L34)). `EmailEnabled` and `PushEnabled` are never read.
3. **Integer division loses cents.** `subscription.AmountCents / 12` on `int`s ([L41](../server/Program.cs#L41)) turns 9,999 into 833 (833.25), and `yearlySpendCents = monthly * 12` then reports 9,996 for a 9,999 subscription. For the seed, the API reports 248,132 a month while the client's floating-point version ([App.tsx L10](../client/src/App.tsx#L10)) computes 248,132.25. Verified by porting both.
4. **Dates never advance.** There is no renewal roll-forward, so all three seeded renewals (July to September 2026) stay in the past, the reminder schedule lists past run times, and the digest's `<= today + 14 days` filter ([L47](../server/Program.cs#L47)) includes every overdue subscription forever.
5. **No validation on create.** [L17-L22](../server/Program.cs#L17-L22) accepts negative amounts, empty names, any currency, and any `TimeZoneId`. Mixed currencies are then summed together in analytics.
6. **Fake work labelled as real.** `"queued"` ([L59](../server/Program.cs#L59)) and `emailJob = digest-<guid>` ([L48](../server/Program.cs#L48)) describe jobs that do not exist. A reviewer should ask for honest names (`"planned"`) until a queue exists.
7. **Unsafe shared list.** `subscriptions` is a `List<T>` written by concurrent requests, with ids from `Count + 1` ([L19](../server/Program.cs#L19)).
8. **Enum serialization.** Without a `JsonStringEnumConverter`, `BillingCadence` is expected to serialize as `0` / `1` **(verify)**, while the client uses `"Monthly"` / `"Yearly"` strings ([App.tsx L2-L4](../client/src/App.tsx#L2-L4)) and the TS twin uses upper-case names.

## Exercises

Each **Check** runs with `grep` or plain Node; no `dotnet` needed.

1. **Count endpoints.** **Check:** `grep -c "app.Map" server/Program.cs` prints `6`.

2. **Find the silent fallback.** **Check:** `grep -n "Pacific Standard Time" server/Program.cs` prints line 65. Write the replacement that returns a 400 for an unknown id.

3. **Reproduce Finding 3.** Port both totals:
   ```js
   import test from "node:test";
   import assert from "node:assert/strict";
   const subs = [[2299, "Monthly"], [245000, "Monthly"], [9999, "Yearly"]];
   const server = subs.reduce((s, [a, c]) => s + (c === "Yearly" ? Math.trunc(a / 12) : a), 0); // Program.cs L41 (int division)
   const client = subs.reduce((s, [a, c]) => s + (c === "Yearly" ? a / 12 : a), 0);             // App.tsx L10
   test("cents", () => { assert.equal(server, 248132); assert.equal(server * 12, 2977584); assert.equal(client, 248132.25); });
   ```
   **Check:** `node --test` reports `# pass 1`. Then write an annualize-first version (`Monthly` x 12, `Yearly` x 1, then divide once) and assert its annual total is `2977587`.

4. **DST-correct reminder times.** Goal: confirm that "subtract days, then attach time, then convert" is DST-safe.
   **Check:** using the `offsetMinutes` / `localToUtc` helpers from Exercise 6 of the [TS twin's guide](https://github.com/elirc/newcodex3-26-subscription-reminders/blob/main/docs/upskill.md), `localToUtc("2026-03-03", "08:30", "America/Los_Angeles")` is `2026-03-03T16:30:00.000Z` (PST) while `localToUtc("2026-03-10", "08:30", "America/Los_Angeles")` is `2026-03-10T15:30:00.000Z` (PDT): the UTC hour changes, the local hour does not.

5. **Per-user preferences.** Goal: replace the global record.
   **Check:** your design stores preferences in a dictionary keyed by `userId`, `reminder-schedule` looks them up (with explicit defaults when missing), and `EmailEnabled` / `PushEnabled` produce one job per enabled channel.

6. **Roll renewals forward.** Goal: add an advance step that handles month ends.
   **Check:** your function computes renewal *n* from an anchor date (`anchor.AddMonths(n)`, which clamps to the month's last day) rather than from the previous renewal, so a January 31 anchor yields February 28 and then March 31, not March 28.

## Interview Prompts Grounded In This Code

- Why is `DateOnly` plus a zone id the right model for "renews on the 12th"? What would storing a `DateTimeOffset` lose?
- What should happen when a user supplies an invalid time zone? Compare Finding 1 with the TS twin's 400.
- Why does integer division in money code need a test? Use Finding 3's numbers.
- How would you turn the computed `reminder-schedule` into real jobs, and what must happen when preferences change?

## Verification Notes

Refined on 2026-10-06. Line references were read from source. Finding 3 and Exercise 3 were checked by porting the server and client totals to JavaScript (`node --test`, passing); the DST numbers in Exercise 4 were computed with Node's `Intl` time-zone data. The Exercise 1 and 2 greps were run. `dotnet` was not run; **(verify)** items describe expected framework behaviour.

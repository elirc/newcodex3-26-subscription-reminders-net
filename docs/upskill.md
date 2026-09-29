# Subscription Reminder Upskill Notes

## Core patterns

- Store renewal intent as a local date in the user's timezone.
- Convert each reminder occurrence to UTC at scheduling time.
- Recompute jobs when the subscription, timezone, or preferences change.
- Support per-channel preferences and digest emails.
- Aggregate spend using normalized monthly equivalents.

## Production checklist

- Use IANA timezone IDs and test daylight saving transitions.
- Make scheduled jobs idempotent by subscription and reminder date.
- Add notification logs for delivery state.
- Respect quiet hours and opt-outs.
- Rebuild future reminders after preference changes.

## Interview prompts

- Why is `DateTime.UtcNow.AddDays(7)` not enough for reminders?
- How do daylight saving changes affect local send times?
- What belongs in a notification preference model?
- How would you retry failed digest emails?

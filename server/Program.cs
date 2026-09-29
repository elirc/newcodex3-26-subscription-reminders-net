var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var subscriptions = new List<Subscription>
{
    new("sub-1", "u-ada", "Netflix", 2299, "USD", new DateOnly(2026, 7, 12), BillingCadence.Monthly, "America/Los_Angeles"),
    new("sub-2", "u-ada", "Rent", 245000, "USD", new DateOnly(2026, 8, 1), BillingCadence.Monthly, "America/Los_Angeles"),
    new("sub-3", "u-ada", "Cloud Storage", 9999, "USD", new DateOnly(2026, 9, 15), BillingCadence.Yearly, "America/Los_Angeles")
};
var preferences = new NotificationPreference("u-ada", true, true, new[] { 7, 1 }, "08:30");

app.MapGet("/api/users/{userId}/subscriptions", (string userId) =>
    Results.Ok(subscriptions.Where(subscription => subscription.UserId == userId).OrderBy(subscription => subscription.NextRenewalOn)));

app.MapPost("/api/subscriptions", (CreateSubscriptionRequest request) =>
{
    var subscription = new Subscription($"sub-{subscriptions.Count + 1}", request.UserId, request.Name, request.AmountCents, request.Currency, request.NextRenewalOn, request.Cadence, request.TimeZoneId);
    subscriptions.Add(subscription);
    return Results.Created($"/api/subscriptions/{subscription.Id}", subscription);
});

app.MapGet("/api/users/{userId}/calendar", (string userId) =>
{
    var renewals = subscriptions.Where(subscription => subscription.UserId == userId)
        .Select(subscription => new RenewalCalendarItem(subscription.Id, subscription.Name, subscription.NextRenewalOn, subscription.AmountCents));
    return Results.Ok(renewals);
});

app.MapGet("/api/users/{userId}/reminder-schedule", (string userId) =>
{
    var schedule = subscriptions.Where(subscription => subscription.UserId == userId)
        .SelectMany(subscription => preferences.ReminderDaysBefore.Select(days => ToReminderJob(subscription, days, preferences.LocalSendTime)));
    return Results.Ok(schedule);
});

app.MapGet("/api/users/{userId}/analytics", (string userId) =>
{
    var owned = subscriptions.Where(subscription => subscription.UserId == userId).ToArray();
    var monthly = owned.Sum(subscription => subscription.Cadence == BillingCadence.Yearly ? subscription.AmountCents / 12 : subscription.AmountCents);
    return Results.Ok(new { monthlySpendCents = monthly, yearlySpendCents = monthly * 12, count = owned.Length });
});

app.MapPost("/api/users/{userId}/digest", (string userId) =>
{
    var upcoming = subscriptions.Where(subscription => subscription.UserId == userId && subscription.NextRenewalOn <= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14))).ToArray();
    return Results.Ok(new { userId, emailJob = $"digest-{Guid.NewGuid():N}", upcoming });
});

app.Run();

ReminderJob ToReminderJob(Subscription subscription, int daysBefore, string localSendTime)
{
    var parts = localSendTime.Split(':').Select(int.Parse).ToArray();
    var localDateTime = subscription.NextRenewalOn.AddDays(-daysBefore).ToDateTime(new TimeOnly(parts[0], parts[1]));
    var zone = FindZone(subscription.TimeZoneId);
    var utc = TimeZoneInfo.ConvertTimeToUtc(localDateTime, zone);
    return new ReminderJob(subscription.Id, daysBefore, new DateTimeOffset(utc, TimeSpan.Zero), "queued");
}

static TimeZoneInfo FindZone(string id)
{
    try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
    catch { return TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time"); }
}

record Subscription(string Id, string UserId, string Name, int AmountCents, string Currency, DateOnly NextRenewalOn, BillingCadence Cadence, string TimeZoneId);
record NotificationPreference(string UserId, bool EmailEnabled, bool PushEnabled, int[] ReminderDaysBefore, string LocalSendTime);
record RenewalCalendarItem(string Id, string Name, DateOnly RenewalOn, int AmountCents);
record ReminderJob(string SubscriptionId, int DaysBefore, DateTimeOffset RunAtUtc, string Status);
record CreateSubscriptionRequest(string UserId, string Name, int AmountCents, string Currency, DateOnly NextRenewalOn, BillingCadence Cadence, string TimeZoneId);
enum BillingCadence { Monthly, Yearly }

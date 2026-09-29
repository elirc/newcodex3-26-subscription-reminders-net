const subscriptions = [
  { name: "Netflix", amountCents: 2299, renewal: "Jul 12", cadence: "Monthly" },
  { name: "Rent", amountCents: 245000, renewal: "Aug 1", cadence: "Monthly" },
  { name: "Cloud Storage", amountCents: 9999, renewal: "Sep 15", cadence: "Yearly" }
];

const money = (cents: number) => new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(cents / 100);

export default function App() {
  const monthly = subscriptions.reduce((sum, item) => sum + (item.cadence === "Yearly" ? item.amountCents / 12 : item.amountCents), 0);

  return (
    <main>
      <header>
        <h1>Subscription Reminders</h1>
        <p>Timezone-correct renewals, notification preferences, and spend analytics.</p>
      </header>

      <section className="summary">
        <article><span>Monthly spend</span><strong>{money(monthly)}</strong></article>
        <article><span>Reminder time</span><strong>8:30 AM PT</strong></article>
        <article><span>Channels</span><strong>Email + push</strong></article>
      </section>

      <section className="list">
        {subscriptions.map((subscription) => (
          <article key={subscription.name}>
            <div>
              <strong>{subscription.name}</strong>
              <span>{subscription.cadence}</span>
            </div>
            <div>
              <strong>{subscription.renewal}</strong>
              <span>{money(subscription.amountCents)}</span>
            </div>
          </article>
        ))}
      </section>
    </main>
  );
}

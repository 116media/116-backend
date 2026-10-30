# Notifications and email: the redesign

You asked for a better system design here. This is the one place where I
would change the design, not just the language.

## What you have

```
NotificationEntity        in-app only, read/unread
OutboxEmailEntity         email only, status + retry
EmailDispatcher           per-recipient opt-in gate, by EnumEmailClass
OutboxEmailDispatcherJob  Quartz, polls and sends
EmailTemplateRenderer     template + tokens + locale
Resend / SMTP senders     two implementations
```

Solid. Transactional outbox is correct. Three real gaps:

| Gap | Consequence |
| --- | --- |
| **In-app and email are separate systems** | Adding push or SMS means a third parallel stack |
| **No preference centre** | Opt-in is one enum class, not per user per category per channel |
| **No bounce or complaint handling** | You keep mailing dead addresses. Sender reputation decays |

## The design I would build

One concept, many channels.

```
            ┌──────────────────────────────────┐
  domain    │  NotificationRequested (event)   │
  event ───▶│  userId, category, payload, key  │
            └───────────────┬──────────────────┘
                            │
                   ┌────────▼─────────┐
                   │  Preferences     │  per user x category x channel
                   │  + quiet hours   │  + suppression list
                   └────────┬─────────┘
                            │ fan out to allowed channels
        ┌───────────┬───────┴───────┬────────────┐
        ▼           ▼               ▼            ▼
    ┌───────┐  ┌─────────┐    ┌─────────┐  ┌─────────┐
    │ IN_APP│  │  EMAIL  │    │  PUSH   │  │   SMS   │
    └───┬───┘  └────┬────┘    └────┬────┘  └────┬────┘
        │           │              │            │
        └───────────┴──────┬───────┴────────────┘
                           ▼
                  ┌─────────────────┐
                  │  Delivery       │  one row per (notification, channel)
                  │  status, retry  │  idempotency_key unique
                  └────────┬────────┘
                           ▼
                  ┌─────────────────┐
                  │  Provider       │  Resend -> SES failover
                  │  + webhooks     │  bounce/complaint -> suppression
                  └─────────────────┘
```

## Core tables

| Table | Purpose |
| --- | --- |
| `notification` | Channel-agnostic. user, category, payload, created_at |
| `notification_delivery` | One row per channel attempt. status, attempts, provider_id, `idempotency_key UNIQUE` |
| `notification_preference` | user x category x channel -> on/off. Plus digest frequency |
| `suppression` | address or device, reason (bounce, complaint, unsubscribe), since |
| `template` | key + locale + version -> body. Versioned so old sends stay reproducible |

Your `OutboxEmailEntity` becomes `notification_delivery` filtered to EMAIL.
Your `NotificationEntity` becomes `notification` plus an IN_APP delivery row.

## Spring implementation

```java
public interface NotificationChannel {
    Channel channel();
    boolean supports(NotificationRequest request);
    DeliveryResult send(NotificationRequest request);
}
```

Spring injects every implementation as a list, so adding push is one class:

```java
@Service
@RequiredArgsConstructor
class NotificationDispatcher {

    private final List<NotificationChannel> channels;     // all implementations
    private final PreferenceService preferences;
    private final DeliveryRepository deliveries;

    @ApplicationModuleListener                             // outbox, see 08
    void on(NotificationRequested event) {
        for (NotificationChannel channel : channels) {
            if (!preferences.allows(event.userId(), event.category(), channel.channel())) continue;
            deliveries.enqueue(event, channel.channel());   // idempotency key = hash(event.key, channel)
        }
    }
}
```

The enqueue is idempotent on `idempotency_key`, so a replayed event never
double-sends. That is the one guarantee your current design does not have.

## What each piece buys you

| Feature | Why it matters |
| --- | --- |
| Idempotency key | Outbox replay and Quartz retries stop double-sending |
| Preference centre | Legally required in the EU, and it reduces unsubscribes |
| Suppression list | Protects deliverability. One hard bounce should stop all future sends to that address |
| Provider failover | Resend outage does not block password resets |
| Quiet hours + digest | Batches 20 "new comment" emails into one, the single biggest driver of unsubscribes |
| Versioned templates | A template edit does not rewrite what was already sent |
| Per-template funnel metrics | You can see which email bounces, not just that sending failed |

## Retry and scheduling

Replace your polling Quartz job with Spring Modulith's registry plus
Resilience4j retry. Keep Quartz only for genuinely scheduled work
(digests, cleanup), which is what it is good at.

```yaml
resilience4j.retry.instances.emailProvider:
  maxAttempts: 4
  waitDuration: 2s
  exponentialBackoffMultiplier: 3
  retryExceptions: [java.io.IOException, org.springframework.web.client.HttpServerErrorException]
```

After the final failure, mark the delivery `FAILED` and emit a metric. Do
not retry forever, which your current job can effectively do.

## Webhooks you must handle

| Provider event | Action |
| --- | --- |
| `bounce` (hard) | Add to suppression, stop all channels for that address |
| `bounce` (soft) | Retry with backoff, suppress after N |
| `complaint` (spam) | Suppress immediately, turn off that category for the user |
| `delivered` / `opened` | Update delivery row, feed the funnel metric |

This is the piece most teams skip, and it is why their email quietly stops
arriving after a year.

## Back-port note

None of this needs Java. You could build this exact design in your current
.NET codebase in a few weeks. If you only take one thing from these docs,
take this one.

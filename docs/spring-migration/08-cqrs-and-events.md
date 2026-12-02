# CQRS, decorators and events

## Your dispatcher

You hand-wrote `Dispatcher`, `ICommandHandler<,>`, `IQueryHandler<,>` and
four decorators (validation, logging, caching, account rate limit), wired
with Scrutor.

Spring has no MediatR in the box. Three options:

| Option | Verdict |
| --- | --- |
| **Port your dispatcher** (about 150 lines) | Recommended. You keep the shape your team knows |
| Call handlers directly as `@Service` beans | Simplest. You lose the decorator seam |
| Axon Framework | Full CQRS/ES. Far too heavy for this |

Ported dispatcher, generics resolved by Spring:

```java
public interface CommandHandler<C extends Command<R>, R> {
    R handle(C command);
}

@Service
public class Dispatcher {
    private final Map<Class<?>, CommandHandler> handlers;

    public Dispatcher(List<CommandHandler<?, ?>> all) {
        this.handlers = all.stream().collect(toMap(Dispatcher::commandTypeOf, identity()));
    }

    public <R> R send(Command<R> command) {
        return (R) handlers.get(command.getClass()).handle(command);
    }
}
```

Spring injects `List<CommandHandler<?,?>>` with every implementation found.
That is your assembly scanning, built in.

## Decorators become AOP

Scrutor `Decorate<T>` has no direct equivalent, but AOP is cleaner:

```java
@Aspect @Component @Order(1)
class ValidationAspect {
    @Around("execution(* com.one16..CommandHandler+.handle(..))")
    Object validate(ProceedingJoinPoint pjp) throws Throwable {
        validator.validate(pjp.getArgs()[0]);     // throws on failure
        return pjp.proceed();
    }
}
```

Mapping of your four:

| Decorator | Spring |
| --- | --- |
| `ValidationDecorator` | `@Aspect`, or `@Validated` on the handler |
| `LoggingDecorator` | `@Aspect`, or Micrometer `@Observed` |
| `CachingDecorator` + `ICacheableRequest` | `@Cacheable(cacheNames, key, condition)` |
| `AccountRateLimitDecorator` | `@RateLimiter` (Resilience4j) |

`@Cacheable` is worth a look: your `ICacheableRequest` with cache key, TTL
and tags maps onto cache names plus a key expression, and `@CacheEvict`
handles your tag invalidation.

## Domain events: the big win

Today you maintain:

```
DomainEventPublisher          DispatchDomainEventsInterceptor
DomainEventHandlerRegistry    ProcessedDomainEventStore
OutboxEventEntity             OutboxReplayJob
```

plus per-module copies in Mailer, Storage and Content. Several hundred lines
of infrastructure you own, test and debug.

Spring Modulith replaces all of it:

```java
// in the aggregate, Spring Data collects these on save
@DomainEvents
Collection<Object> events() { return domainEvents; }

// publish
events.publishEvent(new OtpIssued(userId, purpose));

// consume, in another module
@ApplicationModuleListener
void on(OtpIssued event) { mailer.sendOtp(event); }
```

`@ApplicationModuleListener` means: run after the publishing transaction
commits, in a new transaction, asynchronously. The event row is written to
`event_publication` **inside the original transaction**, and marked complete
only when the listener returns. Incomplete rows are republished on startup.

That is exactly the guarantee your outbox gives, maintained by someone else.

| Yours | Modulith |
| --- | --- |
| `OutboxEventEntity` | `event_publication` table |
| `ProcessedDomainEventStore` | `completion_date` column |
| `OutboxReplayJob` | `republish-outstanding-events-on-restart` |
| `DispatchDomainEventsInterceptor` | `@DomainEvents` |
| Idempotency by processed-event lookup | Same, built in |

## When to add a real broker

Modulith's registry is a database outbox, same as yours: single process,
single database. Move to Kafka or RabbitMQ only when you need:

- Fan-out to other services
- Replay of history
- Backpressure under load you cannot absorb in-process

Spring Modulith can externalise events to Kafka with one annotation when
that day comes:

```java
@Externalized("article-published::#{#this.articleId()}")
public record ArticlePublished(UUID articleId) {}
```

That upgrade path is the real ecosystem advantage. There is no comparable
story in .NET without buying into MassTransit or NServiceBus.

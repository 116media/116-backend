# Domain patterns you invented

Four patterns in this codebase have no Spring convention. They are yours,
and the migration has to decide what happens to each.

## 1. Behaviour partial classes (58 files)

You split entity behaviour out of the entity file:

```
Entities/ArticleEntity.cs                 state and factory
Behaviors/ArticleEntity.Publication.cs    transitions
Behaviors/ArticleEntity.Reading.cs        queries
```

**Java has no `partial`.** Your options:

| Option | Trade-off |
| --- | --- |
| One big entity class | Honest, but `ArticleEntity` becomes 800 lines |
| Default methods on interfaces (`ArticlePublication`) | Keeps the split. Slightly unusual Java |
| Domain services beside the entity | Most idiomatic Java. Loses the "behaviour lives on the aggregate" property |

Recommendation: interfaces with default methods. It is the closest thing to
`partial` and keeps your file layout intact.

## 2. State machines (4 files)

`ContentPublicationState` holds one transition table that every entity
consults, so no handler carries its own copy.

```csharp
[EnumContentStatus.Draft] = [PendingPayment, PendingReview],
[EnumContentStatus.PendingReview] = [Approved, Rejected],
```

This ports **unchanged and better** to Java, because enums can carry
behaviour:

```java
public enum ContentStatus {
    DRAFT        { public Set<ContentStatus> allowed() { return EnumSet.of(PENDING_PAYMENT, PENDING_REVIEW); } },
    PENDING_REVIEW { public Set<ContentStatus> allowed() { return EnumSet.of(APPROVED, REJECTED); } },
    ARCHIVED     { public Set<ContentStatus> allowed() { return EnumSet.of(PENDING_REVIEW); } };

    public abstract Set<ContentStatus> allowed();
    public boolean canMoveTo(ContentStatus target) { return allowed().contains(target); }
}
```

Java enums are full classes. This is strictly nicer than the C# dictionary,
and it makes an illegal transition a compile-time-visible concept.

If the machine ever grows guards and side effects, Spring Statemachine
exists, but it is heavy. Do not reach for it yet.

## 3. Rule codes (`storage.file.file-name-required`)

Stable string identifiers for domain rules, carried on exceptions and
resolved to localised messages.

Ports directly. The codes become `MessageSource` keys:

```properties
# messages_en.properties
storage.file.file-name-required=A file name is required.
```

```java
throw new StorageRuleException(StorageRuleCodes.FILE_NAME_REQUIRED);
```

Resolved in `@RestControllerAdvice` using the request `Locale` (`07`). Your
code-to-message indirection is exactly how Spring expects i18n to work, so
this pattern gets *easier*, not harder.

## 4. MetaField: 298 files of route metadata

One static class per endpoint holding name, summary and a markdown
description, verified by a unit test that every route has one.

```csharp
public static readonly RouteMetadata GetNewsletterSubscribers = new(
    "AdminGetNewsletterSubscribers",
    "List newsletter subscribers with status filter and pagination",
    """ ...long markdown... """);
```

**This is the single largest mechanical chunk of the migration after the
handlers.** 298 files, roughly one per endpoint.

In Spring, OpenAPI metadata lives on the controller method:

```java
@Operation(
    operationId = "AdminGetNewsletterSubscribers",
    summary = "List newsletter subscribers with status filter and pagination",
    description = """
        Returns the paginated list of newsletter subscribers, newest first.
        ...
        """)
@GetMapping
ResponseEntity<Page<SubscriberDto>> list(...) { }
```

| | Yours | springdoc |
| --- | --- | --- |
| Location | Separate file per route | Annotation on the method |
| Enforcement | A unit test asserts every route has one | None out of the box. Write an ArchUnit rule |
| Reuse | Referenced by endpoint and tests | Annotation only |

Two honest options:

1. **Inline it as `@Operation`.** Idiomatic, 298 files deleted, metadata
   sits next to the route. Lose the "one file per route" discipline.
2. **Keep the pattern.** A `RouteMetadata` record per endpoint, referenced
   from the annotation via constants. Keeps your enforcement test.

Option 1 unless the team feels strongly. The enforcement test is replaceable
with an ArchUnit rule that every `@RequestMapping` method carries
`@Operation`.

## 5. Seeders and hosted services

| Yours | Spring |
| --- | --- |
| `DataSeedingHostedService` | `ApplicationRunner` or `CommandLineRunner` |
| `DevelopmentMigrationHostedService` | Flyway runs automatically at startup |
| `VisitorRoleSeeder`, `SuperAdminSeeder` | Flyway `V__seed_roles.sql`, or an `ApplicationRunner` guarded by profile |

Prefer Flyway SQL for reference data (roles, permissions, content types). It
is versioned, reviewable and runs exactly once. Keep `ApplicationRunner`
only for seeding that needs application logic.

```java
@Bean
@Profile("!prod")
ApplicationRunner seedDevData(UserRepository users) {
    return args -> { /* dev-only */ };
}
```

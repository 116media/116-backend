# Modularity

Your strongest existing asset, and the one place Spring genuinely beats it.

## What you do today

Physical separation. Each module is 3 or 4 `.csproj` files, and
`NetArchTest` rules fail the build if a module reaches into another's
internals. Cross-module calls go through `*.Contracts`.

That works. The cost is 21 projects and a solution file.

## Spring Modulith

Same guarantees, from **package structure**, with no extra projects.

```
com.one16
├── content          <- module root. Public API lives here
│   ├── ContentFacade.java        (public)
│   └── internal                  <- Modulith forbids outside access
│       ├── ArticleEntity.java
│       └── ArticleRepository.java
├── identity
├── mailer
└── storage
```

Rules are verified by a test, the ArchUnit equivalent of your arch suite:

```java
@Test
void modulesRespectTheirBoundaries() {
    ApplicationModules.of(Application.class).verify();
}
```

| Your rule | Modulith |
| --- | --- |
| `NoModuleDependsOnAnotherModulesInternals` | Built in. `internal` packages are private by default |
| `ApplicationReachesOtherModulesThroughContractsOnly` | Declare `@ApplicationModule(allowedDependencies = "identity")` |
| `ContractsReferenceNoModule` | Named interfaces in the module root |
| `DomainDependsOnNoOtherLayer` | Still ArchUnit, Modulith does not cover layers |

## The real win: the event publication registry

You hand-built this:

- `OutboxEventEntity`
- `ProcessedDomainEventEntity` + `ProcessedDomainEventStore`
- `DispatchDomainEventsInterceptor`
- `OutboxReplayJob`
- Per-module variants in Mailer, Storage, Content

Modulith gives you all of it with one annotation and one dependency.

```java
// publisher, inside the transaction
events.publishEvent(new ArticlePublished(article.id()));

// consumer, in another module
@ApplicationModuleListener                 // = @Async + @Transactional(REQUIRES_NEW) + @TransactionalEventListener
void on(ArticlePublished event) { ... }
```

Spring Modulith writes every published event to an `event_publication`
table **in the same transaction**, marks it completed when the listener
succeeds, and republishes incomplete ones on restart. That is your outbox,
your processed-event store and your replay job, deleted.

```yaml
spring.modulith.republish-outstanding-events-on-restart: true
```

Add `spring-modulith-starter-jpa` and it is done.

## Documentation for free

```java
new Documenter(ApplicationModules.of(Application.class))
    .writeDocumentation();   // C4 diagrams + module canvas, as AsciiDoc
```

## Honest downside

Package-private enforcement is weaker than separate assemblies. A determined
developer can move a class to the module root and the rule passes. Your
`.csproj` separation is physically stronger. Modulith is less ceremony for
slightly less rigour.

## Verdict

| | .NET today | Spring Modulith |
| --- | --- | --- |
| Boundary enforcement | Stronger (compile-time, per assembly) | Slightly weaker (package + test) |
| Ceremony | 21 projects | 1 project, packages |
| Outbox | ~600 lines you maintain | Free, maintained upstream |
| Module docs | None | Generated C4 diagrams |

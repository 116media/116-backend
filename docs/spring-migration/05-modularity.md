# Modularity, concretely

Your strongest existing asset, and the one place Spring genuinely beats it.

## What you do today

Physical separation. Each module is 3 or 4 `.csproj` files, and `NetArchTest`
rules fail the build if a module reaches into another's internals.
Cross-module calls go through `*.Contracts`.

That works. The cost is 21 projects and a solution file.

## The question

Keep Clean Architecture and Vertical Slice, or not?

**Keep both. Drop one thing: the layer-per-project split.** Java gives you
package-private by default, which C# only gets per assembly, so you no longer
need a separate project to enforce a layer.

## The structural decision

| Option | Module boundary | Layer boundary | Verdict |
| --- | --- | --- | --- |
| A. Gradle subproject per layer per module (21 subprojects, mirrors .NET today) | Compile time | Compile time | Over-built. 21 subprojects, slow builds, un-idiomatic |
| B. One Gradle project, everything in packages | Test only | Test only | Too loose for 138k lines |
| **C. Gradle subproject per business module, layers as packages** | **Compile time** | **Package + ArchUnit** | **This one** |

C puts compile-time enforcement where coupling actually hurts (module to
module) and cheap enforcement where violations are rare and obvious (layer to
layer). You keep 6 subprojects instead of 21.

```kotlin
// settings.gradle.kts
include(":shared", ":identity", ":storage", ":mailer", ":content", ":host")
```

```kotlin
// content/build.gradle.kts
dependencies {
    implementation(project(":shared"))
    implementation(project(":identity-contracts"))   // contracts only, never :identity
    implementation(project(":storage-contracts"))
    implementation(project(":mailer-contracts"))
}
```

A `content` class that imports `com.one16.identity.internal.*` now fails to
compile, exactly as it does today.

## Package convention, module-wide

```
com.one16.content
├── ContentModule.java            @ApplicationModule, the module's declaration
├── contract/                     PUBLIC. What other modules may call
├── events/                       PUBLIC. What other modules may listen to
└── internal/                     PRIVATE. Modulith forbids outside access
    ├── domain/
    ├── application/              slices, each with its own REST controller
    └── infrastructure/
```

`contract` and `events` replace your `*.Contracts` project. Everything under
`internal` is invisible to other modules, enforced by Modulith, not convention.

### Why `contract/`, not `api/`

Two different things get called "API" and they must not share a name:

| Means | Lives in | Audience |
| --- | --- | --- |
| The REST surface, `/api/v1/{public,admin}/...` | the slice, beside its handler | browsers, apps |
| The module-to-module contract, today `*.Contracts` | `contract/` | other modules, in process |

Modulith's own convention is that the module **root package** is the public
API and everything else sits under `internal`. That works, but a team coming
from `Identity.Contracts` reads `contract/` instantly, and it leaves the word
"api" to mean the thing your three clients call. Use `contract/`.

### Where the REST controllers go

Beside their use case, exactly where they are today. All 298 of your endpoints
live in `*.Application` inside the slice folder, not in a web project:

```
Content.Application/Editorial/UseCases/Public/Queries/GetArticleBySlug/
├── PublicGetArticleBySlugQuery.cs
├── PublicGetArticleBySlugHandler.cs
├── PublicGetArticleBySlugMetaField.cs
└── V1/PublicGetArticleBySlugEndpointV1.cs
```

Keep that. The Spring equivalent:

```
internal/application/editorial/getarticlebyslug/
├── PublicGetArticleBySlug.java              the query
├── PublicGetArticleBySlugHandler.java
└── v1/PublicGetArticleBySlugController.java
```

### The scope folder: `admin/` and `client/`

You split use cases by scope today (`UseCases/Admin/`, `UseCases/Public/`).
Keep that level. One constraint decides the name:

**`public` is a reserved word in Java.** A package cannot be called that.
`pub` is terse, `publicapi` is ugly, and `open` is a restricted keyword in
module declarations, so avoid it too. `client` is free, reads well, and is
symmetric with `admin`.

```
internal/application/editorial/
├── admin/
│   └── publisharticle/
│       ├── AdminPublishArticle.java
│       ├── AdminPublishArticleHandler.java
│       └── v1/AdminPublishArticleController.java
└── client/
    └── getarticlebyslug/
        ├── PublicGetArticleBySlug.java
        ├── PublicGetArticleBySlugHandler.java
        └── v1/PublicGetArticleBySlugController.java
```

**Keep the `Public` prefix on type names even inside `client/`.** One mismatch
is unavoidable, so put it in the cheapest place. The type name is what appears
in the URL, the OpenAPI `operationId`, the route metadata and the logs, and
those four must agree with each other and with the three client apps. The
package name is only organisation, seen by whoever has the folder open.

| | Name | Why |
| --- | --- | --- |
| URL segment | `public` | Frozen. Three clients depend on it, see `18` |
| Type prefix | `Public` | Must match the URL, the operationId and the logs |
| Package | `client` | `public` is illegal in Java. Nothing else depends on it |

So: one thing to remember, `client/` holds the `Public*` types. Everything a
machine reads stays consistent.

The URL scope itself lives on the mapping, not the package:

```java
@RestController
@RequestMapping("/api/admin/articles")     // versioning is separate, see 07
class AdminPublishArticleController { }
```

Your existing rules map across one for one:

| Your rule | Modulith |
| --- | --- |
| `NoModuleDependsOnAnotherModulesInternals` | Built in. `internal` packages are private by default |
| `ApplicationReachesOtherModulesThroughContractsOnly` | `@ApplicationModule(allowedDependencies = "identity")` |
| `ContractsReferenceNoModule` | Named interfaces in `contract/`, which may not import `internal` |
| `DomainDependsOnNoOtherLayer` | Still ArchUnit. Modulith does not cover layers |

## Content, the big one

Six subdomains, 87,919 hand-written lines. Vertical slices stay.

```
content/src/main/java/com/one16/content/
├── ContentModule.java
├── contract/
│   ├── ContentLookup.java                    called by identity, mailer
│   └── dto/ArticleSummary.java
├── events/
│   ├── ArticlePublished.java
│   ├── CommentReplyAdded.java
│   └── ArticleRetitled.java
└── internal/
    ├── domain/                               no Spring, no JPA, no web
    │   ├── article/
    │   │   ├── Article.java                  aggregate root
    │   │   ├── ArticleStatus.java            enum carrying its own transitions
    │   │   └── Slug.java                     value object
    │   ├── lyrics/
    │   ├── order/
    │   └── shared/
    │       ├── ContentPublicationState.java  the one transition table
    │       └── ContentRuleCodes.java
    ├── application/
    │   ├── editorial/                        <- vertical slice, one per subdomain
    │   │   ├── admin/
    │   │   │   └── publisharticle/           <- one folder per use case
    │   │   │       ├── AdminPublishArticle.java        the command
    │   │   │       ├── AdminPublishArticleHandler.java
    │   │   │       ├── AdminPublishArticleValidator.java
    │   │   │       ├── AdminPublishArticleResult.java
    │   │   │       └── v1/AdminPublishArticleController.java
    │   │   ├── client/                       <- 'public' is reserved in Java
    │   │   │   └── getarticlebyslug/
    │   │   └── port/                         <- what the slice needs from outside
    │   │       ├── ArticleRepository.java
    │   │       └── YoutubeThumbnails.java
    │   ├── catalog/
    │   ├── commerce/
    │   ├── interactions/
    │   ├── lookup/
    │   └── shared/
    │       ├── ContentI18n.java
    │       └── spec/ArticleSpecifications.java
    └── infrastructure/
        ├── persistence/
        │   ├── ArticleJpaEntity.java         if you separate domain from table
        │   ├── JpaArticleRepository.java     implements the port
        │   └── SearchDocument.java
        ├── search/ArticleSearchProjector.java
        └── job/SearchProjectionReconcileJob.java
```

The slice folder is your `UseCases/Admin/Commands/PublishArticle/` with one
fewer level. `Admin` and `Public` stay in the type name, as they do today.

## The other three

```
identity/.../identity/                 mailer/.../mailer/
├── contract/                          ├── contract/
│   ├── UserLookup.java                │   ├── EmailDispatcher.java
│   └── dto/UserProfile.java           │   └── NotificationService.java
├── events/OtpIssued.java              ├── events/
└── internal/                          └── internal/
    ├── domain/                            ├── domain/
    │   ├── user/User.java                 │   ├── newsletter/Subscriber.java
    │   ├── role/Role.java                 │   ├── notification/Notification.java
    │   └── session/Session.java           │   └── outbox/OutboxEmail.java
    ├── application/                       ├── application/
    │   ├── auth/client/login/             │   ├── newsletter/client/subscribe/
    │   │   └── v1/...Controller.java      │   │   └── v1/...Controller.java
    │   ├── auth/client/verifyotp/         │   ├── notification/client/markread/
    │   ├── user/admin/updateprofile/      │   └── port/EmailSender.java
    │   ├── role/admin/assignpermission/   └── infrastructure/
    │   ├── session/admin/revoke/              ├── persistence/
    │   └── port/                              └── provider/
    │       ├── UserRepository.java                └── ResendEmailSender.java
    │       └── SocialTokenVerifier.java
    └── infrastructure/
        ├── persistence/
        └── adapter/GoogleTokenVerifier.java

storage/.../storage/                   shared/.../shared/     (no module boundary)
├── contract/FileService.java          ├── domain/
├── events/FileSoftDeleted.java        │   ├── AggregateRoot.java
└── internal/                          │   ├── DomainEvent.java
    ├── domain/file/File.java          │   └── Specification.java
    ├── application/                   ├── application/
    │   ├── uploadfile/v1/             │   ├── Command.java  Query.java
    │   └── port/                      │   ├── Dispatcher.java
    │       ├── CloudStorageClient.java│   └── Paged.java
    │       └── ImageColors.java       └── web/        <- plumbing, not controllers
    └── infrastructure/                    ├── ProblemDetailsAdvice.java
        └── cloudinary/                    └── ApiVersioning.java
```

Note the one surviving `web/`: it sits in `shared` and holds framework
plumbing, the problem-details advice and the versioning config. No module has
a `web/` package, because every controller lives with its use case.

## Clean Architecture: what survives, what Spring deletes

| Your piece | In Spring |
| --- | --- |
| Domain project, no framework imports | Same, as `internal.domain`. ArchUnit enforces it |
| Application does not reference Infrastructure | Same. Ports live in `application/port`, adapters in `infrastructure` |
| `IArticleRepository` + `ArticleRepository` | **One interface.** See below |
| `IContentUnitOfWork` + `CommitAsync` | **Deleted.** `@Transactional` |
| `*.Contracts` project | `contract/` + `events/` packages |
| Dispatcher + 4 decorators | Dispatcher stays, decorators become `@Aspect` |
| 21 arch rules | ArchUnit, plus Modulith `verify()` |

### The repository trick that keeps Clean Architecture free

Strict Clean says the application layer must not import Spring Data. Writing
an adapter per repository to satisfy that costs 30+ classes of delegation.
You do not have to. A Spring Data interface can extend your port:

```java
// internal/application/editorial/port/ArticleRepository.java
public interface ArticleRepository {                    // no Spring types
    Optional<Article> findBySlug(Slug slug);
    boolean existsBySlug(Slug slug);
}
```

```java
// internal/infrastructure/persistence/JpaArticleRepository.java
interface JpaArticleRepository                          // package-private
        extends ArticleRepository, JpaRepository<Article, UUID> {
    // Spring Data derives findBySlug and existsBySlug from the names.
    // Zero implementation code.
}
```

The handler injects `ArticleRepository` and never sees Spring Data. The
adapter is an interface with no body. You get the Clean boundary **and** the
code deletion.

### Transactions replace the Unit of Work

```java
@Service
@RequiredArgsConstructor
class AdminPublishArticleHandler implements CommandHandler<AdminPublishArticle, Result> {

    private final ArticleRepository articles;
    private final ContentI18n i18n;

    @Transactional                                      // this is the unit of work
    public Result handle(AdminPublishArticle command) {
        Article article = articles.findById(command.id()).orElseThrow(i18n.article()::notFound);
        if (!article.publish()) throw i18n.article().alreadyPublished();
        return Result.of(article);                      // commit on return, rollback on throw
    }
}
```

No `CommitAsync`, no `IUnitOfWork` parameter, no ordering rule about where it
sits in the constructor. That whole convention disappears.

## The real win: the event publication registry

Separate from structure, and the reason Modulith is worth adopting at all.

You hand-maintain `OutboxEventEntity`, `ProcessedDomainEventEntity`,
`ProcessedDomainEventStore`, `DispatchDomainEventsInterceptor` and
`OutboxReplayJob`, plus per-module copies in Mailer, Storage and Content.
Roughly 600 lines you own, test and debug.

```java
// publisher, inside the transaction
events.publishEvent(new ArticlePublished(article.id()));

// consumer, in another module
@ApplicationModuleListener                 // = @Async + @Transactional(REQUIRES_NEW)
void on(ArticlePublished event) { ... }    //   + @TransactionalEventListener
```

Modulith writes every published event to an `event_publication` table **in
the publishing transaction**, marks it complete when the listener returns,
and republishes incomplete rows on restart.

```yaml
spring.modulith.republish-outstanding-events-on-restart: true
```

| Yours | Modulith |
| --- | --- |
| `OutboxEventEntity` | `event_publication` table |
| `ProcessedDomainEventStore` | `completion_date` column |
| `OutboxReplayJob` | the config flag above |
| `DispatchDomainEventsInterceptor` | `@DomainEvents` on the aggregate |

Add `spring-modulith-starter-jpa` and delete the rest. Doc `08` covers the
upgrade path to Kafka when you outgrow a database outbox.

## Documentation for free

```java
new Documenter(ApplicationModules.of(Application.class))
    .writeDocumentation();   // C4 diagrams + module canvas, as AsciiDoc
```

Generated from the real package graph, so it cannot drift from the code. You
have no equivalent today.

## Vertical slice: keep it

It is the strongest thing in your codebase and Spring does nothing to
discourage it. One folder per use case, everything the use case needs inside
it, nothing shared until two slices genuinely need the same thing.

The one adjustment: an endpoint per slice means ~299 controller classes. That
is fine and is what vertical slice implies. Do not merge them into fat
controllers to "reduce files".

## SOLID, concretely in Spring

| Principle | How the structure above delivers it |
| --- | --- |
| **S**ingle responsibility | One folder, one use case, one handler. The slice is the unit |
| **O**pen/closed | `List<NotificationChannel>` injected: add a channel by adding a class, change nothing else |
| **L**iskov | Ports are small and behavioural (`EmailSender.send`), not leaky CRUD |
| **I**nterface segregation | `ArticleRepository` declares only the 4 methods editorial needs, not 30 inherited from `JpaRepository` |
| **D**ependency inversion | Ports in `application`, adapters in `infrastructure`. Spring wires them, nothing imports downward |

The ISP point is worth stressing: if the application depended on
`JpaRepository<Article, UUID>` directly it would inherit 30 methods it does
not want. The port keeps the surface honest, which is why the trick above
matters beyond purity.

## DRY, and where it turns into coupling

| Share | Do not share |
| --- | --- |
| `shared/domain` primitives: `AggregateRoot`, `DomainEvent`, `Specification` | Entities between modules. Pass ids and DTOs |
| `shared/application`: `Command`, `Query`, `Dispatcher`, `Paged` | A "common service" that grows a method per caller |
| `shared/web`: problem details, versioning, auth plumbing | DTOs between modules. Each module owns its own shape |
| Error codes and message keys per module | One global `Constants` class |

Your current `BuildingBlocks.*` split is already right. Carry it as `shared`
and resist adding business code to it. The rule that works: **shared code may
not know any module's name.** ArchUnit can enforce exactly that.

## Enforcement, all three layers

```java
@AnalyzeClasses(packages = "com.one16")
class ArchitectureTest {

    @ArchTest static final ArchRule modulesRespectBoundaries =
        ApplicationModules.of(Application.class).verify();          // module boundaries

    @ArchTest static final ArchRule domainIsFrameworkFree =
        noClasses().that().resideInAPackage("..internal.domain..")
            .should().dependOnClassesThat()
            .resideInAnyPackage("..infrastructure..", "jakarta.persistence..",
                                "org.springframework..");           // layers

    @ArchTest static final ArchRule sharedKnowsNoModule =
        noClasses().that().resideInAPackage("com.one16.shared..")
            .should().dependOnClassesThat()
            .resideInAnyPackage("com.one16.content..", "com.one16.identity..",
                                "com.one16.mailer..", "com.one16.storage..");  // DRY rule
}
```

Plus the Gradle graph, which fails at compile time before any test runs.

## Why this is better than what you have

| | .NET today | Spring, option C |
| --- | --- | --- |
| Projects | 21 | 6 |
| Module boundary | Assembly reference | Gradle + Modulith |
| Layer boundary | Assembly reference | Package-private + ArchUnit |
| Repository per aggregate | 2 types | 2 interfaces, 0 implementations |
| Unit of work | Interface, registration, ctor ordering rule | `@Transactional` |
| Cross-module events | ~600 lines of outbox you maintain | `@ApplicationModuleListener`, maintained upstream |
| Module docs | None | Generated C4 diagrams, from the real graph |

## The one honest regression

Package-private is weaker than an assembly boundary. A determined developer
can move a class out of `internal` and the compiler will not stop them;
only `ApplicationModules.verify()` will, and only if someone runs it.

Mitigation: make that test part of the build, not a suite someone can skip.
In exchange you delete 15 project files and the ceremony that comes with them.

# Spring in 30 minutes, for a .NET developer

## The mental shift

| .NET instinct | Spring reality |
| --- | --- |
| Wire everything explicitly in `Program.cs` | Starters auto-configure. You delete config, not add it |
| Default lifetime is Transient/Scoped | Default is **singleton**. Stateless beans only |
| Interfaces everywhere for DI | Spring injects classes fine. Interfaces when you need a seam |
| `async`/`await` on everything | Plain blocking code + **virtual threads**. See `10` |
| `.csproj` + NuGet | `build.gradle.kts` + Maven Central |

## The 6 annotations that are 90% of Spring

```java
@SpringBootApplication   // entry point, enables auto-config + component scan
@RestController          // a Carter module
@Service                 // an application service / handler
@Repository              // a repository
@Component               // anything else that should be a bean
@Configuration + @Bean   // explicit wiring when convention is not enough
```

## Dependency injection

Constructor injection, no attributes needed. With Lombok:

```java
@Service
@RequiredArgsConstructor                 // generates the constructor
public class PublishArticleHandler {
    private final ArticleRepository articles;   // injected by type
    private final ApplicationEventPublisher events;
}
```

That is your `AdminActivateCategoryHandler(ICategoryRepository, ...)` exactly.

## A full endpoint, end to end

```java
@RestController
@RequestMapping("/api/v1/admin/articles")
@RequiredArgsConstructor
class AdminPublishArticleController {

    private final AdminPublishArticleHandler handler;

    @PostMapping("/{id}/publish")
    @PreAuthorize("hasRole('ADMIN')")
    ResponseEntity<ArticleDto> publish(@PathVariable UUID id) {
        return ResponseEntity.ok(handler.handle(new PublishArticle(id)));
    }
}
```

## Configuration

`application.yml` replaces your env plumbing:

```yaml
spring:
  datasource:
    url: jdbc:postgresql://localhost:5432/116_db
  jpa:
    hibernate.ddl-auto: validate        # never 'update' in production
  threads:
    virtual.enabled: true               # see 10
  flyway:
    enabled: true
```

Bound to a typed class, the equivalent of your `AppEnvironment`:

```java
@ConfigurationProperties(prefix = "jwt")
public record JwtProperties(String secret, String issuer, Duration accessTtl) {}
```

Validated at boot with `@Validated` plus Jakarta constraints, which is exactly
the `ValidateAtBoot` rule you already follow.

## Project layout

```
build.gradle.kts
settings.gradle.kts
src/main/java/com/one16/...
src/main/resources/
    application.yml
    db/migration/V1__init.sql          # Flyway
    messages_en.properties             # i18n
src/test/java/com/one16/...
```

## Build

Gradle, not Maven. Kotlin DSL.

```bash
./gradlew bootRun          # dotnet run
./gradlew test             # dotnet test
./gradlew build            # dotnet build + test + package
./gradlew bootJar          # produces one runnable jar
```

## The five things that will surprise you

1. **Singletons by default.** A field on a `@Service` is shared across all requests.
2. **Lazy loading throws.** Touching an unloaded JPA relation outside a transaction throws `LazyInitializationException`. See `06`.
3. **Checked exceptions.** Java makes you declare or catch some exceptions. Spring mostly wraps them away.
4. **No `record` niceties you expect.** Java records are shallower than C# records. No `with` expressions.
5. **Startup is slower.** 2 to 6 seconds vs under 1 for your API. GraalVM native fixes it, at a cost. See `10`.

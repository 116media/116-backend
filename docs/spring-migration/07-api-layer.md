# API layer

299 endpoints to move. The shapes line up well.

## Carter to Spring MVC

```csharp
// today
public class AdminPublishArticleEndpointV1 : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app) =>
        app.MapPost("/api/v1/admin/articles/{id}/publish", HandleAsync)
           .RequireAuthorization(UserRolePolicies.AdminOnly)
           .WithRateLimiting(RateLimitPolicies.ContentBrowsing);
}
```

```java
// Spring
@RestController
@RequestMapping("/api/admin/articles")
@RequiredArgsConstructor
class AdminPublishArticleController {

    private final Dispatcher dispatcher;

    @PostMapping(path = "/{id}/publish", version = "1")      // Framework 7 versioning
    @PreAuthorize("hasRole('ADMIN')")
    @RateLimiter(name = "contentBrowsing")                    // Resilience4j
    ResponseEntity<PublishArticleResult> publish(@PathVariable UUID id) {
        return ResponseEntity.ok(dispatcher.send(new AdminPublishArticleCommand(id)));
    }
}
```

## Versioning is now native

Spring Framework 7 added API versioning, so you drop `Asp.Versioning`:

```java
@Configuration
class ApiVersionConfig implements WebMvcConfigurer {
    @Override public void configureApiVersioning(ApiVersionConfigurer v) {
        v.usePathSegment(2)                 // /api/v1/...
         .addSupportedVersions("1", "2")
         .setVersionRequired(true);
    }
}
```

Header-based versioning (`X-Api-Version: 1`), which you also support, is
`v.useRequestHeader("X-Api-Version")`. Both can run together.

## Validation

FluentValidation becomes Jakarta Bean Validation. 170 validators to port.

```csharp
RuleFor(x => x.Limit).InclusiveBetween(1, 50);
```

```java
public record PublicGetPopularVideosQuery(
    @Min(1) @Max(50) int limit,
    @NotBlank String slug) {}
```

Rules that do not fit annotations become a `ConstraintValidator`, which is
your `AbstractValidator` with a different base class:

```java
public class SlugValidator implements ConstraintValidator<ValidSlug, String> {
    public boolean isValid(String value, ConstraintValidatorContext ctx) { ... }
}
```

Trigger with `@Valid` on the parameter. Failures become a 400 automatically.

## Errors: ProblemDetails is built in

Your `ExceptionHandler` plus strategies becomes `@RestControllerAdvice`:

```java
@RestControllerAdvice
class AppExceptionHandler {

    @ExceptionHandler(GoneException.class)
    ProblemDetail gone(GoneException ex, Locale locale) {
        var pd = ProblemDetail.forStatus(HttpStatus.GONE);
        pd.setDetail(messages.getMessage("entity.gone", new Object[]{ex.entityName()}, locale));
        return pd;
    }
}
```

`ProblemDetail` is RFC 9457, same as yours. `Locale` is resolved from
`Accept-Language` by `LocaleResolver`, which is your `UseAppLocalization()`.

## i18n: 108 .resx files

Become `.properties`, one per locale:

```
messages_en.properties      entity.gone=Could not show {0}: it is no longer available.
messages_fr.properties      entity.gone=Impossible d'afficher {0} : ce contenu n'est plus disponible.
```

Injected as `MessageSource`. Your `ContentI18n` facade maps onto a thin
wrapper over it, so the facade pattern survives unchanged.

## OpenAPI

`springdoc-openapi` replaces Swashbuckle. Add the dependency, get
`/swagger-ui.html`. It reads your annotations, including version metadata.

## Rate limiting

You have 9 named policies. Resilience4j gives you the same, declaratively:

```yaml
resilience4j.ratelimiter.instances:
  authentication:   { limitForPeriod: 5,   limitRefreshPeriod: 1m }
  fileUpload:       { limitForPeriod: 20,  limitRefreshPeriod: 1m }
  contentBrowsing:  { limitForPeriod: 100, limitRefreshPeriod: 1m }
```

For distributed limits across instances, back it with Redis using
Bucket4j instead. ASP.NET's built-in limiter is per-instance too, so this
is a straight swap with an upgrade path you do not currently have.

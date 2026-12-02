# Deployment, integrations and the clients you must not break

## Containers

| Yours | Spring |
| --- | --- |
| `Dockerfile` (multi-stage, `dotnet publish`) | Multi-stage with `./gradlew bootJar`, or no Dockerfile at all |
| `docker-compose.yml` (api, db, seq) | Same, swap `seq` for Grafana/Loki |
| `docker-compose.override.yml` for dev | Same |

Spring Boot can build the image without a Dockerfile:

```bash
./gradlew bootBuildImage        # Cloud Native Buildpacks, layered, no Dockerfile
```

Use layered jars so a code change does not re-push dependency layers:

```kotlin
tasks.bootJar { layered { enabled = true } }
```

| Image | Size |
| --- | --- |
| Your .NET runtime image | ~110 MB |
| JVM (eclipse-temurin jre + layered jar) | ~250 MB |
| GraalVM native | ~80 MB |

## Dev dependencies, without docker-compose

Spring Boot 3.1+ starts your Postgres and Redis containers automatically
in development. This replaces half your compose file:

```java
@TestConfiguration(proxyBeanMethods = false)
class DevContainers {
    @Bean @ServiceConnection
    PostgreSQLContainer<?> postgres() { return new PostgreSQLContainer<>("postgres:17"); }

    @Bean @ServiceConnection
    RedisContainer redis() { return new RedisContainer("redis:7"); }
}
```

`./gradlew bootTestRun` then boots the app with real containers wired in. No
connection strings, no compose, no `.env`. This is genuinely better than
what you have.

## Remaining integrations

| Concern | Yours | Java |
| --- | --- | --- |
| Excel export | ClosedXML | Apache POI (`XSSFWorkbook`). More capable, more verbose |
| CSV export | CsvHelper | Jackson CSV, or OpenCSV |
| Device detection | Wangkanai.Detection | yauaa (Yet Another UserAgent Analyzer) |
| Social login | Google.Apis.Auth | `spring-security-oauth2-client`, or Google API Client |
| Image colour | SkiaSharp | Thumbnailator, or libvips via JNI. **Output will differ.** See `16` |
| File storage | CloudinaryDotNet | Cloudinary Java SDK |
| Env loading | DotNetEnv | Spring profiles + `application-{profile}.yml`. Drop the library |

Only SkiaSharp has no clean equivalent. Everything else is a straight swap.

## The clients are the real constraint

Three apps consume this API and none of them are being rewritten:

| App | Stack |
| --- | --- |
| `apps/frontend` | Next.js |
| `apps/dashboard` | React + Ant Design |
| `apps/mobile` | mobile client |

**The API contract is frozen for the duration of the migration.** That means:

| Must stay identical | Why |
| --- | --- |
| URL shape `/api/v{version}/{scope}/{resource}` | Hard-coded in three clients |
| `X-Api-Version` header behaviour | Clients send it and expect agreement with the path |
| JSON casing and null handling | Configure Jackson to match `ConfigureHttpJsonOptions` exactly |
| `ProblemDetails` body shape | Clients parse `title`, `detail`, `status`, and your extensions |
| JWT claims and expiry | Both runtimes must accept the same token. See `15` |
| Pagination envelope | `items`, `count`, page index semantics |
| Enum serialisation | String or int. Get this wrong and every dropdown breaks |

Lock it down before phase 1:

1. Export the current OpenAPI document from the .NET app and commit it.
2. Run contract tests against the Spring app using that document as the
   specification. `spring-cloud-contract`, or a simple schema assertion.
3. Diff the generated Spring OpenAPI against the committed one in CI. Any
   drift fails the build.

That diff is the single most valuable test in the whole migration. Without
it you will break a client and find out from users.

## Jackson settings to match your current output

```java
@Bean
Jackson2ObjectMapperBuilderCustomizer json() {
    return builder -> builder
        .serializationInclusion(JsonInclude.Include.NON_NULL)   // match your JsonIgnoreCondition
        .featuresToDisable(SerializationFeature.WRITE_DATES_AS_TIMESTAMPS)
        .propertyNamingStrategy(PropertyNamingStrategies.LOWER_CAMEL_CASE);
}
```

Verify against a recorded response from the live .NET API, field by field,
before you route a single client to Spring.

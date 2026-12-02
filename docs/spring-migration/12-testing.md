# Testing

1,741 test files, 253k lines. The concepts transfer almost one to one.

## Mapping

| .NET | Java |
| --- | --- |
| xUnit v3 `[Fact]` / `[Theory]` | JUnit 5 `@Test` / `@ParameterizedTest` |
| `Moq` | Mockito |
| `AwesomeAssertions` | AssertJ |
| `Testcontainers.PostgreSql` | Testcontainers (same project, richer) |
| `Respawn` | `@Sql`, or Testcontainers snapshot |
| `NetArchTest` | **ArchUnit** (the original) |
| `coverlet` | JaCoCo |
| `WebApplicationFactory` | `@SpringBootTest(webEnvironment = RANDOM_PORT)` |
| `[Collection("Database")]` | `@Testcontainers` + shared static container |

## Your rules still apply

Your `docs/testing/00-unit-vs-integration-rules.md` distinction survives
unchanged. Unit tests prove a method works, integration tests prove it is
wired in. Only the annotations change.

**Unit test**, no Spring context, fast:

```java
class ContentSlugEntityTest {
    @Test
    void createStartsAsTheCurrentSlug() {
        var row = ContentSlugEntity.create(ARTICLE, UUID.randomUUID(), "a-slug");
        assertThat(row.isCurrent()).isTrue();
    }
}
```

**Integration test**, real HTTP, real Postgres:

```java
@SpringBootTest(webEnvironment = RANDOM_PORT)
@Testcontainers
class PublicGetPopularVideosEndpointV1Test {

    @Container @ServiceConnection                  // auto-wires the datasource
    static PostgreSQLContainer<?> db = new PostgreSQLContainer<>("postgres:17");

    @Autowired TestRestTemplate client;

    @Test
    void ordersByWeightedEngagementScore() {
        var response = client.getForEntity("/api/v1/public/videos/popular", VideoDto[].class);
        assertThat(response.getStatusCode()).isEqualTo(HttpStatus.OK);
    }
}
```

`@ServiceConnection` is better than what you have: no connection-string
plumbing, Spring reads the container and configures the datasource.

## Architecture tests

ArchUnit is strictly more capable than NetArchTest. Your 21 rules port over,
and Modulith adds module verification for free:

```java
@AnalyzeClasses(packages = "com.one16")
class ArchitectureTest {

    @ArchTest
    static final ArchRule domainDependsOnNothing =
        noClasses().that().resideInAPackage("..domain..")
            .should().dependOnClassesThat().resideInAnyPackage("..infrastructure..", "jakarta.persistence..");

    @ArchTest
    static final ArchRule modulesRespectBoundaries =
        ApplicationModules.of(Application.class).verify();     // Modulith
}
```

## The one new test you must write

N+1 detection. You do not need this today because EF is eager by default in
your usage. In JPA it is the number one production bug.

```java
@Test
void listingArticlesIssuesAtMostThreeQueries() {
    var before = queryCount();
    client.getForEntity("/api/v1/public/articles", ArticleDto[].class);
    assertThat(queryCount() - before).isLessThanOrEqualTo(3);
}
```

Use `datasource-proxy` or Hypersistence Utils for the counter. Make it a
rule across every list endpoint.

## Coverage

JaCoCo replaces coverlet. Your gate logic ports directly:

```kotlin
tasks.jacocoTestCoverageVerification {
    violationRules {
        rule {
            element = "CLASS"
            excludes = listOf("*.config.*", "*_", "*MapperImpl")   // generated
            limit { counter = "LINE"; minimum = "0.90".toBigDecimal() }
        }
    }
}
```

Your "new lines must be covered" gate has no off-the-shelf equivalent and
would need porting. See `14`.

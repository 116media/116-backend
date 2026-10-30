# Rosetta stone

Every library and concept you use, and its Spring equivalent.

## Framework

| .NET | Spring | Note |
| --- | --- | --- |
| ASP.NET Core 9 | Spring Boot 4.x on Java 25 LTS | Boot 4 = Spring Framework 7, Jakarta EE 11 |
| `Program.cs` builder | `@SpringBootApplication` + `application.yml` | Less code, more convention |
| `IServiceCollection.AddX()` | `@Configuration` + `@Bean`, or starters | Starters auto-wire most of it |
| Scoped / Transient / Singleton | `request` / `prototype` / `singleton` | Singleton is the Spring default, opposite instinct |
| `IOptions<T>` | `@ConfigurationProperties` | You banned IOptions; Spring's version is nicer |
| Carter `ICarterModule` | `@RestController`, or `RouterFunction` | See `07` |
| `Asp.Versioning` | Spring Framework 7 native API versioning | Built in since Framework 7, no library |
| Minimal API filters | `HandlerInterceptor`, `@ControllerAdvice` | |
| Middleware pipeline | Servlet `Filter` chain | |

## Data

| .NET | Spring |
| --- | --- |
| EF Core 9 | Spring Data JPA (Hibernate 7) |
| `DbContext` | `EntityManager` + repository interfaces |
| `DbSet<T>` | `JpaRepository<T, ID>` |
| EF Migrations | **Flyway** (plain SQL) or Liquibase |
| `IUnitOfWork` | `@Transactional` |
| Your `Specification<T>` | `org.springframework.data.jpa.domain.Specification<T>` (same name, same idea) |
| `EFCore.NamingConventions` snake_case | Hibernate `CamelCaseToUnderscoresNamingStrategy` |
| Raw SQL / query builders | **jOOQ** (type-safe SQL, better than anything in .NET) |
| Npgsql | PostgreSQL JDBC driver |

## Cross-cutting

| .NET | Spring |
| --- | --- |
| FluentValidation | Jakarta Bean Validation (`@Valid`) + custom `ConstraintValidator` |
| Mapster | **MapStruct** (compile-time, generates code, faster) |
| Polly | **Resilience4j** |
| Scrutor decoration | Spring AOP, `@Order`, or `BeanPostProcessor` |
| HybridCache + Redis | `@Cacheable` + Caffeine (L1) + Redis (L2) |
| Quartz.AspNetCore | **Quartz** (same project) or `@Scheduled` + ShedLock |
| Serilog + Seq | SLF4J + Logback JSON + Loki or Elastic |
| OpenTelemetry .NET | Micrometer Tracing + OTel Java agent |
| `TimeProvider` | `java.time.Clock` |
| `.resx` localisation | `messages_en.properties`, `messages_fr.properties` + `MessageSource` |

## Integrations

| .NET | Java |
| --- | --- |
| MailKit (SMTP) | `JavaMailSender` (Spring Mail starter) |
| Resend .NET | Resend Java SDK, or AWS SES SDK |
| CloudinaryDotNet | Cloudinary Java SDK |
| SkiaSharp | Thumbnailator, or libvips via JNI for speed |
| ClosedXML | Apache POI |
| CsvHelper | Jackson CSV, or OpenCSV |
| Google.Apis.Auth | Google API Client for Java |
| Swashbuckle | springdoc-openapi |
| Wangkanai.Detection | yauaa |

## Testing

| .NET | Java | Note |
| --- | --- | --- |
| xUnit v3 | JUnit 5 | |
| Moq | Mockito | |
| AwesomeAssertions | AssertJ | AssertJ is the original idea |
| Testcontainers .NET | **Testcontainers** | Java is the original and the most capable |
| Respawn | `@Sql`, or Testcontainers snapshot/restore | |
| NetArchTest | **ArchUnit** | NetArchTest is the .NET port of ArchUnit |
| coverlet | JaCoCo | |

Notice how often the Java tool is the original and the .NET one is the port.
That is the real ecosystem argument.

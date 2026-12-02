# Data access

The hardest part of the migration. EF Core and JPA are not the same shape.

## Mapping

| EF Core | JPA |
| --- | --- |
| `DbContext` | `EntityManager` |
| `DbSet<Article>` | `ArticleRepository extends JpaRepository<Article, UUID>` |
| `IEntityTypeConfiguration<T>` | Annotations on the entity, or an `orm.xml` |
| `.HasQueryFilter()` (soft delete) | `@SQLRestriction("is_deleted = false")` |
| Value converter (`Slug` <-> `string`) | `@Converter` implementing `AttributeConverter` |
| Owned types | `@Embeddable` + `@Embedded` |
| `.AsNoTracking()` | Default for derived queries; `@Transactional(readOnly = true)` |
| `SaveChangesAsync()` | `@Transactional` commit, or `flush()` |
| `ExecuteUpdateAsync` | `@Modifying @Query` |
| Interceptors | Hibernate `EventListener`, or `@EntityListeners` |

## Your entity, translated

```java
@Entity
@Table(name = "content_slugs", schema = "content",
       uniqueConstraints = @UniqueConstraint(columnNames = {"content_type", "slug"}))
public class ContentSlugEntity {

    @Id private UUID id;

    @Enumerated(EnumType.STRING)
    @Column(name = "content_type", nullable = false)
    private CoreContentType contentType;

    @Column(name = "content_id", nullable = false)
    private UUID contentId;

    @Convert(converter = SlugConverter.class)
    @Column(nullable = false)
    private Slug slug;

    @Column(name = "is_current", nullable = false)
    private boolean current;

    protected ContentSlugEntity() {}          // JPA needs it, like EF

    public static ContentSlugEntity create(CoreContentType type, UUID contentId, String slug) { ... }

    public boolean clearCurrent() { ... }
}
```

Close enough that translation is mechanical. 166 entities is still 166 entities.

## Your Specification pattern survives verbatim

Spring Data has the same abstraction, same name:

```java
public final class ContentSlugSpecifications {
    public static Specification<ContentSlugEntity> byNamespace(CoreContentType type, String slug) {
        return (root, query, cb) -> cb.and(
            cb.equal(root.get("contentType"), type),
            cb.equal(root.get("slug"), slug));
    }
}

// repository
interface ContentSlugRepository
    extends JpaRepository<ContentSlugEntity, UUID>, JpaSpecificationExecutor<ContentSlugEntity> {}

// use
repository.exists(byNamespace(type, slug));
```

## Migrations: Flyway, not EF

Your 65 EF migrations are generated C#. Flyway is plain SQL, checked in.

```
src/main/resources/db/migration/
    V1__baseline.sql
    V2__add_content_slug_history.sql
```

Two options:

| Option | When |
| --- | --- |
| **Baseline** the current production schema as `V1`, start Flyway from there | Strangler migration. Recommended |
| Convert all 65 migrations to SQL | Only if you need to rebuild history from zero |

Dump the baseline from your live schema:

```bash
pg_dump --schema-only --no-owner 116_db > V1__baseline.sql
```

Set `spring.jpa.hibernate.ddl-auto: validate`. Never `update`. Flyway owns
the schema, Hibernate only checks it matches.

## The four traps

| Trap | What happens | Fix |
| --- | --- | --- |
| **N+1 queries** | JPA lazily loads each relation in a loop. Your 299 endpoints will generate thousands of queries | `@EntityGraph`, `JOIN FETCH`, or projections. Add `hibernate.query.plan_cache` metrics and assert query counts in tests |
| **`LazyInitializationException`** | Touching an unloaded relation after the transaction closes | Fetch what you need inside the transaction; never return entities from controllers, return DTOs |
| **Open Session In View** | Spring Boot enables it by default and hides N+1 until production | Set `spring.jpa.open-in-view: false` on day one |
| **Entities in the first-level cache** | A mutated entity is flushed even without a `save()` call | Learn it early, or you will have mystery writes |

Catch N+1 in tests with `datasource-proxy` or Hypersistence Utils asserting
a query count per endpoint. Your integration suite already drives real HTTP,
so this plugs straight in.

## When JPA is the wrong tool

Your `PopularVideosQueryBuilder` with a weighted `ORDER BY` is exactly the
case where JPA fights you. Use **jOOQ** for it: type-safe SQL, compiled
against the real schema. There is no equivalent in .NET, and it is one of
the better reasons to be on the JVM.

# The search read model

The biggest thing missing from the earlier docs. This is real CQRS with a
materialised read model, and it is the most interesting architecture in the
codebase.

## How it works today

```
ArticlePublished (domain event)
VideoPublished
ShortVideoPublished
        │
        ▼
ArticleSearchProjectionHandler          one per content type
VideoSearchProjectionHandler
ShortVideoSearchProjectionHandler
        │  ISearchDocumentProjector
        ▼
┌──────────────────────────────────────────────┐
│  search_documents  (one table, all types)    │
│  Type | EntityId | Slug | IsVisible          │
│  Title (weight A) | Summary (weight B)       │
│  SearchVector  tsvector, GIN indexed         │
└──────────────────────────────────────────────┘
        ▲                          │
        │                          ▼
SearchProjectionReconcileJob   CachedSearchCatalog
(Quartz, fixes drift)          (HybridCache in front)
```

Key design decisions, all good ones:

| Decision | Why it is right |
| --- | --- |
| One table for every content type | One query serves a mixed search; per-scope counts are one aggregate |
| Postgres `tsvector` with weights A and B | No separate search engine to run. Title outranks summary |
| Hidden documents stay in the table | A republish is an `UPDATE`, not a re-insert |
| Reconcile job | The projection is eventually consistent, and drift gets repaired |
| Source tables remain the record | The projection is disposable and rebuildable |
| `SearchQueryRedaction` in logging | Search terms are user data and stay out of logs |

## In Spring: three options

| Option | When | Cost |
| --- | --- | --- |
| **Postgres FTS, same design** | Default. Keeps one database | Low. Direct port |
| **Hibernate Search** | You want faceting and fuzzy matching without running Elasticsearch | Medium |
| **Elasticsearch / OpenSearch** | Real relevance tuning, synonyms, typo tolerance, analytics | High. A new service to run |

Recommendation: port the design as-is. It works, and adding Elasticsearch
during a language migration is two risky changes at once.

## Postgres FTS in Spring

Hibernate has no `tsvector` type. Two routes:

```java
// 1. Generated column, maintained by Postgres. Preferred.
//    Flyway migration:
//    ALTER TABLE search_documents ADD COLUMN search_vector tsvector
//      GENERATED ALWAYS AS (
//        setweight(to_tsvector('simple', coalesce(title,'')),   'A') ||
//        setweight(to_tsvector('simple', coalesce(summary,'')), 'B')
//      ) STORED;
//    CREATE INDEX idx_search_vector ON search_documents USING GIN (search_vector);

@Entity
@Table(name = "search_documents", schema = "content")
class SearchDocument {
    @Column(name = "search_vector", insertable = false, updatable = false)
    @ColumnTransformer(read = "search_vector::text")
    private String searchVector;              // never written from Java
}
```

That `insertable = false, updatable = false` is your
`SetBeforeSaveBehavior(Ignore)` exactly. A generated column is better than
what you have now, because Postgres maintains it and it can never drift
from `Title` and `Summary`.

Querying needs native SQL or jOOQ:

```java
@Query(value = """
    SELECT * FROM content.search_documents
    WHERE is_visible
      AND search_vector @@ websearch_to_tsquery('simple', :term)
    ORDER BY ts_rank(search_vector, websearch_to_tsquery('simple', :term)) DESC
    """, nativeQuery = true)
List<SearchDocument> search(@Param("term") String term, Pageable page);
```

**This is where jOOQ earns its place.** The query above is stringly typed in
JPA. In jOOQ it is type-checked against the real schema at compile time.
There is nothing comparable in .NET.

## Projection handlers

Your three handlers become three `@ApplicationModuleListener` methods (`08`),
which means the projection write joins the event outbox automatically:

```java
@Component
@RequiredArgsConstructor
class ArticleSearchProjectionHandler {

    private final SearchDocumentWriter writer;

    @ApplicationModuleListener
    void on(ArticlePublished event) {
        writer.upsert(SearchProjection.ofArticle(event));
    }
}
```

If the projection write fails, Modulith leaves the event incomplete and
republishes it on restart. Today your reconcile job is the only safety net.
You would keep the job, but it becomes a backstop rather than the primary
repair mechanism.

## The reconcile job

Stays as Quartz, or becomes `@Scheduled` plus ShedLock so only one instance
runs it:

```java
@Scheduled(cron = "0 0 3 * * *")
@SchedulerLock(name = "searchReconcile", lockAtMostFor = "30m")
void reconcile() { ... }
```

ShedLock is simpler than a clustered Quartz store and does the same job for
a single periodic task. Given you have corrupted a Quartz scheduler before,
fewer Quartz tables is a real benefit.

## Caching

`CachedSearchCatalog` wraps the catalog in HybridCache. In Spring:

```java
@Cacheable(cacheNames = "search", key = "#term + ':' + #scope + ':' + #page")
public SearchResult search(String term, SearchScope scope, int page) { ... }
```

Cache the popular terms only. An unbounded cache keyed on free text is a
memory leak, so set a Caffeine `maximumSize`. Check whether your current
HybridCache config bounds this; if it does not, that is a bug worth fixing
in .NET today.

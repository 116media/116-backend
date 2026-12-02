# Migration plan

Only if you decide to go ahead. Never big-bang a 138k-line codebase.

## Strategy: strangler fig

Put a gateway in front. Route paths to .NET or Spring per module. Move one
module at a time. Both run against the **same Postgres**, different schemas,
which is why your schema separation matters so much here.

```
            ┌─────────────┐
  clients ──▶   Gateway   │  (nginx, Traefik, or Spring Cloud Gateway)
            └──────┬──────┘
          ┌────────┴────────┐
          ▼                 ▼
    ┌───────────┐     ┌───────────┐
    │   .NET    │     │  Spring   │
    │  (legacy) │     │   (new)   │
    └─────┬─────┘     └─────┬─────┘
          └────────┬────────┘
                   ▼
            ┌─────────────┐
            │  Postgres   │  identity | content | mailer | storage
            └─────────────┘
```

## Order, easiest to hardest

| Phase | Module | Lines | Why this order |
| --- | --- | --- | --- |
| 0 | Walking skeleton | - | One endpoint, Flyway baseline, CI, auth. Proves the stack |
| 1 | **Storage** | 4,252 | Smallest. No module depends on it except through contracts |
| 2 | **Mailer** | 4,770 | Small, and you are redesigning it anyway (`09`) |
| 3 | **Identity** | 33,817 | Everything depends on it, so do it before Content. Highest risk |
| 4 | **Content** | 87,919 | 64% of the codebase. Split by subdomain below |
| 5 | Decommission .NET | - | Delete the gateway rules |

### Phase 4 sub-order (Content)

| Sub-module | Lines | Notes |
| --- | --- | --- |
| Lookup | 4,475 | Read-only, easy |
| Catalog | 6,142 | Categories, tags |
| Commerce | 6,051 | Orders, payments. Test hard |
| Interactions | 8,629 | Likes, comments, bookmarks. High traffic |
| Shared | 14,912 | Must move before or with the rest |
| Editorial | 29,703 | The core. Articles, videos, lyrics, artists. Last |

## Phase 0 checklist

Do not skip any of these. They are what make phases 1 to 4 boring.

- [ ] Gradle build, Java 25, Spring Boot 4
- [ ] Flyway baselined from the live schema (`06`)
- [ ] `spring.jpa.open-in-view: false`
- [ ] `spring.threads.virtual.enabled: true`
- [ ] Spring Modulith with `verify()` in CI
- [ ] JWT validation accepting the **same tokens** the .NET app issues
- [ ] Shared Redis, same key format, so cache stays coherent across both
- [ ] ArchUnit rules ported
- [ ] N+1 query-count assertion helper
- [ ] JaCoCo gate and your new-line coverage script
- [ ] CodeQL and Sonar on the Java source set
- [ ] One real endpoint shipped to production behind the gateway

## Rules during the migration

| Rule | Why |
| --- | --- |
| **The JWT must validate in both apps** | Same secret, same issuer, same claims. Otherwise users log out mid-session |
| **One module owns its schema** | Never let Spring write to a schema .NET still owns |
| **No shared entities across runtimes** | Contract DTOs only, over HTTP |
| **Feature freeze per module, not globally** | Freeze only the module being moved |
| **Keep the .NET tests until the Spring ones pass** | They are your specification |
| **Move the tests first where you can** | A ported integration test that fails tells you exactly what is missing |

## Timeline, realistically

| Team | Duration |
| --- | --- |
| 4 to 5 devs fluent in Spring | 18 to 24 months |
| Your team, learning as they go | 24 to 33 months |
| Plus normal feature work | Add 30 to 50% |

Phase 0 alone is 6 to 10 weeks. If it takes longer than that, stop and
reconsider, because the rest will scale proportionally.

## Exit ramps

Build these in. A migration you cannot abandon is a migration that will hurt
you.

| Checkpoint | Abandon if |
| --- | --- |
| End of phase 0 | Took more than 3 months, or auth interop does not work |
| End of phase 1 | Storage took more than 6 weeks |
| End of phase 3 | Identity broke production more than twice |

Abandoning after phase 1 or 2 costs you ~9,000 lines. Abandoning during
phase 4 costs you a year. Decide early.

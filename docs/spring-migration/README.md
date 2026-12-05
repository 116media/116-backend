# Rebuilding the 116 backend on Spring

An evaluation and a teaching guide. Read `01-verdict.md` first: it answers
"what do I gain", and the answer is not the one the rest of the docs assume.

## Order to read

| # | File | What it answers |
| --- | --- | --- |
| 01 | [verdict.md](01-verdict.md) | Should you do this at all |
| 02 | [what-you-have-today.md](02-what-you-have-today.md) | What the .NET backend actually is, measured |
| 03 | [rosetta-stone.md](03-rosetta-stone.md) | Every .NET thing you use, and its Spring name |
| 04 | [spring-in-30-minutes.md](04-spring-in-30-minutes.md) | The Spring universe, for a .NET developer |
| 05 | [modularity.md](05-modularity.md) | Spring Modulith vs your current module setup |
| 06 | [data-access.md](06-data-access.md) | EF Core to JPA, and where it hurts |
| 07 | [api-layer.md](07-api-layer.md) | Carter to Spring MVC, versioning, validation |
| 08 | [cqrs-and-events.md](08-cqrs-and-events.md) | Your dispatcher, decorators and outbox in Spring |
| 09 | [notifications-and-email.md](09-notifications-and-email.md) | The redesign you asked for |
| 10 | [performance.md](10-performance.md) | JVM vs .NET, virtual threads, where time actually goes |
| 11 | [security.md](11-security.md) | JWT and RBAC on Spring Security |
| 12 | [testing.md](12-testing.md) | Your 1,741 test files in JUnit |
| 13 | [observability.md](13-observability.md) | Serilog and OTel to Micrometer |
| 14 | [build-and-ci.md](14-build-and-ci.md) | Gradle, and what replaces CRAP |
| 15 | [migration-plan.md](15-migration-plan.md) | Phased plan, if you go ahead |
| 16 | [risks.md](16-risks.md) | What will bite you, specifically |
| 17 | [domain-patterns.md](17-domain-patterns.md) | Behaviour partials, state machines, MetaField, seeders |
| 18 | [deployment-and-clients.md](18-deployment-and-clients.md) | Docker, exports, and the API contract you must not break |
| 19 | [search-read-model.md](19-search-read-model.md) | The event-driven search projection, tsvector, reconcile job |
| 20 | [business-subsystems.md](20-business-subsystems.md) | Commerce, lyrics voting, artists, interactions, the real effort |
| 21 | [existing-docs-and-planned-work.md](21-existing-docs-and-planned-work.md) | Your own audit, the 11 open stages, the unbuilt Ads module |
| 22 | [warrior-fanbase.md](22-warrior-fanbase.md) | The new product, and why Spring is the right call for it |
| 23 | [share-links-and-deep-linking.md](23-share-links-and-deep-linking.md) | Social cards, universal links, and why slugs stop mattering |

## The one-paragraph summary

Your .NET backend is a well-built modular monolith: 138k hand-written lines,
299 endpoints, 4 modules that only talk through contracts, enforced by 21
architecture tests. Spring gives you a bigger hiring pool, a stronger
messaging ecosystem, and Spring Modulith, which would delete code you
currently hand-maintain. It does not give you better performance or better
architecture, because you already have both. A rewrite is roughly 18 to 30
months of one experienced team. See `01-verdict.md`.

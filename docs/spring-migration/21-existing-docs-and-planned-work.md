# What your own documentation already says

I read `apps/backend/docs` (roughly 350 markdown files) and the READMEs of
the three client apps. Three findings change the earlier conclusions.

## 1. You already have a remediation plan, and 11 stages are open

`docs/architecture-audit/` is a ~100-finding audit with a 21-stage plan.
Ten stages are merged. Eleven are not:

| Open stage | Overlaps these docs |
| --- | --- |
| 9. Query performance (split queries, no-tracking, indexes, N+1) | `06`, `10`, `20` |
| 10. Caching, concurrency and data access | `10`, `19` |
| 11. CancellationToken, validated config, observability | `13` |
| 12. Public/Admin DTO split and staff-data leaks | `18` |
| 13. Domain-event durability (outbox, transaction boundary) | `08` |
| 15. Domain model hardening | `17` |
| 16. API contract and authorization hygiene | `11`, `18` |
| 17. **Notifications, email and i18n overhaul** | `09` |
| 18. Project restructure | `05` |
| 19. Documentation restructure | - |
| 20. Layer boundary hardening | `05` |

**This matters more than anything else in these docs.** Stage 17 is the
notification redesign I proposed in `09`. Stage 13 is the outbox work that
Spring Modulith would delete. Stage 9 is the N+1 work that is the single
biggest JPA risk.

You do not need a language migration to get those wins. You need to finish
your own plan. That strengthens the recommendation in `01`.

## 2. One audit finding is still open and is a security gap

Stages 1 to 8 fixed the serious ones. Verified in the current code:

| Finding | Status |
| --- | --- |
| Credentials serialized into logs by `LoggingDecorator` | **Fixed.** It now logs `typeof(TRequest).Name` only |
| Unauthenticated account takeover via social-login | Fixed, stage 2 |
| SSRF in avatar download | Fixed, stage 2 |
| Rate limits as one global bucket | Fixed, stage 3 |
| Access token valid after sign-out | Fixed, stage 4 |
| **28-permission system enforced by zero endpoints** | **Still open.** Deferred to stage 16, which asks "enforce or cut the permission model" |

Grep confirms it: no endpoint references a permission policy. Authorization
is role-based only. Decide this **before** any migration, because `11`
assumes you know whether permissions are real.

## 3. The Ads module is designed but not built

`docs/ADS_MODULE.md` specifies a full advertising subsystem:

```
ads.pricing_packages -> ads.campaigns -> ads.advertisements -> ads.impressions
                                      -> ads.campaign_payments
                        ad_types (banner, popup_story)
                        placements (homepage_hero, sidebar, article_inline)
```

No `Ads` module exists in `src`. This is unbuilt, revenue-generating work
sitting in the backlog.

**It is the strongest argument for option 3 in `01`:** build Ads as a new
Spring service. You learn the ecosystem on greenfield code, with its own
schema, no legacy to port, and it ships revenue. If it goes badly you have
lost one module, not a year.

An impression-counting service is also genuinely a better fit for the JVM:
high write volume, and Kafka is the natural sink for an impression stream.

## 4. The clients, precisely

| App | Stack | Migration constraint |
| --- | --- | --- |
| `apps/frontend` | Next.js 16, React 19, TypeScript, Tailwind 4 | Server-side fetches; slug redirects matter for SEO |
| `apps/dashboard` | React 19, Vite, Ant Design 6, Redux Toolkit, Awilix DI | Admin surface, widest endpoint usage |
| `apps/mobile` | **Flutter 3 / Dart 3**, Clean Architecture, BLoC, **Chopper**, Freezed, Hive | Chopper clients are generated. A contract change means regeneration and an app-store release |

Separate repositories, linked by git submodules, integrated through a
**shared OpenAPI contract**.

Mobile is the hard constraint. Web clients deploy in minutes; a Flutter
release takes days through review, and old versions stay installed. **Any
breaking contract change strands users on old binaries.** This makes the
OpenAPI diff test in `18` not merely useful but mandatory.

## 5. Documentation you should mine, not rewrite

Your docs are better than most teams'. For a migration, these are the
highest-value inputs:

| Doc | Use it for |
| --- | --- |
| `docs/reference/api-surface.md` | The contract to freeze (`18`) |
| `docs/reference/database.md` | The Flyway baseline (`06`) |
| `docs/search/01-database-and-tsvector.md` | The exact FTS design to port (`19`) |
| `docs/domain-events/specs/` | Event catalogue for Modulith listeners (`08`) |
| `docs/email-service/specs/` | Current notification design, and stage 17's target (`09`) |
| `docs/testing/00-unit-vs-integration-rules.md` | Carry the rules over verbatim (`12`) |
| `docs/architecture-audit/` | Known defects. Do not port a bug you already catalogued |
| `docs/ADS_MODULE.md` | The greenfield Spring candidate |

## Revised recommendation

`01` said: build the next new module in Spring, keep .NET. Reading your docs
makes that sharper.

1. **Finish stages 9, 13, 16 and 17 in .NET.** They are specified, they are
   the wins you would attribute to Spring, and they close a live
   authorization gap.
2. **Build the Ads module in Spring Boot** as a separate service behind the
   gateway. Greenfield, revenue-bearing, and a real evaluation.
3. **Revisit a full migration after that**, with evidence instead of
   estimates.

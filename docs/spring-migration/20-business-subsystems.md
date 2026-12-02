# Business subsystems

The earlier docs covered the *stack*. These are the *domains*, and they are
what the effort estimate is actually made of.

## Content, by subdomain

| Subdomain | Lines | What it is |
| --- | --- | --- |
| Editorial | 29,703 | Articles, videos, shorts, lyrics, artists, playlists |
| Shared | 14,912 | Search, caching, mappers, DTO services, cross-cutting |
| Interactions | 8,629 | Likes, comments, bookmarks, shares, ratings, views |
| Catalog | 6,142 | Categories, tags, content types, promotion levels |
| Commerce | 6,051 | Orders, payments, pricing tiers, packages, customers |
| Lookup | 4,475 | Read-only reference data |

## Commerce: orders and payments

**No payment gateway.** The flow is manual proof plus admin verification:

```
Draft ──▶ PendingPayment ──▶ PendingReview ──▶ Approved ──▶ Published
                │                   │
       AttachPaymentProof      RejectPayment
                │
         VerifyPayment (admin)
```

| Entity | Role |
| --- | --- |
| `ContentOrder`, `ContentOrderItem` | What was bought |
| `ContentPayment` | Proof of payment, status, method |
| `PricingTier`, `CategoryPricing`, `ContentItemTier` | What it costs |
| `Package`, `PackageSlot` | Bundles |
| `Customer` | Billing identity, separate from `User` |

Porting notes:

- **Money.** C# `decimal` maps to Java `BigDecimal`, never `double`. Column type `numeric(19,4)`. This is the single easiest place to introduce a real financial bug.
- **No gateway means no webhooks to port.** If you ever add Stripe or Flutterwave, the Java SDKs are mature; do it *after* the migration, not during.
- **Test the state machine exhaustively.** Money plus state transitions is where a rewrite bug costs real money.

## Lyrics: collaborative editing with voting

The most intricate subsystem, and it is easy to miss.

```
LyricsSubmission ──▶ approve/reject/request-revision
Lyrics ──▶ ProposeLyricsRevision ──▶ VoteOnLyricsRevision ──▶ DecideLyricsRevision
       └─▶ RequestLyricsTranslation ──▶ ProposeTranslationRevision
                                    └─▶ VoteOnTranslationRevision ──▶ DecideTranslationRevision
```

| Entity | Role |
| --- | --- |
| `LyricsSubmission` | User-contributed lyrics awaiting review |
| `LyricsRevision`, `LyricsRevisionVote` | Proposed edits, community voted |
| `LyricsTranslation`, `LyricsTranslationRevision`, `LyricsTranslationVote` | Same, per language |
| `LyricsViewEvent` | View tracking |

This is a wiki-style workflow with voting. It has the most business rules
per line of any part of the codebase. **Port its tests first**, then the
code, and treat the existing test suite as the specification.

## Artists

| Flow | Use cases |
| --- | --- |
| Claiming | `RequestArtistClaim`, `VerifyArtistOwner`, `ArtistClaimRequest` entity |
| Profile | `ArtistSocialLink`, avatar upload, slug |
| Catalogue | `Album`, `StreamingLink`, `ResolveAlbumStreamingLinks` |

`IStreamingLinkResolutionService` is a port that resolves Spotify, Apple
Music and similar links. It is an outbound HTTP integration with its own
exception handler, so it needs a Resilience4j circuit breaker in Spring,
not just a retry.

## Interactions, and why they matter for performance

Likes, bookmarks, shares, comments, comment replies, comment likes, ratings,
view events, across articles, videos, shorts and lyrics.

These are **high-traffic, high-write** and they are counted on every detail
page. In JPA this is the top N+1 risk in the codebase: rendering one article
needs comment counts, like counts, bookmark state for the current user, and
share counts.

| Rule for the port | Why |
| --- | --- |
| Never load interaction collections on the aggregate | One article detail becomes hundreds of queries |
| Use projection queries returning counts | One query, not one per counter |
| `view_event` tables are append-only and large | Partition by month, or they dominate the database |

## Promotions and feeds

`PromotionLevel`, `GetArticlePromotionFeed`, `GetVideoPromotionFeed`,
`PinCategoryToFeed`, `ForceUnpromote*`. Editorial merchandising on top of
the normal feeds, with weighted ordering like `PopularVideosQueryBuilder`.

All of these are ranking queries. They belong in jOOQ or native SQL in
Spring, not in JPA criteria (`06`).

## SEO

`UpdateArticleSeo`, `UpdateVideoSeo`, `UpdateLyricsSeo`, plus the slug
history and 410 behaviour from PR #141. Straight port, but the slug history
table is load-bearing for shared social links, so cover it with the
contract tests in `18`.

## Identity, beyond auth

| Area | Notes |
| --- | --- |
| Sessions | `GetAllSessions`, `RevokeSession`, `ForceLogoutUser`, `SignOutFromAllDevices` |
| Session metrics and export | `GetSessionMetrics`, `ExportSessionData` (Excel and CSV via ClosedXML and CsvHelper, becomes Apache POI) |
| Device detection | `IClientOriginDetectionAdapter` over Wangkanai, becomes yauaa |
| Social auth | `ISocialTokenVerifierFactory` per provider, becomes a Spring `Map<String, SocialTokenVerifier>` injected by bean name |
| Cleanup | `CleanupExpiredSessions` Quartz job |
| RBAC | 28 Visitor permissions, roles, role-permission and user-role joins |

## Small infrastructure pieces not mentioned elsewhere

| Piece | Spring |
| --- | --- |
| `AspNetCore.HealthChecks.NpgSql` / `.Redis` | Actuator auto-detects both. Delete the dependency |
| `Microsoft.AspNetCore.HttpOverrides` (ForwardedHeaders) | `server.forward-headers-strategy: framework` |
| `Bogus` (fake test data) | Datafaker, or Instancio |
| `EntityFrameworkCore.InMemory` / `.Sqlite` in tests | Do **not** replace. Use Testcontainers everywhere (`12`). In-memory providers hide real SQL bugs |
| `SearchQueryRedaction` | A Logback `Converter`, or keep it as a utility |
| Kestrel limits, `FormOptions` | `server.max-http-request-header-size`, `spring.servlet.multipart.max-file-size` |

## Revised effort view

The `15` estimate holds, but the weight inside Content shifts:

| Hardest first | Why |
| --- | --- |
| Lyrics revisions and voting | Most rules per line |
| Commerce | Money plus a state machine |
| Interactions | Highest N+1 and performance risk |
| Search read model | Needs native SQL or jOOQ (`19`) |
| Editorial | Largest, but the most mechanical |

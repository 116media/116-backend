# Warrior Fanbase

A new product, not a migration. That flips the verdict in `01`.

## Why the answer changes

Doc `01` argued against a Spring rewrite because the cost was 138k lines of
working code, 299 endpoints and a frozen contract. None of that applies here.

| Against the 116 rewrite | Warrior Fanbase |
| --- | --- |
| 138,239 lines to port | Zero. Greenfield |
| 253,563 test lines to port | Zero |
| 65 migrations to convert | Zero. Flyway from `V1` |
| Contract frozen for 3 clients | You own both clients from day one |
| Team velocity drops on live work | No live work to slow down |
| Architecture already good | You get to apply the same patterns, cleanly |

**Build it in Spring.** You learn the ecosystem on a product with no legacy,
and 116 keeps shipping in .NET untouched. This is option 3 from `01`, with a
better candidate than the Ads module.

The one real cost stays: your team does not know Spring yet. Budget for that
honestly, and keep the first release small.

## What this product actually is

One artist, one mobile app, one CMS. Much smaller than 116.

| Capability | Source |
| --- | --- |
| Posts, social style | **New.** 116 has nothing like it |
| Shorts | Port the pattern from 116 |
| Articles | Port the pattern |
| Videos: music videos, shows, vlogs, concerts | Port, but typed by show kind |
| Read anonymously, account to react | Port the pattern |
| Artist discography, links to Spotify, Apple, Deezer | Simplify 116's `StreamingLink` |
| Roles and permissions for the approval workflow | Port, and this time **enforce** it (see `21`) |
| Challenges: fan uploads, prizes | **New.** User generated content |
| Merch, tickets | Later. Design so it can be added, build nothing now |

## What you drop from 116

This is where the savings are. Roughly half the codebase does not come along.

| Dropped | Lines in 116 | Why |
| --- | --- | --- |
| Commerce: orders, payments, pricing, packages, customers | 6,051 | No payments at all |
| Lyrics: submissions, revisions, voting, translations | large part of Editorial | Not in scope |
| Multi-artist: claims, verification, social links per artist | part of Editorial | One artist, so it is configuration |
| Newsletter and email-heavy flows | ~3,000 | Mobile app, so push instead |
| Public web frontend | whole Next.js app | Flutter only |
| Playlists, promotion feeds, exclusive categories | part of Catalog | Not mentioned, leave out |

Keep the **patterns**, not the code. Copying 116's C# into Java line by line
would import its open audit findings along with its good ideas.

## Module map

Seven modules plus `shared`. Same structure as `05`.

```
com.warrior
├── identity        auth, roles, permissions, sessions, workflow actors
├── content         posts, articles, videos, shorts, publication workflow
├── artist          discography, releases, streaming links
├── engagement      likes, comments, shares, views, follows
├── challenge       challenges, fan submissions, moderation, prizes
├── media           uploads, transcoding, CDN delivery
├── notification    push first, in-app, minimal email
└── shared          kernel: aggregates, specs, dispatcher, problem details
```

### content, the core

```
content/.../content/
├── contract/ContentLookup.java
├── events/{PostPublished,ArticlePublished,VideoPublished}.java
└── internal/
    ├── domain/
    │   ├── post/Post.java              <- new aggregate
    │   ├── article/Article.java
    │   ├── video/Video.java            <- ShowKind: MUSIC_VIDEO, TV_SHOW, VLOG, CONCERT
    │   ├── shortvideo/ShortVideo.java
    │   └── shared/PublicationState.java   <- one transition table, as 116 has
    ├── application/
    │   ├── post/{admin,client}/...
    │   ├── article/{admin,client}/...
    │   ├── video/{admin,client}/...
    │   └── feed/client/gethomefeed/       <- mixed-type feed, see below
    └── infrastructure/
```

**The feed is the piece 116 does not have.** An Instagram-style home feed
mixes posts, shorts, videos and articles in one cursor-paginated stream.
116's search read model (`19`) is the right shape for it: one
`feed_item` projection table, written by domain events, one query whatever
the content type. Build that on day one, not later.

### challenge, the genuinely new risk

```
challenge/.../challenge/
└── internal/
    ├── domain/
    │   ├── Challenge.java              prompt, window, prizes
    │   ├── Submission.java             a fan's video
    │   └── ModerationState.java        PENDING, APPROVED, REJECTED, REPORTED
    └── application/
        ├── admin/{createchallenge,decidesubmission,awardprize}/
        └── client/{submitentry,reportsubmission}/
```

Fan uploads are the one part of this product with no analogue in 116. Treat
it as its own module from the start, because it carries risks the rest does
not:

| Risk | Handle it with |
| --- | --- |
| Illegal or abusive video | Nothing is public until approved. Default deny |
| Copyright claims | Store the uploader id and timestamp, support takedown |
| Storage cost runaway | Cap per user, expire rejected entries, limit resolution |
| Report floods | A report queue with its own admin surface |
| Prize disputes | Append-only audit of who awarded what, and when |

### artist, deliberately small

One artist means no `ArtistClaimRequest`, no ownership verification, no
per-artist slug namespace. A discography and its releases, each with links
out to Spotify, Apple and Deezer. Admin-managed, read-only to fans.

Do not model "artists" as a collection. If a second artist ever appears, that
is a new product, not a schema change you should pay for now.

## Roles and permissions: enforce them this time

116 designed 28 permissions and enforces them on **zero** endpoints (`21`).
Do not repeat that. The workflow here needs real checks:

```
DRAFT -> PENDING_REVIEW -> APPROVED -> PUBLISHED
                        -> REJECTED -> PENDING_REVIEW
                                    -> ARCHIVED
```

| Role | Can |
| --- | --- |
| `SUPER_ADMIN` | Everything, including role management |
| `EDITOR` | Create and submit content, edit own drafts |
| `REVIEWER` | Approve, reject, request changes |
| `MODERATOR` | Decide challenge submissions and reports |
| `FAN` | React, comment, submit to challenges |

In Spring that is `@PreAuthorize("hasAuthority('content.approve')")` on the
controller, with authorities carried on the JWT (`11`). Write one integration
test per role per endpoint from the first module, so the gap can never open.

## Mobile first changes three things

Your only client is Flutter. That is simpler than 116 in two ways and harder
in one.

| | Effect |
| --- | --- |
| **Simpler:** you own both clients | The API contract is not frozen. You can change it with a coordinated release |
| **Simpler:** no search ranking | No canonical URLs, no sitemaps, no crawler-rendered article bodies. You **do** still need share cards and deep links, see `23` |
| **Harder:** app store lag | A release takes days and old binaries stay installed. Version from day one and never break v1 |

Three mobile concerns 116 never had to solve:

1. **Push notifications.** Firebase Cloud Messaging, with the device-token
   table and per-user preferences from `09`. Push replaces most of 116's email.
2. **Cursor pagination.** Offset paging breaks on a live feed. Use a keyset
   cursor (`published_at`, `id`) everywhere a feed scrolls.
3. **Media delivery.** Vertical video at fanbase scale is the main cost
   driver. Decide early: Cloudinary again, Mux, or Cloudflare Stream. Bake a
   `media` port so it is swappable (`05`).

## Realistic first release

Cut it hard. Everything below is a later release.

| In the first release | Deferred |
| --- | --- |
| Auth, roles, approval workflow | Challenges |
| Posts, articles, videos, shorts | Merch, tickets |
| Home feed | Follows, deep personalisation |
| Likes, comments, shares, views | Offline sync |
| Artist discography | Multi-language content |
| Push notifications | Search |

Rough size, hand-written, for that scope:

| Module | Estimate |
| --- | --- |
| identity | 12k |
| content | 18k |
| engagement | 6k |
| media | 4k |
| notification | 5k |
| artist | 2k |
| shared | 4k |
| **Total** | **~50k lines** |

Against 138k for 116, with a team that has to learn Spring on the way:
**6 to 9 months to a first release**, if the cut list above holds.

## What to carry over, specifically

| From 116 | Why it earned its place |
| --- | --- |
| Vertical slice, one folder per use case | Scales to 299 endpoints without becoming soup |
| The publication state machine as one table | Stops every handler carrying its own copy |
| Specification pattern | Maps to Spring Data `Specification` unchanged (`06`) |
| Domain events for side effects | Modulith makes this nearly free (`08`) |
| Search-style read-model projection | It is exactly what the home feed needs (`19`) |
| The unit-vs-integration testing rules | Your best internal document |
| Error codes resolved to localized messages | Gets easier in Spring, not harder (`17`) |
| CRAP, coverage gates, ArchUnit, CodeQL scoping | Set these up before the first feature |

## What not to carry over

| Leave behind | Why |
| --- | --- |
| A permission model nothing enforces | See `21`. Enforce it or do not build it |
| Hand-rolled outbox and replay job | Modulith gives you this (`08`) |
| `IUnitOfWork` and its ordering convention | `@Transactional` (`05`) |
| Separate project per layer | Packages (`05`) |
| 298 MetaField classes | `@Operation` on the controller (`17`) |
| Single-instance assumptions | 116's audit finding 1. Design for more than one pod now |

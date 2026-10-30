# Risks, specific to this codebase

Ranked by how likely they are to actually hurt you.

## 1. N+1 queries across 299 endpoints

**Likelihood: near certain.** EF Core's explicit `Include` makes loading
obvious. JPA's lazy-by-default makes it invisible until production.

Mitigation: `spring.jpa.open-in-view: false` from day one, DTO projections
instead of returning entities, and a query-count assertion on every list
endpoint (`12`).

## 2. Content module scope

87,919 hand-written lines, 6 subdomains, 48 entities. It is 64% of the work
and it is the part your business actually runs on.

Mitigation: the sub-order in `15`. Do not start Content until Identity has
been in production for a month.

## 3. Learning Spring Security

The steepest curve in the framework, and most online material targets an API
that no longer compiles. Your model is non-trivial: JWT, refresh tokens,
sessions, 28 granular permissions, Google auth, account-status checks.

Mitigation: do it in phase 0, not phase 3. Budget 3 to 4 weeks for one
developer to get it genuinely right.

## 4. Losing the quality gates

You have CRAP, a new-line coverage gate, 21 architecture rules, CodeQL
scoping and a Sonar pipeline. A rewrite usually ships without these for the
first year, and quality regresses silently.

Mitigation: phase 0 checklist. No production code until the gates are green.

## 5. The 65 EF migrations

They encode schema history, including data backfills like your
`AddContentSlugHistory` insert-select.

Mitigation: baseline, do not convert. Keep the .NET migration history in git
as documentation.

## 6. i18n regression

108 resource files, English and French, and a `ContentI18n` facade you
refined over time. Properties files do not support the same fallback
semantics by default.

Mitigation: port the facade first and test both locales on every error path.
Your existing tests cover this; port them early.

## 7. Team output during the transition

Everyone is slower while learning. Measured velocity typically drops 40 to
60% for the first quarter.

Mitigation: this is the real cost, and it is the one most often left out of
the business case. Put it in writing before you start.

## 8. Quartz interop

You run Quartz with a clustered store. If both runtimes point at the same
Quartz tables during the transition, they will fight over triggers.

Mitigation: separate Quartz schemas per runtime, or move all scheduling to
Spring in one step. You already corrupted a scheduler once with bad trigger
data, so treat this carefully.

## 9. Cloudinary and SkiaSharp

Cloudinary has a Java SDK, so that is fine. SkiaSharp does not. Your image
colour extraction needs rewriting on Thumbnailator or libvips, and the
output will not be pixel-identical.

Mitigation: snapshot-test the colour output before and after, and accept a
tolerance.

## 10. The thing that usually kills rewrites

Both systems run in parallel for two years, and the .NET one keeps gaining
features because the business will not stop. The Spring one never catches up.

Mitigation: the per-module feature freeze in `15`, and written agreement
from whoever owns the roadmap. If you cannot get that agreement, do not
start.

# What you have today

Measured, not estimated.

## Size

| Metric | Count |
| --- | --- |
| Production C# files | 2,713 |
| Production lines | 280,538 |
| Of which EF-generated (migrations, snapshots) | 142,299 |
| **Hand-written production lines** | **138,239** |
| Test files | 1,741 |
| Test lines | 253,563 |

## Per module (hand-written)

| Module | Lines | Role |
| --- | --- | --- |
| Content | 87,919 | Articles, videos, shorts, lyrics, artists, playlists, orders |
| Identity | 33,817 | Users, roles, permissions, sessions, OTP, social login |
| Storage | 4,252 | Cloudinary files, image colour, outbox |
| Mailer | 4,770 | Newsletter, notifications, email outbox |
| Shared / BuildingBlocks | 7,123 | CQRS, specifications, outbox, cache, exceptions |
| Host | 358 | Composition root |

## Building blocks

| Thing | Count |
| --- | --- |
| HTTP endpoints (Carter modules) | 299 |
| Command/query handlers | 301 |
| FluentValidation validators | 170 |
| Entities | 166 |
| Domain events | 46 |
| Specifications | 34 |
| EF migrations | 65 |
| DbContexts | 10 |
| Postgres schemas | content, identity, storage, mailer, core |
| Resource files (i18n, en + fr) | 108 |
| Quartz jobs | 1 scheduler, several job types |

## Architecture, as enforced

21 `NetArchTest` rules in `tests/Architecture.Tests` already enforce:

- Domain depends on nothing (no EF, no ASP.NET)
- Application does not depend on Infrastructure
- **No module depends on another module's internals**
- Modules reach each other only through `*.Contracts`
- Ports are implemented only in Infrastructure
- Every handler stays within a dependency budget

Verified cross-module coupling:

```
Content  -> Identity.Contracts, Mailer.Contracts, Storage.Contracts
Identity -> Mailer.Contracts, Storage.Contracts
Mailer   -> Identity.Contracts
Storage  -> none
```

That is a correct modular monolith. Most teams never get this far.

## Stack

| Concern | Today |
| --- | --- |
| Web | ASP.NET Core 9, Carter, Asp.Versioning |
| Data | EF Core 9, Npgsql, snake_case naming |
| Cache | HybridCache, Redis backplane, in-memory L1 |
| Jobs | Quartz, clustered store |
| Mail | MailKit (SMTP), Resend |
| Files | Cloudinary, SkiaSharp |
| Validation | FluentValidation |
| Mapping | Mapster |
| Resilience | Polly |
| Auth | JWT bearer, RBAC, Google auth |
| Observability | Serilog, Seq, OpenTelemetry |
| Tests | xUnit v3, Moq, Testcontainers, Respawn, NetArchTest |
| Quality | SonarCloud, CodeQL, CRAP, coverage gates |

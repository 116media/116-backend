# Verdict

> **Read `22` first.** This document answers "should the 116 backend be
> rewritten in Spring", and the answer is no. The real question turned out to
> be different: **Warrior Fanbase**, a new product, built fresh. For that the
> answer is yes, and `22` explains why. Everything below still stands for 116
> itself, and the rest of the docs are the Spring reference both share.

## The honest answer

A rewrite buys you **ecosystem**, not **quality**. Your architecture is
already better than the median Spring codebase.

## What you gain

| Gain | Real? | Why |
| --- | --- | --- |
| Hiring pool | Yes, large | Java/Spring developers vastly outnumber .NET ones in most markets, especially Africa and Asia |
| Spring Modulith event registry | Yes | Deletes your hand-built outbox, replay job and processed-event store. See `08` |
| Messaging ecosystem | Yes | Kafka, Pulsar, Debezium are Java-first. .NET clients are second-class |
| Managed-service support | Yes | Most APM, data and infra vendors ship Java SDKs first |
| Library depth | Partly | Apache POI, Flyway, Resilience4j, ArchUnit are more mature than .NET equivalents |
| Performance | **No** | See `10`. .NET 9 and JVM 25 are within noise of each other |
| Better architecture | **No** | You already have hexagonal, CQRS, specifications, outbox, 21 arch tests |
| Cheaper hosting | **No** | JVM uses more RAM at idle than .NET |

## What you lose

| Loss | Size |
| --- | --- |
| 138,239 hand-written production lines | Rewrite |
| 253,563 lines of tests | Rewrite |
| 65 EF migrations | Convert to Flyway SQL, or baseline and start fresh |
| 299 endpoints, 301 handlers, 170 validators | Reimplement one by one |
| 166 entities, 46 domain events, 34 specifications | Remodel |
| Your CRAP and coverage gates | Rebuild on JaCoCo. See `14` |
| Team fluency | Months of reduced output while everyone learns |

## Effort

| Scope | Estimate |
| --- | --- |
| One experienced Spring team (4 to 5 devs) | 18 to 30 months |
| Your team, learning Spring as they go | Add 6 to 9 months |
| Risk of feature freeze during the rewrite | High if big-bang, low if strangler (`15`) |

## What I would actually do

1. **Do not rewrite for its own sake.** Nothing in `02` is broken.
2. **If the real driver is hiring**, that is a legitimate business reason. Then
   use the strangler plan in `15`, never a big bang.
3. **If the real driver is learning Spring**, build the *next* new module in
   Spring as a separate service and keep .NET. You learn the ecosystem at a
   fraction of the cost and keep shipping.
4. **Steal the good ideas regardless.** Spring Modulith's event registry and
   the notification design in `09` can both be back-ported to .NET today.

Option 3 is what I would pick.

# Performance

The short version: **you will not get faster by moving to Spring.**

## Raw runtime

.NET 9 and JVM 25 are peers. Independent benchmarks put them within noise of
each other on typical web workloads. Neither is the bottleneck in your app.

| Dimension | .NET 9 | JVM 25 (Spring Boot 4) |
| --- | --- | --- |
| Throughput, JSON API | Equal | Equal |
| Startup | ~0.3s | 2 to 6s |
| Startup, AOT / native | ~0.05s (Native AOT) | ~0.05s (GraalVM native) |
| Idle memory | ~80 MB | ~250 MB |
| Peak throughput memory | Comparable | Comparable |
| GC pause | Low (server GC) | Low (ZGC, generational) |
| JIT warmup | Minimal | Real. First ~1000 requests are slower |

If hosting cost matters, .NET wins at idle. If you run many small instances,
that is a real difference.

## Where your time actually goes

Not in the language. In this order:

1. **Database round trips.** JPA will make this *worse* than EF unless you are disciplined. See `06`.
2. **N+1 queries.** Your biggest risk in the migration.
3. **Cloudinary and Resend calls.** Network bound, identical on both.
4. **Cache misses.** Your HybridCache design is already right.
5. **Serialization.** Jackson and System.Text.Json are comparable.

A rewrite that introduces N+1 in 299 endpoints will be measurably slower
than what you have now, regardless of runtime.

## Virtual threads: the one genuine upgrade

Java 21+ gives you virtual threads. One line:

```yaml
spring.threads.virtual.enabled: true
```

Now blocking code scales like async code. You write:

```java
var user = userRepository.findById(id);        // blocks, but cheap
var files = storageClient.fetch(user.id());    // blocks, but cheap
```

No `async`, no `await`, no coloured functions, no `ConfigureAwait`, no
`.Result` deadlocks. The thread parks and the carrier is reused.

| | .NET | Java 25 |
| --- | --- | --- |
| Concurrency model | `async`/`await` everywhere, viral | Plain blocking + virtual threads |
| Cost | Every method signature changes | Zero code change |
| Stack traces | Fragmented across awaits | Complete and readable |

Your codebase threads `CancellationToken` through 301 handlers. Virtual
threads plus structured concurrency make most of that unnecessary.

**Caveat:** `synchronized` blocks pinned carrier threads before Java 24. On
25 this is fixed. Check any library that still uses `synchronized` heavily.

## GraalVM native image

Compiles to a native binary. Startup ~50ms, memory ~60MB.

| Good for | Bad for |
| --- | --- |
| Serverless, scale-to-zero | Build time (minutes, not seconds) |
| Many small instances | Reflection needs hints. Hibernate and Jackson need care |
| Fast CI feedback | Slightly lower peak throughput than JIT |

Spring Boot supports it natively (`./gradlew nativeCompile`). Treat it as a
later optimisation, not a day-one requirement.

## Caching

Your HybridCache with Redis backplane maps to:

```java
@Cacheable(cacheNames = "popularVideos", key = "#categoryId + ':' + #limit")
public List<VideoDto> popular(UUID categoryId, int limit) { ... }
```

Two-level setup, same as yours:

| Level | Library |
| --- | --- |
| L1, in process | Caffeine |
| L2, shared | Redis via `spring-data-redis` |
| Invalidation across instances | Redis pub/sub, your `BackplaneHybridCache` equivalent |

## What to measure, not guess

Put these in place before you conclude anything:

```java
@Observed(name = "handler")           // Micrometer, per handler
```

| Metric | Target |
| --- | --- |
| `http.server.requests` p99 | Compare against current Seq numbers |
| Queries per request | Should be 1 to 3. Fail CI above 10 |
| `hikaricp.connections.pending` | Should be 0. Above 0 means pool starvation |
| JIT warmup to steady state | Minutes after deploy. Affects canary strategy |

## Connection pool

HikariCP is the default and is excellent. The common mistake is sizing it
too large.

```yaml
spring.datasource.hikari:
  maximum-pool-size: 20      # roughly (cores * 2) + disks, not 200
  leak-detection-threshold: 20000
```

With virtual threads you can have 10,000 concurrent requests and still want
only 20 connections. Do not scale the pool with the thread count.

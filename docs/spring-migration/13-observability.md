# Observability

You already run OpenTelemetry, so this is mostly a renaming exercise.

## Mapping

| Yours | Spring |
| --- | --- |
| Serilog | SLF4J + Logback (JSON encoder) |
| Seq | Loki + Grafana, or Elastic |
| `UseSerilogRequestLogging` | `spring-boot-starter-actuator` + Micrometer |
| `CorrelationIdMiddleware` | Micrometer Tracing, propagates W3C `traceparent` |
| OpenTelemetry .NET | Micrometer Tracing + OTel Java agent |
| Health checks (`/health/live`, `/health/ready`) | Actuator `/actuator/health/liveness` and `/readiness` |
| `AddNpgSql()` health check | Auto-detected by Actuator |

## Setup

```yaml
management:
  endpoints.web.exposure.include: health,info,metrics,prometheus
  endpoint.health.probes.enabled: true          # liveness + readiness
  tracing.sampling.probability: 0.1
  otlp.tracing.endpoint: http://collector:4317
```

Three dependencies and you have traces, metrics and health:

```kotlin
implementation("org.springframework.boot:spring-boot-starter-actuator")
implementation("io.micrometer:micrometer-tracing-bridge-otel")
implementation("io.opentelemetry:opentelemetry-exporter-otlp")
```

## Structured logging

Logback with a JSON encoder gives you Serilog-shaped output:

```java
log.atInfo()
   .addKeyValue("userId", userId)
   .addKeyValue("articleId", articleId)
   .log("Article published");
```

Trace and span IDs are injected into MDC automatically, so every log line
correlates to a trace without your `CorrelationIdMiddleware`.

## The genuine upgrade: the Java agent

```bash
java -javaagent:opentelemetry-javaagent.jar -jar app.jar
```

Instruments JDBC, HTTP clients, Kafka, Redis and Quartz with **zero code**.
There is no .NET equivalent of this completeness. You would see every
Hibernate query as a span without writing anything.

## Custom metrics

Your handler timings:

```java
@Observed(name = "handler", contextualName = "publish-article")
public PublishArticleResult handle(PublishArticleCommand command) { ... }
```

Emits a timer, a counter and a span from one annotation.

## What to watch specifically after migrating

| Metric | Why |
| --- | --- |
| `hibernate.statements` per request | N+1 detection in production |
| `hikaricp.connections.pending` | Pool starvation, the classic JPA failure |
| `jvm.gc.pause` | Tune only if p99 shows it. Usually fine on ZGC |
| `application.ready.time` | Watch it creep. Slow startup breaks autoscaling |
| `executor.active` (virtual threads) | Confirms virtual threads are actually on |

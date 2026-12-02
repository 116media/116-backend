# Build and CI

## Gradle

```kotlin
// build.gradle.kts
plugins {
    java
    id("org.springframework.boot") version "4.0.0"
    id("io.spring.dependency-management") version "1.1.7"
    id("org.flywaydb.flyway") version "11.0.0"
    jacoco
}

java { toolchain { languageVersion = JavaLanguageVersion.of(25) } }

dependencies {
    implementation("org.springframework.boot:spring-boot-starter-web")
    implementation("org.springframework.boot:spring-boot-starter-data-jpa")
    implementation("org.springframework.boot:spring-boot-starter-security")
    implementation("org.springframework.boot:spring-boot-starter-validation")
    implementation("org.springframework.boot:spring-boot-starter-actuator")
    implementation("org.springframework.modulith:spring-modulith-starter-jpa")
    implementation("io.github.resilience4j:resilience4j-spring-boot3")
    runtimeOnly("org.postgresql:postgresql")
    annotationProcessor("org.projectlombok:lombok")
    annotationProcessor("org.mapstruct:mapstruct-processor")
    testImplementation("org.springframework.boot:spring-boot-starter-test")
    testImplementation("org.springframework.boot:spring-boot-testcontainers")
    testImplementation("com.tngtech.archunit:archunit-junit5")
}
```

One file replaces `Directory.Packages.props`, 21 `.csproj` files and the
solution. Version alignment is handled by the Boot BOM, so you stop pinning
60 package versions by hand.

## What transfers from your current pipeline

| Gate | Today | Spring |
| --- | --- | --- |
| Formatting | CSharpier | Spotless (google-java-format) |
| Static analysis | SonarCloud | SonarCloud. Java support is its original and best |
| Security scan | CodeQL | CodeQL. Same workflow, `language: java-kotlin` |
| Vulnerable deps | `dotnet list package --vulnerable` | `./gradlew dependencyCheckAnalyze` (OWASP) |
| Container scan | Trivy | Trivy, unchanged |
| Coverage | coverlet | JaCoCo |
| Architecture | NetArchTest | ArchUnit |

Your CodeQL scoping fix carries over conceptually: build only the production
source set, not the test one.

## What does not transfer: CRAP

`dotnet-crap` has no Java equivalent. Your options:

| Option | Notes |
| --- | --- |
| **SonarQube cognitive complexity** | Closest match. Rule S3776. Set a quality gate on new code and make it blocking with `sonar.qualitygate.wait=true` |
| PMD `CyclomaticComplexity` + JaCoCo | Two signals, not one combined number |
| Port your CRAP script | JaCoCo XML has the same per-method coverage data. ~200 lines of Python |

Given what you learned about CRAP (it collapses to complexity squared where
coverage is absent), the Sonar route is probably better than porting it.

## Your new-line coverage gate

This one is genuinely valuable and has no off-the-shelf equivalent in either
ecosystem. Port it. JaCoCo's XML report has the same shape as Cobertura:
per class, per line, with hit counts. The diff logic is unchanged.

## Build speed

| | .NET | Gradle |
| --- | --- | --- |
| Clean build | ~11s (your solution) | 40 to 90s |
| Incremental | Fast | Fast, with the build cache and daemon |
| Test suite | Your full run takes minutes | Comparable |

Turn on the build cache and configuration cache or Gradle feels slow:

```properties
# gradle.properties
org.gradle.caching=true
org.gradle.configuration-cache=true
org.gradle.parallel=true
```

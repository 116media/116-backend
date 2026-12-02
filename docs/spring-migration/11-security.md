# Security

Your JWT + RBAC model maps cleanly. Spring Security is more capable and
much harsher to learn.

## Mapping

| Yours | Spring Security |
| --- | --- |
| `AddAuthentication().AddJwtBearer()` | `oauth2ResourceServer().jwt()` |
| `[Authorize(Policy = ...)]` | `@PreAuthorize("hasRole('ADMIN')")` |
| `UserRolePolicies.RequireAdminOrSuperAdmin` | `@PreAuthorize("hasAnyRole('ADMIN','SUPER_ADMIN')")` |
| `AccountStatusRequirement` | A custom `AuthorizationManager` |
| 28 Visitor permissions | Authorities on the JWT, `hasAuthority('articles.read')` |
| `ClaimTypes.NameIdentifier` | `authentication.getName()` or a custom `JwtAuthenticationConverter` |
| Google.Apis.Auth | `spring-security-oauth2-client` |

## Minimal config

```java
@Configuration
@EnableMethodSecurity                       // turns on @PreAuthorize
class SecurityConfig {

    @Bean
    SecurityFilterChain api(HttpSecurity http) throws Exception {
        return http
            .csrf(CsrfConfigurer::disable)                     // stateless API
            .sessionManagement(s -> s.sessionCreationPolicy(STATELESS))
            .authorizeHttpRequests(auth -> auth
                .requestMatchers("/api/*/public/**").permitAll()
                .requestMatchers("/health/**").permitAll()
                .anyRequest().authenticated())
            .oauth2ResourceServer(o -> o.jwt(j -> j.jwtAuthenticationConverter(converter())))
            .build();
    }
}
```

Your permission claims become authorities:

```java
JwtAuthenticationConverter converter() {
    var authorities = new JwtGrantedAuthoritiesConverter();
    authorities.setAuthoritiesClaimName("permissions");
    authorities.setAuthorityPrefix("");                 // you store "articles.read", not "SCOPE_"
    var converter = new JwtAuthenticationConverter();
    converter.setJwtGrantedAuthoritiesConverter(authorities);
    return converter;
}
```

Then, per endpoint:

```java
@PreAuthorize("hasAuthority('articles.read')")
```

## Refresh tokens and sessions

Spring Security has no opinion on refresh tokens for a self-issued JWT setup.
Your `SessionEntity` design carries over unchanged: a `@RestController` that
validates the refresh token against the session row and mints a new access
token. Keep what you have.

## What is genuinely better

| Capability | Spring |
| --- | --- |
| Method-level security with SpEL | Expressions can reference arguments: `@PreAuthorize("#userId == authentication.name")` |
| Domain object security (ACLs) | Built in, if you ever need per-row permissions |
| OAuth2 / OIDC provider support | Far deeper than ASP.NET's |
| Security headers | `headers()` DSL covers HSTS, CSP, frame options in one place |

## What is worse

Spring Security is the steepest part of the Spring learning curve. The filter
chain is long, the error messages are poor, and most tutorials online are
for the pre-6.x API that no longer compiles. Budget real time for it.

## Non-negotiables for your rewrite

| Rule | Why |
| --- | --- |
| `sessionCreationPolicy(STATELESS)` | Otherwise Spring creates HTTP sessions you do not want |
| Never log the JWT, even at debug | You already fixed this class of bug twice. See the CodeQL work |
| `@PreAuthorize`, not `@Secured` | SpEL support, and `@Secured` cannot express your permission model |
| Keep CORS scoped to named origins | Same SonarQube rule S5122 you already follow |
| Test the filter chain | `@WebMvcTest` + `spring-security-test`. See `12` |

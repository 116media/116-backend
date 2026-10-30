# Share links and deep linking

Correction to `22`. "No SEO" was too broad. You do not need search ranking,
but you do need share cards and deep links, and that is a real piece of work.

## One URL, three audiences

```
https://warrior.app/p/7k2k9f/fally-ipupa-annonce-sa-tournee
                     │       │
                     │       └─ decorative, ignored on resolve
                     └───────── immutable id, never changes
```

| Who opens it | What must happen |
| --- | --- |
| Facebook, WhatsApp, X crawler | Read OG tags, render a card. Never runs JS |
| Fan **with** the app | App opens on that post. The browser never loads |
| Fan **without** the app | Web page loads, sends them to the store, and the post is waiting after install |

The first two are solved and standard. The third is the hard one.

## How the app-installed case works

Universal Links (iOS) and App Links (Android) are intercepted **by the
operating system** before any browser is involved. There is no user-agent
sniffing and no JavaScript. The OS checks a file on your domain at install
time, and from then on taps on matching URLs open the app directly.

That is why you still need a real web page: it is what runs when the OS does
**not** intercept, which means the app is not installed.

### The two files Spring must serve

```
https://warrior.app/.well-known/apple-app-site-association
https://warrior.app/.well-known/assetlinks.json
```

Rules that bite people:

| Rule | Consequence if broken |
| --- | --- |
| `apple-app-site-association` has **no** `.json` extension | iOS ignores it |
| Served as `application/json` | iOS ignores it |
| HTTPS, no redirect, no auth, status 200 | Both platforms ignore it |
| `assetlinks.json` lists every signing cert SHA256 | Play App Signing means the release fingerprint differs from yours. Easy to miss |
| Android needs `android:autoVerify="true"` | Links open in the browser instead |

In Spring these are two static files under `src/main/resources/static/.well-known/`.
Confirm the content type, because some setups strip the extensionless file.

## The share page itself

A small server-rendered page, not a frontend app. Spring renders it directly,
so there is no second deployment.

```java
@Controller
@RequestMapping("/p")
@RequiredArgsConstructor
class SharePageController {

    private final ContentLookup content;

    @GetMapping("/{id}/{slug}")                       // slug ignored, see below
    String post(@PathVariable String id, Model model) {
        ShareCard card = content.shareCard(id).orElseThrow(NotFound::new);
        model.addAttribute("card", card);
        return "share";                               // one Thymeleaf template
    }
}
```

```html
<meta property="og:type"        content="article">
<meta property="og:title"       th:content="${card.title}">
<meta property="og:description" th:content="${card.summary}">
<meta property="og:image"       th:content="${card.image}">
<meta property="og:url"         th:content="${card.url}">
<meta name="twitter:card"       content="summary_large_image">
```

Practical constraints that are not in most tutorials:

| Constraint | Why |
| --- | --- |
| `og:image` at 1200x630, under about 300 KB | WhatsApp silently drops larger images |
| Put the meta tags in the first few KB of the HTML | Several crawlers stop reading early |
| `og:image` must be a plain absolute HTTPS URL | No redirects, no query-signed CDN URLs for some crawlers |
| Serve a card for deleted content too | A shared link that 404s renders as a broken grey box |

Generate the card image from the content's own media. For a short, the poster
frame. For a post with no image, a branded template with the title drawn on
it, rendered once and cached.

## The hard part: deferred deep linking

"Open the store, then land on the right post after install" is **not**
supported natively by iOS or Android. The install breaks the chain.

**Firebase Dynamic Links is not an option.** Google shut it down in August
2025. Anything you read recommending it is out of date.

| Approach | Cost | Reliability |
| --- | --- | --- |
| **Branch.io** or **AppsFlyer OneLink** | Free tier, then paid | High. This is their whole product |
| Roll your own with a fingerprint match | Engineering time | Moderate. Degrades as platforms tighten privacy |
| **Skip it**: install, then open to the home feed | Free | Fine for a first release |

Self-rolled works like this: the share page records a short-lived token with
a coarse device fingerprint; on first launch the app asks the backend "was
there a pending link for something that looks like me in the last 30
minutes". iOS privacy changes have made the match weaker over time, and
clipboard-based variants now show a paste banner.

**Recommendation: skip deferred deep linking in the first release.** Send new
installs to the home feed. Add Branch later if you can measure that the drop
matters. It is one line in the share page when you do.

## URL design kills the slug problem

Make the id the identity and the slug decorative. Stack Overflow and Medium
both do this.

```
/p/7k2k9f/fally-ipupa-annonce-sa-tournee     resolves on 7k2k9f
/p/7k2k9f/anything-at-all                     same post
/p/7k2k9f                                     same post
```

| | 116 today | Warrior Fanbase |
| --- | --- | --- |
| URL identity | the slug | an immutable short id |
| Retitling | moves the URL, needs slug history and 302s | changes nothing |
| `content_slugs` table, backfill, redirect handlers | required | **not needed** |

This deletes the exact subsystem we built on 116 this session. Worth being
explicit: 116 needs slug history because Google ranks its slugs and the web
is its primary surface. Warrior Fanbase has no search ranking to protect, so
a stable opaque id is strictly better.

Keep the slug in the path anyway. It costs nothing, it makes a pasted link
readable, and because it is ignored on resolve it can never go stale.

## What `22` should have said

| Not needed | Still needed |
| --- | --- |
| Search ranking, canonical URLs, sitemaps | OG and Twitter card tags per shareable item |
| Server-rendered article bodies for crawlers | A share page per content type |
| Slug history, 302 and 410 redirect handling | A card for deleted content, so links degrade gracefully |
| A full web frontend | A thin Spring-rendered surface and two `.well-known` files |

So: a `share` slice inside `content`, one Thymeleaf template, two static
files, and card images generated from existing media. Call it one to two
weeks, not a frontend project.

## Flutter side, briefly

| Need | Package |
| --- | --- |
| Receive Universal and App Links | `app_links` |
| Associated Domains entitlement | Xcode capability, `applinks:warrior.app` |
| Android intent filter | `android:autoVerify="true"` in the manifest |
| Route the incoming URL | Your router, matching `/p/{id}` |

Test both platforms on a real device against the live domain. Neither
Universal Links nor App Links work from a simulator against localhost, and
both cache the association file, so a wrong first deploy can take an app
reinstall to clear.

# RITE Static Preview — Frontend Structure

Product Owner TL;DR: The static preview (`docs/`, no longer published since 2026-12-26) is a
vanilla-JavaScript, no-build single-page app. Its logic lives in six ES modules under
`docs/js/`, each with one responsibility, loaded by a small `docs/app.js` entry point.
`docs/index.html` loads `app.js` as `<script type="module">` — the browser resolves the
`import`/`export` graph natively; there is no bundler or build step.

## Module map

| Module | Responsibility | Exports other modules use |
|---|---|---|
| `docs/js/state.js` | The single shared, mutable `state` object (current view, loaded content, account/session fields, in-progress form drafts). No logic. | `state` |
| `docs/js/i18n.js` | The bilingual (`en`/`es`) copy dictionary and the `t(path)` / `localize(value)` lookup helpers. | `copy`, `t`, `localize` |
| `docs/js/content.js` | Static reference data (`schools`, `palette`) and the seven `load*Content()` functions that fetch `docs/content/*.json` and the getters (`getStories`, `getResources`, etc.) that read them back out of `state`. | `loadAlumniContent`, `loadStoriesContent`, `loadResourcesContent`, `loadFaqContent`, `loadTimelineContent`, `loadImpactContent`, `loadProgramCycleContent`, `getStories`, `getResources`, `getFaqs`, `getMilestones`, `getImpactMetrics`, `getProgramPhases`, `getAudiences`, `filterByAudience`, `schools`, `palette` |
| `docs/js/account.js` | The mocked backend: `localStorage`-backed accounts/session/submissions, `mockApi` (submit profile/resource/support-interest), claim and memory draft shapes and validation, photo downscaling. Nothing here touches the DOM. | `initAccountState`, `currentAccount`, `mockApi`, account CRUD, claim/memory draft helpers, `StorageBudgetError`, `CLAIM_ROLES`, `MAX_PHOTOS_PER_MEMORY`, `MAX_MEMORIES_PER_MEMBER` |
| `docs/js/router.js` | View state transitions and the `#alumni/<id>` hash-routing for alumni profile deep links. | `setView`, `setAlumniProfile`, `applyHashRoute`, `isNavActive` |
| `docs/js/render.js` | Every `render*` function, DOM event binding (`bindEvents`/`bindAccountEvents`), and the alumni-profile helpers (role/year/band lookups, claim-candidate matching). The largest module — this is where "content rendering" genuinely lives, not an arbitrary split. Only `render()` is exported; everything else here is private to this module. | `render` |
| `docs/app.js` | Entry point `index.html` loads. Initializes account state, wires the `hashchange` listener, runs the first `render()`, then kicks off the seven content loads. ~25 lines. | — (not imported by anything) |

## Why this shape

- `state.js` has no dependencies so every other module can import the shared state object
  without creating an import cycle through it.
- `content.js` and `router.js` both call `render()` from inside async callbacks / event
  handlers (never at module-evaluation time), and `render.js` imports from both — this is a
  deliberate, safe circular import: ES modules resolve it because the call only happens after
  all modules have finished evaluating.
- `account.js` exposes `initAccountState()` instead of reading `localStorage` inline while the
  `state` object literal is being constructed (the original single-file version did this,
  relying on `state` not existing yet during its own literal's evaluation). `docs/app.js` calls
  it once, synchronously, before the first `render()` — same effective order, explicit instead
  of implicit.
- `render.js` stays one module instead of being split further (e.g. by page/view) because the
  audit that prompted this split named four real seams — nav, content rendering, audience
  routing, mock auth — not finer-grained ones; further slicing would have been a
  line-count-driven split, not a genuine one.

## Known gaps (inherited from the prior single-file version, not introduced here)

- No test suite exists for this code (constitution Principle XI — already declared, not new).
- No build step, type checking, or linter config exists for `docs/js/`.

## Source of truth

`docs/js/*.js` and `docs/app.js` are the source of truth. This document describes their current
structure; if the module boundaries change, update this file in the same change.

## ps-007: the real React site, and this preview's fate

ps-007 stood up a standalone React site (`src/Rite.Web`, Vite + React Router, no server-side
framework) that calls ps-006's live API (`src/Rite.Api`) for every non-account content surface —
history timeline, story archive, alumni directory and profiles, resources, FAQ, schools/clubs,
and impact metrics. It is the real production frontend per constitution Principle IX, reusing
this file's design-system tokens (`docs/styles.css`, copied into `src/Rite.Web/src/styles.css`)
and a trimmed copy of `docs/js/i18n.js`'s bilingual copy dictionary (`src/Rite.Web/src/copy.json`).
Its own hostname decision and the production API's base URL are recorded in
`src/Rite.Web/.env.production` and in ps-007's PR description.

**2026-12-26: `docs/` is no longer published (ps-016).** GitHub Pages and its workflow were removed once
the production site (now `rite-ict.org`) was live and complete. The folder stays as the API's content source. The
decisions below are how it got there.

**This folder's (`docs/`) fate, decided as part of ps-007:** kept live on GitHub Pages, scoped
down to a fallback for the account/login/registration/claim/memory-composer UI — the one piece
of the prior scope ps-007 explicitly left mocked and static. Every content surface's own mock
banner copy (`docs/js/i18n.js`'s `mock`/`liveSiteCta` keys, rendered by `renderMockBanner()` in
`docs/js/render.js`) says so and links to the production site, rather than this preview being
retired outright or redirected wholesale at that point — retiring it then would have removed the
only place to trial those still-mocked flows, with no replacement shipped in the same PS.
ps-015 (2026-11-18) ported that same mocked UI directly into `src/Rite.Web` too (not a real
backend — still the mocked `localStorage` model — see `src/Rite.Web/src/context/AccountContext.jsx`),
so `docs/` is no longer the only place to see it; retiring or redirecting `docs/` itself is
tracked separately as ps-016, which waits on ps-008 (production deployment) since `docs/` is
still the only thing actually live today.

2026-12-26: the earlier port had left out the preview's About, Participate and Community pages, its
home-page picture and audience cards, the club logo and the alumni photos. They are now in
`src/Rite.Web`: `src/components/SubNav.jsx` defines the three top-level sections and the pages in
each, and pictures live in `src/Rite.Web/public/assets/`. The Community page also shows
coordinator-approved memories (`GET /api/community/memories`), which had no page before.
`src/pages/publicPages.test.jsx` renders the public pages from the real `docs/content/*.json`, so a
page that reads a field the content doesn't have fails the tests. Two parts of the preview were
deliberately not carried over: the "Support RITE" form, which only pretended to send, and the offer
of training modules and scheduling tools that don't exist. `docs/content/` remains the API's content
source and must stay even when the preview is no longer published.

**2026-12-26: content is edited on the site, and the database owns it.** `docs/content/*.json` and
the wording in `src/Rite.Web/src/copy.json` are now only the starting point. When a new version
starts, `ContentSeeder` takes the files' version of every item that nobody has edited on the site,
adds new items, and leaves alone every item with a published or waiting change. So a correction in
the files reaches a running site, and never replaces someone's edit. The `/edit` page (`src/pages/ContentEditor.jsx`) covers every content surface plus page
text; `src/Rite.Api/Cms/ContentSchema.cs` lists what can be edited, and the page builds its forms
from it. Page text changed on the site is stored as the `site-text` surface and replaces the
built-in wording by id, so renaming an i18n key drops an edit made to it.

Editors (`Account.IsEditor`, granted by a coordinator on `/coordinator`) propose changes; a
coordinator publishes, rejects or undoes them (`src/Rite.Api/Cms/CmsEndpoints.cs`), which is how
Principles III and IV are met. `ContentChanges` keeps each item before and after, and a change is
refused if the item was changed since it was proposed. `TranslationChecks` records the exact wording
whose Spanish someone checked, so editing either language makes it unchecked again. Not covered:
uploading pictures and changing the order of entries.

**2026-12-26: members' message board** (`/board`, `src/Rite.Api/Board/BoardEndpoints.cs`,
`src/pages/Board.jsx` and `BoardTopic.jsx`). An account asks to join and a coordinator lets it in on
`/coordinator` (`Account.BoardAccess`); coordinators always have access. Nothing on the board is
public, so messages appear without review: Principle III covers public release, and member safety is
handled by reports (`BoardReports` keeps the wording as reported) and by coordinators removing
messages. A removed message can be restored and only coordinators can read it; a message deleted by
its author is erased. Members see names, never email addresses. Text only: no pictures or HTML.

The unread count comes from `BoardReads` (the last message read per person and topic) and
`src/context/BoardContext.jsx`, which asks again on each page change, once a minute, and when the
tab is looked at again. There are no email alerts: the site cannot send email.

**2026-12-26: feedback form** (`/feedback`, linked from the footer of every page;
`src/Rite.Api/Feedback/FeedbackEndpoints.cs`). Works without signing in. Messages go to a private
inbox for coordinators at `/feedback/inbox`, not to GitHub, because this repository is public. The
"Create GitHub issue" button only opens a filled-in GitHub page, without the sender's email, for a
coordinator to clean up and submit, so the server needs no GitHub key. The email address is
optional and nothing links a message to an account. Spam is held back by a limit per visitor and a
hidden field.

**2026-12-26: how-to guide** (`/guide`, `?for=teacher` and so on; `docs/content/guide.json`). A
content surface like the others, so it is edited on the site. Its steps name buttons by the id of
their wording, such as `{labels.signIn}`, and `src/lib/guide.js` fills in the current text, so a
renamed button is right in the guide too; a test checks that every id exists in both languages. The
pictures in `public/assets/guide` are screenshots with made-up people and have to be taken again
when a screen changes. The editor and coordinator parts are shown only to those roles to keep the
guide short, not because they are secret.

**2026-12-26: Training page** (`/training`, in the Community section): links to the guide for each
group, and the slides and handouts to download, from `public/assets/training/`.

ps-009 (2026-11-18) moved registration, sign-in, sign-out, and profile view/edit onto the real
API: `src/Rite.Api/Accounts/AccountEndpoints.cs` adds a persisted `Account` entity (email +
password hash, hashed via `Microsoft.AspNetCore.Identity.PasswordHasher<Account>`) and
`/api/account/register|login|logout|me` endpoints, authenticated with a simple cookie session
(`Microsoft.AspNetCore.Authentication.Cookies`) — deliberately not OpenID Connect, since
Principle IX no longer mandates a third-party identity provider (CAP-2026-003, relaxed for this
program's small, volunteer-run scale). `AccountContext.jsx` now calls that real API for identity
(`register`/`signIn`/`signOut`/`updateProfile`, each async) instead of reading/writing
`localStorage` for it. Claim-an-alumni-profile and memories/photos stayed a separate, later
increment at this point (`ps-017`, delivered below) — not yet real, still mocked and browser-local
in `src/Rite.Web/src/lib/account.js`'s claims/memories store, now keyed by the real account's email
rather than being the account record itself. `docs/`'s own copy of the whole account UI is
unaffected by any of this — it stays fully mocked until/unless `ps-016` retires it.

ps-010 (2026-11-18) adds coordinator-only account management on top of ps-009's accounts:
`GET /api/account/users` (list), `POST /api/account/users/{id}/deactivate`, and
`POST /api/account/users/{id}/reactivate`, all authorized against a new `Account.IsCoordinator`
boolean — deliberately **not** the existing `Role` field, which is free-text and self-editable via
`RegisterRequest`/`UpdateProfileRequest`, so authorizing against it would let any registered user
self-promote by setting their own profile's role to "coordinator". `IsCoordinator` is never bound
from a public request body; the only way to set it is the server-console command
`Rite.Api.exe make-coordinator <email>` (`src/Rite.Api/Accounts/AccountCommands.cs`, see
`deployment.md`). A deactivated account can neither sign in (`LoginAsync`) nor use an existing
session (`CurrentAccountAsync` now filters on `IsActive`, so deactivation takes effect
immediately, not only on next sign-in) — verified end to end, including that an already-live
session is cut off without waiting for a new login. `src/Rite.Web`'s `/coordinator` page (linked
from `Header.jsx` only when `account.isCoordinator`) lists every account and lets a coordinator
toggle deactivate/reactivate.

ps-017 (2026-11-19) moves claim-an-alumni-profile and memory/photo submission off the
`localStorage` mock onto the real API, for the signed-in account's own data only — the
review/approve workflow stays a separate later increment. `src/Rite.Api/Data/AlumniClaim.cs` adds
one claim per account (`GET/PUT/DELETE /api/account/claim`); `src/Rite.Api/Data/Memory.cs` adds up
to 10 memories per account, each with up to 3 photos
(`GET/POST/PUT/DELETE /api/account/memories[/{id}]`). Photo bytes live on disk under
`MediaStorage`'s configurable root (constitution Principle X — VM filesystem, SQLite-managed
metadata; `MediaStorage:Root` config, defaulting to `media/` next to the API, overridden to an
isolated temp directory in tests), streamed back via
`GET /api/account/memories/{id}/photos/{photoId}`; only JPEG data URLs are accepted, matching what
`src/Rite.Web/src/lib/account.js`'s `downscalePhoto` already produces client-side. `AccountContext.jsx`
now fetches claim/memories from the API on sign-in instead of reading `localStorage`, and the
account page's former "sign out and clear browser data" button was removed — there's no more
browser-only claim/memory data for it to clear. `docs/`'s own copy of the account UI, and `ps-016`'s
retirement of it, are both unaffected.

ps-018 (2026-11-21) implements constitution Principle III (editor/administrator review before
public release) for claims and memories, the gap ps-017 explicitly left open. `AlumniClaim` and
`Memory` each gain a `Status` (`ReviewStatus`: Pending/Approved/Rejected, starting and resetting to
Pending on every save — an edit to a previously-reviewed item must not keep a stale outcome) and a
nullable `RejectionReason`, both returned to the submitter via the existing `GET/PUT
/api/account/claim` and `/api/account/memories` responses. A new coordinator-only surface,
`src/Rite.Api/Accounts/ReviewEndpoints.cs` (`GET /api/review/claims|memories`, `POST
/api/review/{claims|memories}/{id}/approve|reject`), reuses ps-010's `IsCoordinator` authorization
pattern rather than a separate "editor" role; `reject` requires a non-blank `Reason`. Approved
content needed a real public surface, which didn't exist: the static `/api/alumni` and `/api/stories`
(seeded from `docs/content/*.json`) are unrelated to these tables, so — a developer decision made
explicit during specify rather than assumed — a new, standalone, anonymous
`src/Rite.Api/Community/CommunityEndpoints.cs` (`GET /api/community/claims|memories`, `GET
/api/community/memories/{id}/photos/{photoId}`) exposes only `Status == Approved` rows, filtered
server-side, with no `AccountId`/email/account field in any response. `src/Rite.Web`'s `/coordinator`
page (`Coordinator.jsx`) adds a review-queue section below the existing user-management table;
`Account.jsx`'s claim/memory badges now read the real status (pending/approved/rejected, the last
showing the coordinator's `RejectionReason`) instead of always showing "Pending review" regardless
of outcome.

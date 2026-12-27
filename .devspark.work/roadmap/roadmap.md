# Roadmap: RITE Community Archive and Storytelling Platform

## Direction

RITE builds awareness of an active teacher exchange, connects the people who make it possible,
and helps them learn from one another. It serves teachers, host families, Rotary leaders,
coordinators, and school administrators (`.knowledge/governance/constitution.md` Principle V),
with anonymous visitors able to read approved public content. The mission statement above is
the product owner's ratified 2026-11-15 direction (awareness-first, replacing the prior "living
archive" framing) — see Themes, Mission & Identity Alignment.

## Current Baseline

- **Shipped**: the production site is live at `rite-ict.org`. The static preview in `docs/` is no
  longer published (ps-016); `docs/content/` remains the source of the shipped content
  (`.knowledge/governance/constitution.md`, "Additional Constraints"; `docs/README.md`).
- **Frontend structure**: the static preview's client code was split from a single
  2,582-line `docs/app.js` into six responsibility-scoped ES modules under `docs/js/`
  (commit `2a8fab1`), documented in `.knowledge/architecture/site-frontend.md`.
- **Content model**: bilingual `docs/content/*.json` (English/Spanish), with matched `en`/`es`
  key counts confirmed clean across every content file in the 2026-11-15 site audit
  (`.devspark.work/audit/2026-11-15_results.md`).
- **Built and live**: the production architecture — ASP.NET Core MVC/Web API + SQLite
  (`src/Rite.Api`, ps-006) and a standalone React site (`src/Rite.Web`, ps-007), per constitution
  Principle IX — is real, tested, and live since 2026-12-26 at `rite-ict.org`. Hosting is an existing VM per
  Principle X (amended 2026-11-16, v1.2.0; see Decisions): `src/Rite.Api` serves both the API and
  `src/Rite.Web`'s production build from one origin, `rite-ict.org` (combined-hosting
  decision, 2026-11-17 — see Decisions; supersedes ps-007's original two-hostname choice), media
  stored VM-local unless a dedicated object-storage need is identified later. **Deployment was
  deliberately deferred until then**: the developer set the deployment MVP bar at full, real account
  functionality live on the API — registration/login (ps-009), user management (ps-010), real
  claims/memories (ps-017), and the review/approve workflow (ps-018) — rather than deploying the
  content-only platform ps-006/ps-007 already deliver (2026-11-18 — see Decisions). `ps-008`
  depended on all four. ps-009 delivered 2026-11-18 (real cookie-session register/login/logout/
  profile in `src/Rite.Api`, replacing the mocked `localStorage` identity in `src/Rite.Web`),
  ps-010 delivered 2026-11-18 (coordinator-only account listing/deactivation, authorized against
  a new `IsCoordinator` boolean kept deliberately separate from the self-editable `Role` field),
  ps-017 delivered 2026-11-19 (real claim and memory/photo persistence, replacing the
  `localStorage` mock for that data too), and ps-018 delivered 2026-11-21 (coordinator review
  queue and approve/reject for claims/memories, plus a new public `/api/community/*` surface for
  approved content — Principle III's first real implementation) — every item `ps-008` depends on
  was delivered before the launch.
- **Known gaps**: a single contributor accounts for 100% of commit history — bus factor 1
  (`.devspark.work/audit/commit-audit-2026-11-15.md`), tracked as an accepted risk (see
  Decisions). Test coverage and a CI gate were the other known gap (Principle XI, `adopting`)
  until ps-005 delivered them 2026-11-16. ps-006 and ps-007 delivered a deployable API and React
  site, both deployed to an existing Windows VM and
  reachable at the single hostname `rite-ict.org`, the API's SQLite database at
  `C:\websites\rite\` (see Decisions), not the Azure Web App/Linux path ps-006 was originally
  written against.

## Themes

1. **Mission & Identity Alignment** — apply the ratified mission statement to the constitution
   itself (Principles I and II), and close the remaining open items from that review: Spanish
   translations of any newly ratified copy, and the stakeholder one-pager that review deferred
   to a follow-up implementation feature.
   - [ps-001: Apply ratified mission statement to the constitution](specs/complete/ps-001-amend-constitution-mission.md)
2. **Production Platform Foundation** — stand up the real ASP.NET Core + SQLite + React stack
   (constitution Principle IX); migrate the `docs/` content model and the mocked
   localStorage-backed registration/login/profiles into it for real.
   - ~~[ps-002: Stand up the production platform foundation](specs/complete/ps-002-platform-foundation.md)~~
     — dropped 2026-11-16, oversized; decomposed into ps-006 and ps-007 below.
   - [ps-006: Stand up the ASP.NET Core Web API and SQLite database](specs/complete/ps-006-platform-api.md)
     (delivered 2026-11-16; live on the existing VM at `rite-ict.org` since
     2026-12-26, see Decisions)
   - [ps-007: Stand up the standalone React site on the new API](specs/complete/ps-007-platform-react-site.md)
     (delivered 2026-11-17; live on the existing VM, combined with the API under
     `rite-ict.org`, since 2026-12-26, see Decisions)
   - [ps-009: Real registration and login for a small user base](specs/complete/ps-009-real-registration-login.md)
     (delivered 2026-11-18)
   - [ps-010: User management on the API](specs/complete/ps-010-user-management-api.md)
     (delivered 2026-11-18)
   - [ps-015: Port the mocked account UI into the React site](specs/complete/ps-015-account-ui-in-react-site.md)
     (delivered 2026-11-18)
   - [ps-017: Move claim and memories onto real accounts](specs/complete/ps-017-claim-memories-on-real-accounts.md)
     (delivered 2026-11-19)
   - [ps-018: Editor/administrator review-and-approve workflow for claims and memories](specs/complete/ps-018-review-approve-claims-memories.md)
     (delivered 2026-11-21)
   - [ps-008: Deploy the production platform to the existing VM](specs/complete/ps-008-deploy-to-vm.md)
     (delivered 2026-12-26)
   - [ps-016: Retire or redirect docs/ once the production stack is live](specs/complete/ps-016-retire-docs-preview.md)
     (delivered 2026-12-26)
3. **Content & Community Depth** — video oral history archive, school-specific pages, automated
   notifications for new community stories.
   - [ps-003: School and club profile pages](specs/complete/ps-003-school-club-pages.md)
     (delivered 2026-11-17)
   - [ps-011: Video oral history archive](specs/ps-011-video-oral-history-archive.md)
   - [ps-012: Automated new-story notifications](specs/ps-012-new-story-notifications.md)
4. **Engagement & Insight** — automated host-family matching, participant dashboards,
   interactive impact reporting maps.
   - [ps-004: Participant dashboards](specs/complete/ps-004-participant-dashboards.md)
     (delivered 2026-11-17)
   - [ps-013: Automated host-family matching](specs/ps-013-host-family-matching.md) (depends on ps-009)
   - [ps-014: Interactive impact reporting maps](specs/ps-014-impact-reporting-maps.md)
5. **Quality & Sustainability** — establish real test coverage and a CI gate (delivered by
   ps-005); address the bus-factor-of-1 risk named in the 2026-11-15 commit audit (still open).
   - [ps-005: Establish test coverage and a CI gate](specs/complete/ps-005-test-coverage-ci.md)

`ps-001` through `ps-018` are the Prospective Specs recorded so far (ps-002 dropped and replaced by
ps-006/ps-007; see Decisions) — each a right-sized increment under its theme. Every outcome
originally named in Themes 2–4 now has a recorded Prospective Spec (delivered, or proposed and
awaiting its dependency). Theme 1's two deferred follow-ups (Spanish translation of the ratified
mission copy, and a stakeholder one-pager) remain deliberately uncaptured — neither has a clear
enough outcome yet to right-size (see Decisions). Every item in Theme 2 is now
delivered or dropped.
Add another PS with `/devspark-roadmap add a Prospective Spec for <outcome>`.

## Decisions

- **2026-11-15** — Roadmap established with the Direction and five Themes above, as proposed
  and approved by the product owner in this session. Basis: the ratified 2026-11-15 mission
  statement, the constitution's existing Phase 1–3 roadmap sketch, and the gaps surfaced by the
  same day's site audit and commit audit.
- **2026-11-15** — The bus-factor-of-1 risk named in the 2026-11-15 commit audit is tracked here
  as an accepted, known risk for this volunteer-run program, not as a Prospective Spec: it is not
  an application capability to deliver. Revisit explicitly (a documented handoff path, or a second
  active contributor) rather than leaving it implicit indefinitely.
- **2026-11-16** — ps-002 failed the right-sizing test: it bundled the API+database, the React
  UI, and deciding `docs/`'s fate into one PS. Developer-approved decomposition: ps-002 marked
  `dropped`; ps-006 (API + database) and ps-007 (React site, depends on ps-006) carry the outcome
  forward as separately shippable increments.
- **2026-11-16** — ps-006 closed out as `complete` even though its own Completion Expectations
  named live Azure deployment as the bar: the API, database, and tests are real and merged, but no
  Azure Web App has been provisioned and the deploy workflow has never been run. Developer-approved
  at closeout: track actual deployment as an open follow-up here rather than reopening ps-006 or
  blocking ps-007 on it.
- **2026-11-16** — Deployment target changed from Azure (constitution Principle X) to an existing
  VM: the API ships to that VM, reachable at `rite.makeboldspark.com`. Developer-stated direction.
  ps-006's and ps-007's Azure-specific text (deploy workflow, Completion Expectations) is now
  superseded by this decision; ps-007 updated to match. The React site's own hostname on that VM
  is still undecided — part of ps-007's own scope. Constitution Principle X amended to match the
  same day (CAP-2026-002, v1.1.0 → v1.2.0, `.archive/2026-11-16/governance/CAP-2026-002.md`):
  retitled "X. Hosting Direction," no longer names Azure.
- **2026-11-16** — The VM is a Windows host: the SQLite database will live at `C:\websites\rite\`
  on it. Developer-stated direction. This supersedes ps-006's own assumption (its PR #10
  description reasoned about the Linux/Azure App Service default content-root-relative path,
  `{ContentRootPath}/rite.db`) — whichever PS first actually deploys the API must point it at
  `C:\websites\rite\` instead, not the path ps-006 shipped with.
- **2026-11-17** — ps-007 closed out as `complete` on the same basis as ps-006: its Completion
  Expectations named live VM deployment as the bar, but the React site, tests, and the `docs/`
  fate decision are real and merged while actual deployment did not happen in that PR (no VM
  access from that session). Developer-approved at closeout, consistent with the ps-006
  precedent: track deployment as an open follow-up here rather than reopening ps-007.
- **2026-11-17** — ps-007 chose `rite-app.makeboldspark.com` as the React site's hostname
  (alongside the API's `rite.makeboldspark.com`), and decided `docs/`'s fate: kept live rather
  than retired or redirected, but rescoped to the one piece of functionality this PS doesn't
  replace — the still-mocked account/login/claim flow — with a banner linking everything else to
  the production site. Both recorded in PR #11 and reflected in the Current Baseline above.
- **2026-11-17** — ps-004's "Current Reality" was stale by the time it was picked up: it said no
  consolidated dashboard existed, but `docs/js/render.js`'s `account` view already combined claim
  status, memories, and the profile-edit form on one page (predates this PS). Developer-confirmed
  at specify time: the real gap, and the actual increment delivered, was a status *summary*
  (claim status, memory count, profile completeness) at the top of that existing page — not a new
  page built from scratch.
- **2026-11-17** — With ps-001–ps-007 all complete or dropped and the roadmap's `UNBLOCKED` list
  empty, the developer chose the next two Prospective Specs over the other deferred outcomes
  (Theme 3's video archive/notifications, Theme 4's host-family matching/impact maps): ps-008
  (deploy the already-built API and React site to the existing VM, closing the open follow-up
  tracked since ps-006/ps-007) and ps-009 (a real, deliberately simple registration/login system,
  sized to RITE's small user base — the one piece of Theme 2's original scope ps-006/ps-007 never
  took on). Both recorded as `proposed`, independent of each other.
- **2026-11-17** — Recorded every remaining outcome named in Themes 2–4 as its own Prospective
  Spec, at the developer's request, so nothing is left as unstructured prose: ps-010 (user
  management on the API, depends on ps-009), ps-011 (video oral history archive), ps-012
  (automated new-story notifications, scoped to a fixed coordinator list rather than per-visitor
  subscriptions so it doesn't need ps-009), ps-013 (automated host-family matching, depends on
  ps-009 — real identifiable accounts are a prerequisite for a match to mean anything), and ps-014
  (interactive impact reporting maps). All `proposed`; every Theme 2–4 outcome now has a PS.
- **2026-11-17** — Superseding ps-007's two-hostname choice: `src/Rite.Api` now serves
  `src/Rite.Web`'s production build directly from the same origin (`UseDefaultFiles` /
  `UseStaticFiles` / `MapFallbackToFile`, with an explicit `/api/{**catchall}` 404 so an unknown
  API path can't fall through to the SPA), under one hostname, `rite.makeboldspark.com` —
  `rite-app.makeboldspark.com` is dropped. Developer-stated direction, chosen over keeping two
  hostnames and over hosting the React site on GitHub Pages (both considered and rejected: two
  hostnames keeps CORS; GitHub Pages would need a constitution amendment to Principle X and a
  second repo or a repointed Pages deployment for its own custom domain). Consequences: the CORS
  policy is removed (same-origin now); both `.env.development` and `.env.production` set
  `VITE_API_BASE_URL` empty so the SPA calls relative `/api/*` paths everywhere, with
  `vite.config.js` proxying `/api` to the local API in development so no CORS is needed there
  either; `docs/js/render.js`'s production-site link now points at `rite.makeboldspark.com`.
  `ps-008` updated to match; `ps-009`–`ps-014` are unaffected (none named the dropped hostname).
- **2026-11-18** — Recorded ps-015: the developer asked to update the stale `MockBanner` on
  `src/Rite.Web` (still saying account/login/registration only live on `docs/`), and chose
  porting the existing mocked UI into `src/Rite.Web` over the two other options raised (building
  the real backend now — that stays ps-009, not started; or just rewording the banner with no
  functional change). `docs/`'s own copy of the UI is left as-is; whether to retire or migrate it
  now that `src/Rite.Web` has its own is a separate, not-yet-made decision.
- **2026-11-18** — Asked "should we retire or redirect `docs/` now?" after ps-015 shipped;
  recommended waiting until ps-008 (VM deployment) ships and is verified live, since `docs/` is
  currently the *only* publicly reachable surface — retiring it sooner would leave nothing public
  at all. Recorded as ps-016, depending on ps-008.
- **2026-11-18** — Reviewing the roadmap for uncaptured scope (`/devspark-roadmap create ps-* for
  remaining scope`) surfaced two findings outside this command's own authority, reported to the
  developer rather than silently fixed or folded into a PS: (1) ps-009's planned auth (simple
  credential/magic-link, explicitly no SSO/third-party identity provider) conflicts with
  constitution Principle IX (NON-NEGOTIABLE), which mandates OpenID Connect with Auth0 as an
  example provider — needs resolving (fix ps-009, or amend the principle) before ps-009 starts,
  not a PS itself. (2) Principle XI's title ("Testing and CI Are Not Yet Established," `adopting`)
  and body are stale against ps-005's 2026-11-16 delivery of exactly that — a constitution
  correction via `/devspark-evolve-constitution`, not a PS. Theme 1's two deferred follow-ups
  (Spanish translation of the ratified mission copy — unclear which copy, since the ratified text
  only lives in the English-only constitution, not any user-facing page; and a stakeholder
  one-pager — unclear audience/format) were left uncaptured rather than given a guessed-at scope;
  see the note after the Themes list above.
- **2026-11-18** — Resolved both constitution findings from the same review, via
  `/devspark-evolve-constitution` + `/devspark-constitution` (constitution bumped 1.2.0 → 1.3.0):
  Principle IX's authentication mandate relaxed (CAP-2026-003) — OpenID Connect/Auth0 is no
  longer required, so ps-009 proceeds as already scoped (simple credential/magic-link auth), with
  OpenID Connect adopted later only if a concrete need justifies it. Principle XI corrected
  (CAP-2026-004) — retitled "Test Coverage and CI Are Established," status `adopting` →
  `enforced`, describing the real, already-delivered practice instead of a gap ps-005 closed two
  days before this principle's text was written. Developer approved both in-session
  (`/devspark-roadmap`'s own finding); 14-day review waived, same as CAP-2026-002's precedent.
- **2026-11-18** — Asked which PS(s) get to an API-driven account UI; `ps-009`'s own scope
  already excludes claim and memories ("separate, larger outcomes that can follow once real
  accounts exist"), leaving a real gap after `ps-009` ships: claim/memories would stay
  `localStorage`-only with nothing tracking the follow-up. Recorded as `ps-017`, depending on
  `ps-009`.
- **2026-11-18** — Asked for the review/approve workflow `ps-017` itself named as out of scope
  (constitution Principle III: "Editors or administrators review submissions... before public
  release or directory access" — NON-NEGOTIABLE, not yet implemented anywhere). Recorded as
  `ps-018`, depending on `ps-017` (something real to review) and `ps-010` (reuses its
  coordinator/leader authorization pattern rather than inventing a separate "editor" role).
- **2026-11-18** — Developer-stated direction: defer VM deployment (`ps-008`) until full real
  account functionality is live on the API — the deployment MVP is no longer "the content-only
  platform `ps-006`/`ps-007` already deliver," but that platform plus real registration/login
  (`ps-009`), user management (`ps-010`), real claims/memories (`ps-017`), and the
  editor/administrator review-and-approve workflow (`ps-018`). Asked whether `ps-018` specifically
  belongs in that bar or could follow deployment as a fast-follow; developer chose to include it,
  consistent with constitution Principle III (NON-NEGOTIABLE) — launching with real claims/memories
  but no review-and-approve path would mean account functionality ships incomplete from a user's
  perspective, not actually "full." `ps-008`'s `depends_on` updated from `[ps-006, ps-007]` to
  `[ps-006, ps-007, ps-009, ps-010, ps-017, ps-018]` (`order` 30 → 50, after that whole chain); its
  own scope (deploy mechanics) is unchanged — only when it can start moved. This removes `ps-008`
  from the currently-unblocked set; `ps-009` is now the critical-path item that unblocks everything
  else in this theme in turn.
- **2026-11-18** — Delivered ps-009 (PR #19): real cookie-session registration/login/logout/
  profile in `src/Rite.Api`, replacing `src/Rite.Web`'s mocked `localStorage` identity (ps-015's
  claim/memories store stays mocked, now keyed by the real account's email). PR review (standard
  process, not waived) found one blocking finding — a login-timing side channel that could
  enumerate registered emails — plus two non-blocking ones; all three fixed and the developer
  personally verified each fix in chat (the reviewing AI session couldn't serve as an independent
  evaluator of its own remediation). `ps-010` and `ps-017` are now unblocked; `ps-008` still waits
  on `ps-010`, `ps-017`, and `ps-018` too.
- **2026-11-18** — Delivered ps-010 (PR #20): coordinator-only account listing and
  deactivation/reactivation in `src/Rite.Api`/`src/Rite.Web`. During specify, investigation found
  the spec's own suggestion to reuse ps-009's `Role` field for authorization would let any
  registered user self-promote (`Role` is free-text and self-editable); the developer chose a new
  `Account.IsCoordinator` boolean, never bound from any public request DTO, set only by a direct
  database edit. PR review found one blocking finding — a code comment pointing at the ephemeral
  `.devspark.work/` planning bundle — fixed and the developer personally verified it in chat (same
  independent-evaluator limit as ps-009's review). `ps-017` is now unblocked; `ps-008` still waits
  on `ps-017` and `ps-018`.
- **2026-11-19** — Delivered ps-017 (PR #21): claim-an-alumni-profile and memory/photo sharing
  move from `src/Rite.Web`'s `localStorage` mock onto real per-account persistence in
  `src/Rite.Api`, with photo bytes stored on the filesystem per constitution Principle X. PR
  review (standard process) found no blocking findings, including after a deliberate P0-depth
  check for IDOR and path traversal in the new file-handling endpoints (neither held up — every
  query scopes to the caller's own account, and GUID route constraints keep attacker-controlled
  strings out of filesystem paths). `ps-008` now waits only on `ps-018`.
- **2026-11-21** — Delivered ps-018 (PR #22): a coordinator-only review queue and approve/reject
  workflow for pending `AlumniClaim`/`Memory` rows, the first real implementation of constitution
  Principle III. At specify time, verified this PS's own "visible in the public alumni
  directory/story archive" language against the repository: `/api/alumni` and `/api/stories` are
  static, seeded from `docs/content/*.json`, with no connection to the real claim/memory tables
  `ps-017` added — nothing today could make an approved item "publicly visible" at all. Developer
  chose a new, standalone, anonymous public surface (`/api/community/claims|memories`, approved-only)
  over merging into those existing static endpoints, which stay untouched; that merge remains a
  distinct, not-yet-made decision for a later PS if ever wanted. 83/83 backend and 78/78 frontend
  tests pass; EN/ES i18n parity holds at 163/163. Verified live end to end in the browser against the
  real API: a coordinator approved a pending claim, the submitter's own account immediately showed
  "Approved," and the approved claim appeared on `/api/community/claims` with no account identifiers,
  while a still-pending memory correctly stayed private. `ps-008` now has every dependency
  (`ps-006`, `ps-007`, `ps-009`, `ps-010`, `ps-017`, `ps-018`) delivered — fully unblocked.
- **2026-12-26** — The site moved to the program's own domain, `rite-ict.org`. The first address,
  `rite.makeboldspark.com`, redirects to the same page there. Earlier entries keep the address that
  was current when they were written. Constitution Principle X and its
  "Current shipped surface" amended to match (CAP-2026-005, CAP-2026-006, v1.3.0 → v1.3.1).

## Delivered

- **2026-12-26** — [ps-008: Deploy the production platform to the existing VM](specs/complete/ps-008-deploy-to-vm.md).
  The API and React site run as one application on the existing VM, installed from a package built by
  `.github/workflows/publish-rite-api-package.yml` or `scripts/publish-rite-api.ps1`; the runbook is
  `.knowledge/architecture/deployment.md`. Verified from outside the VM at `rite-ict.org`: health
  check, API, every public page, deep links, and private routes refusing anonymous visitors. Account
  flows were exercised end to end against the same package before installing, not on the live site.
  Delivered via
  [#15](https://github.com/West-Wichita-Rotary-Club/rite/pull/15),
  [#16](https://github.com/West-Wichita-Rotary-Club/rite/pull/16),
  [#17](https://github.com/West-Wichita-Rotary-Club/rite/pull/17) and
  [#23](https://github.com/West-Wichita-Rotary-Club/rite/pull/23).
- **2026-12-26** — [ps-016: Retire or redirect docs/ once the production stack is live](specs/complete/ps-016-retire-docs-preview.md).
  Retired rather than redirected: GitHub Pages and its workflow were removed after the preview's
  missing pages were carried over to the production site, and the old preview address returns 404.
  `docs/content/` stays as the API's content source. Delivered via
  [West-Wichita-Rotary-Club/rite#24](https://github.com/West-Wichita-Rotary-Club/rite/pull/24).
- **2026-11-21** — [ps-018: Editor/administrator review-and-approve workflow for claims and memories](specs/complete/ps-018-review-approve-claims-memories.md).
  Adds `Status` (Pending/Approved/Rejected, resetting to Pending on every save) and
  `RejectionReason` to `AlumniClaim`/`Memory`; a coordinator-only review queue
  (`GET /api/review/claims|memories`, `POST /api/review/{claims|memories}/{id}/approve|reject`,
  reusing `ps-010`'s `IsCoordinator` authorization) in `src/Rite.Api/Accounts/ReviewEndpoints.cs`;
  and a new standalone, anonymous public surface (`GET /api/community/claims|memories`,
  `GET /api/community/memories/{id}/photos/{photoId}`, approved-only, no account identifiers) in
  `src/Rite.Api/Community/CommunityEndpoints.cs` — the existing static `/api/alumni`/`/api/stories`
  stay untouched. `src/Rite.Web`'s `/coordinator` page gets an approve/reject queue; `Account.jsx`
  now shows the real review status and rejection reason instead of an unconditional "pending
  review" badge. 83/83 backend and 78/78 frontend tests pass; EN/ES i18n parity holds at 163/163.
  Verified live end to end in the browser against the real API. Delivered via
  [West-Wichita-Rotary-Club/rite#22](https://github.com/West-Wichita-Rotary-Club/rite/pull/22).
- **2026-11-19** — [ps-017: Move claim and memories onto real accounts](specs/complete/ps-017-claim-memories-on-real-accounts.md).
  Adds a real `AlumniClaim` (one per account) and `Memory` (up to 10 per account, up to 3 photos
  each) to `src/Rite.Api`, replacing `src/Rite.Web/src/lib/account.js`'s `localStorage` mock for
  that data. New endpoints: `GET/PUT/DELETE /api/account/claim`,
  `GET/POST/PUT/DELETE /api/account/memories[/{id}]`, and
  `GET /api/account/memories/{id}/photos/{photoId}`, all scoped to the signed-in account's own
  data. Photo bytes live on disk via a new `MediaStorage` service (constitution Principle X — VM
  filesystem, SQLite-managed metadata). The now-meaningless "sign out and clear browser data"
  button was removed from `/account`, and three "stays in this browser" copy strings left accurate
  by ps-009/ps-015 were corrected. 62/62 backend tests pass (18 new) and 71/71 frontend tests pass;
  EN/ES i18n parity holds at 149/149. Verified live in the browser against the real API (confirmed
  via network tab, not mocks): a submitted claim survives a page reload, and memory sharing/
  deletion both round-trip through the server. The review/approve workflow for submitted claims
  and memories is a separate, later increment (ps-018). Delivered via
  [West-Wichita-Rotary-Club/rite#21](https://github.com/West-Wichita-Rotary-Club/rite/pull/21).
- **2026-11-18** — [ps-010: User management on the API](specs/complete/ps-010-user-management-api.md).
  Adds coordinator-only `GET /api/account/users` (list), `POST /api/account/users/{id}/deactivate`,
  and `/reactivate` to `src/Rite.Api`, authorized against a new `Account.IsCoordinator` boolean —
  deliberately not the existing self-declared `Role` field, which any registered user can set to
  "coordinator" with no server-side restriction. `IsCoordinator` is never bound from a public
  request body; the only way to set it today is a direct database edit. Deactivation revokes an
  already-live session immediately (not just on next sign-in) and reuses ps-009's timing-safe
  dummy-hash check so deactivation status can't leak via login latency either. 44/44 backend +
  68/68 frontend tests pass; EN/ES i18n parity holds at 151/151. Verified live in the browser,
  including that self-promotion via the `Role` dropdown does **not** grant `/coordinator` access.
  Delivered via [West-Wichita-Rotary-Club/rite#20](https://github.com/West-Wichita-Rotary-Club/rite/pull/20).
- **2026-11-18** — [ps-009: Real registration and login for a small user base](specs/complete/ps-009-real-registration-login.md).
  Adds a persisted `Account` entity and `/api/account/register|login|logout|me` endpoints to
  `src/Rite.Api` (cookie session, `PasswordHasher` for hashing — no SSO, per constitution
  Principle IX as relaxed by CAP-2026-003), and wires `src/Rite.Web`'s `AccountContext.jsx` to
  call them instead of `localStorage`. Claim and memories stay exactly where ps-015 left them —
  the same mocked, browser-local model, now keyed by the real account's email. Login never
  distinguishes an unknown email from a wrong password, so the API can't be used to enumerate
  registered accounts. 35/35 backend + 62/62 frontend tests pass; EN/ES i18n parity holds at
  136/136. Verified end to end in the browser (register, duplicate-email rejection, wrong/right
  password, profile-edit persistence across reload, sign-out redirect). Delivered via
  [West-Wichita-Rotary-Club/rite#19](https://github.com/West-Wichita-Rotary-Club/rite/pull/19).
- **2026-11-18** — [ps-015: Port the mocked account UI into the React site](specs/complete/ps-015-account-ui-in-react-site.md).
  `src/Rite.Web` now has its own register/login/account (claim + memories + profile) UI at
  `/register`, `/login`, and `/account`, reusing `docs/js/account.js`'s mocked, browser-local
  `localStorage` model; `MockBanner` is removed. Claim matching queries real `/api/alumni` data
  live. EN/ES i18n parity holds at 131/131 keys; 54/54 `src/Rite.Web` tests pass. Verified end to
  end in the browser against the real API. `docs/`'s own copy of this UI is left as-is — retiring
  or migrating it is a separate, not-yet-made decision. Delivered via
  [West-Wichita-Rotary-Club/rite#18](https://github.com/West-Wichita-Rotary-Club/rite/pull/18).
- **2026-11-16** — [ps-001: Apply ratified mission statement to the constitution](specs/complete/ps-001-amend-constitution-mission.md).
  Constitution bumped 1.0.0 → 1.1.0; Principles I and II now match the ratified mission
  statement, pending-amendment note removed. Delivered via
  [West-Wichita-Rotary-Club/rite#8](https://github.com/West-Wichita-Rotary-Club/rite/pull/8).
- **2026-11-16** — [ps-005: Establish test coverage and a CI gate](specs/complete/ps-005-test-coverage-ci.md).
  A 25-test suite now covers `docs/js` (state, i18n, content, account, router) via Node's
  built-in test runner, plus a lint script; a new GitHub Actions workflow runs both on every
  pull request and is a required status check on `main`. `render.js` and the DOM-touching
  router functions are left for a future increment. Delivered via
  [West-Wichita-Rotary-Club/rite#9](https://github.com/West-Wichita-Rotary-Club/rite/pull/9).
- **2026-11-16** — [ps-006: Stand up the ASP.NET Core Web API and SQLite database](specs/complete/ps-006-platform-api.md).
  A real ASP.NET Core + EF Core/SQLite API now serves all eight content surfaces (timeline,
  stories, alumni, resources, FAQ, impact, program-cycle, schools, plus `/health`) as bilingual
  JSON, seeded from `docs/content/*.json` on every startup; 21/21 tests pass and a new `api-test`
  CI job builds and tests it on every PR. `docs/` remains the untouched, deployed site. Actual
  deployment did not happen in this PR and is an open follow-up, not a blocker on ps-007 — the
  target has since moved to an existing VM at `rite.makeboldspark.com` (see Decisions). Delivered
  via
  [West-Wichita-Rotary-Club/rite#10](https://github.com/West-Wichita-Rotary-Club/rite/pull/10).
- **2026-11-17** — [ps-007: Stand up the standalone React site on the new API](specs/complete/ps-007-platform-react-site.md).
  A real React site (`src/Rite.Web`, Vite + React Router) now serves all seven non-account
  content surfaces (history timeline, story archive, alumni directory, resources, FAQ,
  school/club profiles, impact metrics) from `src/Rite.Api` instead of static JSON fetches,
  bilingual EN/ES, reusing the West Wichita Rotary design-system tokens; 15/15 tests pass plus a
  production build. `docs/` stays live, rescoped to the still-mocked account UI with a banner to
  production. Hostname chosen: `rite-app.makeboldspark.com`. Actual VM deployment is an open
  follow-up (see Decisions), not a blocker. Delivered via
  [West-Wichita-Rotary-Club/rite#11](https://github.com/West-Wichita-Rotary-Club/rite/pull/11).
- **2026-11-16** — [ps-002: Stand up the production platform foundation](specs/complete/ps-002-platform-foundation.md)
  — dropped, oversized; never delivered. Replaced by
  [ps-006](specs/complete/ps-006-platform-api.md) and
  [ps-007](specs/complete/ps-007-platform-react-site.md).
- **2026-11-17** — [ps-003: School and club profile pages](specs/complete/ps-003-school-club-pages.md).
  Each of the four school/club entities (`src/Rite.Api`'s `GET /api/schools`) now gets its own
  linkable profile route in `src/Rite.Web` (`/schools/:slug`), following `AlumniProfile.jsx`'s
  pattern from ps-007; since the API has no stable id for these entities, the route is addressed
  by a slugified `${type}-${name}` composite key. The schools directory list links to each
  profile. Completion Expectations fully met — no deployment caveat, unlike ps-006/ps-007.
  Delivered via
  [West-Wichita-Rotary-Club/rite#13](https://github.com/West-Wichita-Rotary-Club/rite/pull/13).
- **2026-11-17** — [ps-004: Participant dashboards](specs/complete/ps-004-participant-dashboards.md).
  Adds an "At a glance" status summary to the top of the mocked `account` view
  (`docs/js/render.js`): claim status, memories-shared count, and profile completeness — reusing
  the existing `.stats-grid`/`.stat-card` component rather than a new page or route, since the
  account view already combined claim/memories/profile editing (see Decisions). Adds a pure,
  tested `profileCompleteness()` helper in `docs/js/account.js`; EN/ES i18n parity holds at
  222/222. Still the mocked `localStorage` account model — no real backend exists yet. Delivered
  via
  [West-Wichita-Rotary-Club/rite#14](https://github.com/West-Wichita-Rotary-Club/rite/pull/14).

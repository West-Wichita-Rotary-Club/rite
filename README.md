# rite

Rotary Inter-country Teacher Exchange

## Static preview

The original static preview is in `docs/`, for reference.

- Open `docs/index.html` directly for a local file preview, or serve `docs/` with any static file server.
- All registration, resource, and API behavior is mocked in local JavaScript.
- The preview uses local assets only and does not require a backend, database, Azure service, authentication provider, CDN, analytics script, or external API.
- It is no longer published. The live site is https://rite-ict.org, built from `src/Rite.Web` and `src/Rite.Api`.
- Keep `docs/content/`: a new database is filled from those files. After that, content is edited on the site. A new version of the files still updates the items that nobody has edited there.

## Production API and React site

- `src/Rite.Web` has its own account UI at `/register`, `/login`, and `/account`. As of ps-009,
  registration, sign-in, sign-out, and profile view/edit are real — persisted on `src/Rite.Api`
  via `POST/GET/PUT /api/account/*`, with a cookie session (no SSO, no third-party identity
  provider — deliberately simple, per constitution Principle IX as relaxed by CAP-2026-003). See
  `src/Rite.Web/src/context/AccountContext.jsx` and `src/Rite.Api/Accounts/AccountEndpoints.cs`.
  As of ps-010, a coordinator (`Account.IsCoordinator` — set only by a direct database edit, never
  via any public endpoint) can see every account and deactivate/reactivate one at `/coordinator`
  (linked from the header nav only for coordinators). As of ps-017, claiming alumni status and
  sharing memories/photos (also on `/account`, for the signed-in account's own data only) are real
  too — persisted via `POST/GET/PUT/DELETE /api/account/claim` and
  `/api/account/memories[/{id}]`, with photo bytes stored on disk under `MediaStorage`'s
  configurable root (constitution Principle X) — see
  `src/Rite.Api/Accounts/ClaimMemoryEndpoints.cs`. As of ps-018, a coordinator can review and
  approve/reject pending claims/memories (`GET/POST /api/review/claims|memories/...` — see
  `src/Rite.Api/Accounts/ReviewEndpoints.cs`), and only approved content is exposed publicly via a
  separate, anonymous surface (`GET /api/community/claims|memories` —
  `src/Rite.Api/Community/CommunityEndpoints.cs`).
- `src/Rite.Api` is the real ASP.NET Core + SQLite API (ps-006), serving the seven content
  surfaces plus schools as bilingual JSON, plus the real account endpoints above (ps-009, ps-010,
  ps-017). Run it with F5 in Visual Studio, or
  `dotnet run --project src/Rite.Api` from the command line — `Properties/launchSettings.json`
  pins it to `http://localhost:5159`, matching `src/Rite.Web`'s dev proxy below. Building the
  project (F5, `dotnet build`, `dotnet test`'s implicit build, or publish) also builds
  `src/Rite.Web` and copies it into `wwwroot/` (Node is a build-time dependency of `Rite.Api`
  because of this — see `Rite.Api.csproj`'s `BuildRiteWeb` target), so the API's own root URL
  (`http://localhost:5159/`) serves the real site directly, same as production. This step is
  incremental — unchanged `src/Rite.Web` source skips it, so a plain F5 stays fast.
- For active frontend development, run `npm install && npm run dev` inside `src/Rite.Web`
  instead and use its URL (`http://localhost:5173` by default) — that gets you Vite's hot
  module reload, which rebuilding `Rite.Api` on every change does not. It calls the API via
  relative `/api/*` paths, proxied to `http://localhost:5159` in development by
  `vite.config.js` (set `VITE_DEV_PROXY_TARGET` in a local `.env.local` to point it at a
  different API instead, e.g. the live one once deployed).
- Search engines and link previews: `src/Rite.Api/Seo` adds each public page's title, description,
  preview picture and English text to the page before the app starts, and serves `/robots.txt` and
  `/sitemap.xml`. Titles and descriptions are the `seo` wording in `src/Rite.Web/src/copy.json`, and
  can be changed on the site under "Page text and menus". A new page in `App.jsx` also needs a line
  in `SeoPages.cs`, or it opens as "404 not found"; a test checks this. Individual alumni profiles,
  accounts and the message board are kept out of search on purpose.
- Production hosting (ps-008): an existing VM, single domain `rite-ict.org` —
  `src/Rite.Api` serves both the API and `src/Rite.Web`'s production build (copied into
  `wwwroot/` at deploy time) from the same origin, so no CORS policy is needed (constitution
  Principle X). There is no automated push to the VM: the shared scripts in the private `vm-ops`
  repository build the package on the PC and install it on the VM. Steps:
  `.knowledge/architecture/deployment.md`.
- To check a production build locally (not the package the VM installs):
  `./scripts/publish-rite-api.ps1` (or `dotnet publish src/Rite.Api -c Release` plus zipping the
  `bin/Release/net10.0/win-x64/publish/` folder yourself) builds `src/Rite.Web`, copies it into
  `wwwroot/`, and publishes a framework-dependent, IIS-ready package — `rite-api-publish.zip`, next
  to the publish folder.

# RITE Production Deployment — VM Runbook

Product Owner TL;DR: RITE is updated the same way as every other site on the VM. On the development
PC, one command builds the newest `main`. On the VM, one command backs up the data, installs the new
version, tests it, and puts the old version back if a test fails. Nothing is pushed to the VM
automatically: a person copies the files over and runs the command.

The build and install scripts, the site list and the VM's folder layout live in the private `vm-ops`
repository (`MakeBoldSolutions/vm-ops`). Its `docs/SITE-DEPLOYMENT.md` is the full guide, including
folder paths. This page covers what is specific to RITE.

## Where this fits

- Target host: the existing Windows VM, reachable at `rite-ict.org` (constitution Principle X).
- Since 2026-12-26 the address is `rite-ict.org`. The first one, `rite.makeboldspark.com`, redirects
  to the same page there, so older links and printed QR codes keep working.
- `src/Rite.Api` serves both the API and `src/Rite.Web`'s built SPA
  (`UseDefaultFiles`/`UseStaticFiles`/`MapFallbackToFile`) — there is no separate web server or
  reverse proxy for the frontend.
- Each version gets its own program folder. The SQLite database, the memory photos and the sign-in
  keys live outside it and survive every update.

## Updating the site

1. Push the change to `main` and wait for CI to pass. The build uses `main` from GitHub, not the
   files on the PC.
2. On the PC, in the `vm-ops` repository: `.\tools\Build-SitePackage.ps1 Rite`
3. Copy the files from the output folder it names to the deploy folder on the VM. They include the
   package, its checksum, the installer and the site list.
4. On the VM, in that folder, in Windows PowerShell as Administrator:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Update-Site.ps1 Rite -CheckOnly   # changes nothing
   powershell -ExecutionPolicy Bypass -File .\Update-Site.ps1 Rite
   ```

5. From outside the VM, check that `https://rite-ict.org/health` returns `{"status":"ok"}` and that
   the home page opens.

The installer tests `/health`, `/`, `/api/timeline` and `/api/account/me` (which must answer 401 when
signed out). If one fails, the previous version and settings go back.

**The first update with `Update-Site.ps1`** also copies the database, photos and keys to the VM's
standard folders. The old folders stay, but the site no longer uses them. It replaces RITE's own
installer, `Update-Rite.ps1`: do not use that one after the move.

## Rolling back

```powershell
powershell -ExecutionPolicy Bypass -File .\Update-Site.ps1 Rite -RollBack
```

This puts back the version and settings from before the newest update. Going back past the first
update described above also needs `-Force`, and loses sight of anything saved since, because the old
version reads the old folders.

`src/Rite.Api/Data/DatabaseUpgrade.cs` adds missing tables and columns to a live database when the
site starts. It only adds, so the previous version still works on an upgraded database after a
rollback. A change that renames, removes or converts something needs its own decision.

## Settings

The installer keeps the first three settings on the site's IIS application pool, as environment
variables (`ConnectionStrings__RiteDb` and so on). These win over `appsettings.Production.json`. That
file belongs to the VM and is never in the package. The installer carries an existing one over to each
new version, so it may still name the old folders.

| Setting | Purpose | Default without it |
| --- | --- | --- |
| `ConnectionStrings:RiteDb` | `Data Source=` followed by the database path | `rite.db` in the application folder |
| `MediaStorage:Root` | Folder for memory photos | `media\` in the application folder |
| `DataProtection:KeyPath` | Folder for the keys that protect the session cookie | Chosen by Windows; under IIS a restart may sign everyone out |
| `SignInLimit:Attempts` | Sign-in and registration attempts allowed per visitor every 5 minutes | 20 |

If RITE starts to save something in a new place, add it to the `storage` list for `Rite` in
`config/sites.json` in `vm-ops`. Otherwise it is not backed up or kept across updates.

## Coordinators and forgotten passwords

The site sends no email and has no page for either job. Both are commands run on the VM:

- `make-coordinator <email>` — gives a registered account the review queue.
- `reset-password <email>` — sets a random password and prints it once.

A command started by hand does not get the application pool's settings, so without the lines below it
can open the old database, or a new, empty one. In **Windows PowerShell** as Administrator, this goes
to the live version's folder and uses the live database:

```powershell
Add-Type -Path "$env:windir\System32\inetsrv\Microsoft.Web.Administration.dll"
$iis = New-Object Microsoft.Web.Administration.ServerManager
$app = $iis.Sites['Rite'].Applications['/']
$pool = $iis.ApplicationPools[$app.ApplicationPoolName]
$database = $pool.GetCollection('environmentVariables') |
    Where-Object { $_.GetAttributeValue('name') -eq 'ConnectionStrings__RiteDb' }
if (-not $database) { Write-Warning 'The pool has no database setting; appsettings.Production.json is used.' }
$env:ConnectionStrings__RiteDb = if ($database) { $database.GetAttributeValue('value') } else { $null }
Set-Location ([Environment]::ExpandEnvironmentVariables($app.VirtualDirectories['/'].PhysicalPath))

.\Rite.Api.exe make-coordinator name@example.com
```

The warning is expected only before the first update with `Update-Site.ps1`.

## Setting up a new VM

`Update-Site.ps1` updates a site that already exists in IIS; it does not create one. A new VM needs:

- **IIS** and the **ASP.NET Core Hosting Bundle** for `net10.0`. `Rite.Api.csproj` publishes
  framework-dependent (`SelfContained=false`), so the runtime is not in the package.
- **DNS** for `rite-ict.org`, inbound ports 80 and 443, and a TLS certificate bound in IIS.
- A site named `Rite` with an `https` binding on 443 and an `http` binding on 80. No IIS redirect rule
  is needed: outside Development the app redirects HTTP to HTTPS itself and sends an HSTS header
  (`src/Rite.Api/Program.cs`). The 443 binding must exist for that redirect to know its target port.
- Its own application pool: **No Managed Code**, Start Mode **AlwaysRunning** recommended. The pool
  identity needs **Read** on the program folder and **Modify** on the data folders. Other accounts
  should have no access to the data: it holds accounts and photos nobody has reviewed yet.

A new database and photo folder are created when the site first starts. To keep existing data, restore
it from a backup before that.

## Building a package without `vm-ops`

`./scripts/publish-rite-api.ps1` builds the files on this PC, including uncommitted changes, into
`src/Rite.Api/bin/Release/net10.0/win-x64/rite-api-publish.zip`. The "Build Rite.Api deployment
package" GitHub Actions workflow makes the same files as a download. Both are useful for checking a
build, but `Update-Site.ps1` expects packages from `Build-SitePackage.ps1`.

## Known gaps

- TLS certificate issuance and renewal for `rite-ict.org` is the VM operator's job, not covered here.
- The site is offline briefly during an update.

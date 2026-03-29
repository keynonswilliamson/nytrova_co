# Nytrova — paste this to restore AI context

Use the block below (or this whole file) when starting a new chat so the model knows the codebase and constraints.

---

## Product

**Nytrova** (repo folder often still named `DateCraft`, assembly **`Nytrova`**) is a **Blazor Web App (.NET 8)** for **“tonight” social plans**: users post **Plans** (time, city, vibe, budget, group vs 1:1), others **browse** and send **Plan requests** (short message); hosts **accept/decline**. **Public-first, no chat/payments/notifications in MVP.**

## Stack

- **ASP.NET Core 8**, **Blazor** (Interactive Server on many pages)
- **Identity** (`ApplicationUser` extended with profile fields on **`AspNetUsers`**)
- **EF Core 8** + **SQL Server** (LocalDB in dev)
- Styling: **`wwwroot/css/site.css`**, scoped CSS on some layouts
- Branding assets under **`wwwroot/images/branding/`** (relative URLs; respect `<base href>`)

## Domain model (current)

| Concept | Notes |
|--------|--------|
| **ApplicationUser** | `FirstName`, `City`, `State`, `Bio`, `Vibe`, `Interests`, `Age`, `ProfileComplete`, `PhotoUrl` — **no separate `UserProfile` table** (removed; data migrated to users). |
| **Plan** | Table **`Plans`** (was `TonightPosts`). Host `UserId`, title, description, city/state, date/time, budget, venue type, vibe, looking-for, `IsGroupOpen`, itinerary summary fields, `PlanStatus` (Active/Deactivated). |
| **PlanRequest** | Table **`PlanRequests`**, FK **`PlanId`**, `RequestingUserId`, message, `PlanRequestStatus` (Pending/Accepted/Declined). |
| **MockItineraryStep** | `PlanId`, mock itinerary lines for display. |

## Important routes

| Path | Purpose |
|------|---------|
| `/` | Marketing home |
| `/about`, `/how-it-works` | Public |
| `/login`, `/register` | Auth (custom pages + `/Account/*` Identity endpoints) |
| `/dashboard` | My plans + request counts |
| `/profile` | Edit profile (tags, vibe, completion %) |
| `/tonight/create` | Step-by-step create plan |
| `/tonight/browse` | Card grid (filters); **only plans with `Date >= today`** |
| `/tonight/{id}` | Plan detail + request modal |
| `/requests` | Incoming / outgoing plan requests |
| `/admin/*` | Admin (roles) |

## Seeding & browse gotcha

- **`DatabaseSeeder`**: demo users + many plans; **skips full seed if `Plans.Any()`**.
- Demo plans use **`PreferencesNotes == "Demo seed plan"`**.
- **`RollForwardStaleDemoPlansAsync`**: on startup, bumps **active demo plans** with **`Date < today`** to **today** so **Browse** (which filters `Date >= today`) doesn’t go empty after calendar moves.

## SEO (recent)

- **`Components/Shared/SeoMeta.razor`**: meta description, Open Graph, Twitter; optional **`noindex`** on app-only pages.
- **`Seo:PublicOrigin`** in **`appsettings.json`** — set to production canonical URL for **`og:image`** and consistent sitemap roots.
- **`/robots.txt`** and **`/sitemap.xml`** mapped in **`Program.cs`** (respect **PathBase** where relevant).

## Program.cs reminders

- Favicon + shortcuts + `/browse`, `/error`, `/Account/Login` redirects use **`ctx.Request.PathBase`** where applicable (virtual directory hosting).

## Key code locations

- **`Program.cs`** — pipeline, redirects, robots/sitemap, seed after migrate
- **`Data/ApplicationDbContext.cs`**, **`Data/ApplicationUser.cs`**
- **`Models/Plan*.cs`**, **`Models/PlanRequest*.cs`**
- **`Services/DatabaseSeeder.cs`**, **`Services/ProfileCompletionHelper.cs`**, **`Services/MockItineraryService.cs`**
- **`Components/Pages/*`** — app pages; **`Components/Shared/SeoMeta.razor`**, **`TrustSafetyStrip.razor`**
- **`AuthEndpointsExtensions.cs`** — register/sign-in form posts
- Migrations under **`Data/Migrations/`** (includes rename **`TonightPosts` → `Plans`**, **`JoinRequests` → `PlanRequests`**, profile merge into **`AspNetUsers`**)

## Commands

```bash
dotnet restore
dotnet build
dotnet ef database update
dotnet run
```

## What not to add without explicit ask

Chat, payments, push/email notifications, full file uploads (profile photo is URL-only in MVP).

## One-line pitch for the model

> Extend/polish **Nytrova**: Blazor 8 + Identity + EF Plans/PlanRequests; profiles on **ApplicationUser**; browse requires **plan date ≥ today**; demo data tagged and rolled forward; SEO via **SeoMeta** + **PublicOrigin**.

---

*Regenerate or trim this file as the product evolves.*

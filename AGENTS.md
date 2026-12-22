# AGENTS.md

- Project: "Basket", a web app for people in a shared house to split grocery bills.
- Structure: one ASP.NET Core MVC app (project Basket, in the folder Basket/) on .NET 10 with ASP.NET Core Identity. Also Basket.Core (plain class library) and Basket.Core.Test (xUnit). No separate API project. Small JSON endpoints inside the MVC app are fine.
- The app name "Basket" must come from one setting in configuration, so it can be changed in one place.
- Database: PostgreSQL on Supabase, used only as a database through Entity Framework Core and Npgsql. Login is ASP.NET Core Identity, not Supabase Auth. Never commit secrets. Use user secrets locally.
- The app will run in a container on a host with a read-only disk. Never save files to disk. Photos are never stored.
- Mobile first. Most users will use phones.
- Money is always stored as integer cents. Never use float or double for money.
- All money and splitting math goes in Basket.Core with xUnit tests in Basket.Core.Test. No money math in controllers or views.
- Every database query for house data must filter by the current user's group id. Use an EF Core global query filter.
- Users never see the word "group" in the UI. The app should feel made only for their house.
- Work in small steps. Only do what I ask in each prompt. Do not add extra features.
- Do not run git commit. I will commit myself.
- After each task, tell me which files you changed and how to run and test it.
- Before each task read docs/PROJECT.md. After each task update the Status section of docs/PROJECT.md with only what you really changed. Never write secrets or passwords in any file.

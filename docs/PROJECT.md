# Basket: project notes

## What it is
A web app for people in a shared house to split grocery bills and share a grocery list. One house is one group. Users never see the word "group". The admin adds houses in the database.

## Stack and hosting
- ASP.NET Core MVC on .NET 10 with ASP.NET Core Identity (one app, no separate API).
- Projects: Basket (web), Basket.Core (money math, no web code), Basket.Core.Test (xUnit).
- Database: PostgreSQL on Supabase, used only as a database through EF Core and Npgsql. Data API is off.
- Hosting: Vercel, as a container built from the Dockerfile in the repo root. Production settings are environment variables (PORT, ConnectionStrings__DefaultConnection, Admin__Email, Admin__Password). Locally they are user secrets.
- Receipt scanner (later): Gemini 3.8 Flash through a plain HttpClient. The key stays on the server.
- UI: Bootstrap 5 plus our own theme file. Design reference files from Google Stitch are in design/stitch/. They are for looking at only. Do not use Tailwind or any CDN script.

## Rules for the money
- Money is integer cents everywhere. No float or double.
- All money math is in Basket.Core with unit tests.
- HST is 13 percent by default and is stored per group. Each bill saves the percent it used, so old bills never change.
- HST applies only to items with the H mark. On a bill, the tax total comes from the receipt tax line when known. Otherwise it is the percent of the H items total. The tax is shared over the H items in proportion to their prices (TaxCalculator.AllocateBillTax).
- An item can be split by units. Units = quantity x units per pack (for example 2 big milk bags with 3 small bags each = 6 units). Each person gets some units. Item cents and tax cents are shared in proportion to units (ItemSplitter).
- Leftover cents go to the first people in the list. The payer is first.
- A person can add an extra unit for the next bill. It is a pending adjustment: that person pays it on the next bill and the others share it as a credit.
- Only the payer can edit a bill. After the payer finalizes it, it is locked. Later fixes are adjustments.
- At the start of each bill the payer ticks who is part of it. "Everyone" means those people.
- Settle up only marks bills as paid. It does not move money. The payer marks a payment as received.
- Regular users see 3 months of history. The admin sees 12 months.

## Users and access
- Every page requires login by default. Only the login page, the error page and /health are public. Admin pages also need the Admin role.
- Public registration is closed. Later, people sign up with an invite code made by the admin, and the code puts them in a house.
- The admin has no house. Only the admin sees the Admin tab and the admin pages.
- Every query for house data must be filtered by the user's group id.
- House data is protected by EF query filters on Group, Bill, BillMember, BillItem, ItemShare and Payment. A user with no house sees nothing. Code that needs all houses (admin pages only) must call IgnoreQueryFilters() on purpose and say why in a comment.
- ApplicationUser has no filter. Any list of people must filter by GroupId in the query.
- Do not use Find or FindAsync for house data (it may skip the filters). Use FirstOrDefaultAsync.
- A user's house is read when they log in. After the admin changes a user's house, that user must log out and log in again.
- A test user can be created in Development only, from the TestUser:Email and TestUser:Password secrets. Delete it before real use.

## Database tables
Identity tables, Groups, DataProtectionKeys, Bills, BillMembers, BillItems, ItemShares, Payments. After every migration the owner runs the row level security SQL in Supabase.

## Working rules
- Small steps. One screen or one feature per task.
- The owner commits to git. The AI never commits.
- Migrations are created by the AI and applied by the owner.
- Every new icon must be added to icon_names in the Material Symbols link in Views/Shared/_ThemeHead.cshtml.
- Show people by NameHelper.DisplayOrEmailName and NameHelper.Initials. Never show raw emails in the UI.
- Show money with MoneyFormat.Dollars. A member's view of a bill comes from MemberBillBuilder.
- Parse money typed by users only with MoneyParser. Check a bill against its receipt with ReceiptChecker.
- A bill is calculated only with BillCalculator. Units on each item are per member in member order, and the payer is first. Items with no units are not split yet and a bill cannot be finalized while any exist.
- Draft bills are changed only through IBillDraftService. Only the payer can see or change a draft. A finalized bill is locked. After every change the shares are recalculated with BillCalculator.
- A bill is finalized only through FinalizeAsync, which needs every item split, all three receipt numbers typed, and a matching receipt (or the payer accepting the difference). Even splits use 1 unit per chosen person. Unit splits must add up to quantity times units per pack.
- Balances between people are calculated only with BalanceCalculator, pair by pair (no chain netting). Debts come from finalized bills: the payer is the creditor and each other member with a share is a debtor for their total. Payments are separate records, recorded by the person who received the money.
- Settle Up debts come from all finalized bills (no date limit). Payments are rows in Payments, recorded only by the receiver, never above what is owed, with a one time key. Undo works for 24 hours and keeps the row. A person only sees balances and payments that involve themselves. Read and write settle data only through ISettleService.
- Settle Up shows only balances and payments that involve the logged in user. A payment is recorded by the receiver with a one time key made when the page is shown. The receiver is always the logged in user.
- Tests for the house filter are in Basket.Web.Test. Every new house table must get a filter and a test.
- Demo data lives in the group Demo House. It is created only in Development with Demo:Seed and removed with Demo:Remove. Remove it before real use.
- Only people who are BillMember of a finalized bill can see it. Read bills through IBillService.
- House member lists for the UI come from IHouseMemberService (explicit GroupId filter; no ApplicationUser query filter).
- Money typed by users is parsed with ItemFormParser and MoneyParser.
- Receipt numbers are typed on the Summary page and parsed with ReceiptFormParser and MoneyParser. A bill is finalized only from the Summary page.
- All three receipt numbers (subtotal, tax, total) are required to finalize. The inputs are never prefilled with calculated numbers. Prefill is only for numbers read from the receipt by the scanner.
- Split amounts are always calculated on the server with ItemSplitter. JavaScript only asks the preview address.
- Some people has two styles: equal shares (default) and by units (only when the item has more than 1 unit). Equal shares save 1 unit per ticked person.

## Grocery list
- The house has one open list at a time. Items have a name, an optional free text quantity and one fixed category. Categories are in store order. Only the person who added an item can edit or delete it. Anyone in the house can tick items. Done closes the list and moves the unticked items to a new list. No duplicate names on an open list (ignoring case and extra spaces).
- Read and write the list only through IGroceryListService. One open list per house (enforced by a unique filtered index). Duplicate names on a list are refused (enforced by a unique index on the duplicate key). Done keeps ticked items on the old list and moves unticked items to a new open list.
- Only the person who added a list item sees it as editable; the controller and the service both check this.
- Shopper mode shows the server's HTML. The script only sends ticks and swaps in the new page. Done is only through the Finish action.

## Status
Done:
- Project created, Supabase connection, Groups and ApplicationUser, admin seeder, registration closed, data protection keys in the database, Docker and Vercel deploy working.
- Money math in Basket.Core: MoneySplitter, TaxCalculator, ItemSplitter (with tests).
- Bill tables (Bills, BillMembers, BillItems, ItemShares).
- Theme (`wwwroot/css/theme.css`) and custom Login screen (`/Identity/Account/Login`) using Bootstrap 5, app-name config, light/dark theme toggle, and local auth layout.
- Theme fixes: toggle respects system-dark default when no saved theme; `color-scheme` set for light/dark; shared `_ThemeHead.cshtml` partial for theme script/fonts.
- Auth default locked down: fallback policy requires authenticated user; login/error/health/static assets remain public.
- Logged-in app shell (mobile-first header/bottom nav with safe-area padding, Admin nav only for Admin role), Money/List tabs, and placeholder Home/SettleUp/Admin pages.
- Admin seeder can also create a normal confirmed test user in Development only (from TestUser secrets; no role/GroupId; logs error codes only on failure).
- Added `ApplicationUser.DisplayName` (max 50) and `Basket.Core.NameHelper` (Initials/DisplayOrEmailName) with tests; seeder backfills empty display names for admin/test user.
- Added house-safety filter plumbing: `ICurrentGroup`/`HttpCurrentGroup` (claim `basket:group_id`), `BasketClaimsPrincipalFactory`, and EF query filters for Group/Bill/BillMember/BillItem/ItemShare (no ApplicationUser filter).
- Added `Basket.Web.Test` (SQLite in-memory) with house-filter tests for Group/Bill/BillMember/BillItem/ItemShare.
- Added Development-only `DemoSeeder` (Demo:Seed/Demo:Remove, Demo House) creating/removing demo house/users/bill with Basket.Core-computed shares and verification.
- Added Basket.Core member-bill view logic: `MoneyFormat.Dollars` and `MemberBillBuilder` (+ records/tests).
- Added `IBillService`/`BillService` (member-only finalized bill reads, no IgnoreQueryFilters) with Basket.Web.Test coverage.
- Added Money tab latest/history bill list and `/Bills/{id}` member bill detail page (Bootstrap views + `BillPresenter` view models/tests); no balance/scan/status yet.
- Added Basket.Core `MoneyParser` (user money text -> cents, integer-only) and `ReceiptChecker` (receipt subtotal/tax/total check) with xUnit tests.
- Added Basket.Core `BillCalculator` (per-item/member totals, unsplit items, receipt-tax/unallocated handling) with xUnit tests.
- Added `IBillDraftService`/`BillDraftService` (payer-only draft CRUD, validation, BillCalculator recalculation/shares rewrite) with Basket.Web.Test coverage; registered scoped service + `TimeProvider.System`.
- Extended draft service with splits/receipt numbers/finalize (`SetEvenSplitAsync`, `SetUnitSplitAsync`, `ClearSplitAsync`, `SplitRemainingEvenlyAsync`, `SetReceiptNumbersAsync`, `FinalizeAsync`) and `DraftBill.Check`; added Basket.Web.Test coverage incl. end-to-end demo finalize.
- Downloaded Stitch screen `screens/review-scanned-items/ReviewScannedItems.html` (screenshot unavailable from Stitch). Added Start-a-bill (`/Drafts/New`) and draft items (`/Drafts/{id}`) pages, `IHouseMemberService`, `DraftPresenter` VMs/text, Money-tab drafts/start entry, and related tests/theme/icons.
- Downloaded Stitch screen `screens/add-missing-item/AddMissingItem.html` (screenshot unavailable). Added Add/Edit draft item pages (`/Drafts/{id}/Items/New`, `/Drafts/{id}/Items/{itemId}`) with delete dialog, `MoneyFormat.Plain`, `ItemFormParser` (+tests), and form styling/JS updates.
- Fixed Add/Edit item form: Quantity/Units per pack show real values (`1` in add mode, real values in edit including `1`), no optional labels/placeholders; invalid re-post keeps typed values; dark-mode outline buttons use normal text/border contrast; HST checkbox row padding aligned with inputs.
- Downloaded Stitch screen `screens/split-item/SplitItem.html` (screenshot unavailable). Added Split Item page (`/Drafts/{id}/Split`, `/Drafts/{id}/Split/{itemId}`) with mode buttons, people list, steppers, live preview, SplitRest, `SplitPresenter` (+tests), and `split.js`.
- Fixed Split Item page: stepper plus buttons disable at total units; disabled Next/Done uses muted non-blue styling; split message stays above sticky action bar; non-HST items show price once.
- Added Equal shares style to "Some people" on the Split Item page (checkboxes, SetEvenSplitAsync) alongside "By units" steppers; `SplitItemVm.ShareStyle`, `styleOverride` on `SplitPresenter.Build`, style from the query string on GET `/Drafts/{id}/Split/{itemId}` and `input.ShareStyle` on POST, JS/style switching, and `SplitPresenterTests` additions.
- Fixed Split Item UI switching: `split.js` uses one `render()` driven by current mode, share style, and `data-total-units`, called on load, mode/style changes, and `pageshow`, with null guards and try/catch around preview fetch; `Split.cshtml` always renders style buttons and uses `hidden` attributes matching server state (also on error), plus `asp-append-version="true"` on all local layout/Split assets and `[hidden]` CSS support.
- Fixed the gap under `.app-action-bar` in `theme.css`: added `--app-nav-height` and `--app-action-height` on `:root`, made the bottom nav use `--app-nav-height`, placed the action bar flush with the nav at `bottom: var(--app-nav-height)` with a solid page background and thin top border, and gave `.app-main` bottom padding for the action bar plus the nav.
- Downloaded Stitch screen `screens/bill-summary-payer/BillSummaryPayer.html`. Added Bill Summary page (`GET /Drafts/{id}/Summary`) with the receipt check form (`POST /Drafts/{id}/Summary/Receipt`), unsplit items list, blockers, mismatch acceptance, confirmation dialog and `POST /Drafts/{id}/Finalize`, plus `ReceiptFormParser`, `SummaryPresenter`, `summary.js`, theme styles, a Summary button on Draft Details, and the notice banner on Bill Detail; added `ReceiptFormParserTests` and `SummaryPresenterTests`.
- Made all three receipt numbers required: `ReceiptFormParser` reports a blank error per key, `SummaryPresenter` adds `SubtotalHint`/`TaxHint`/`TotalHint` and the new blocker, `DraftPresenter.BuildBanner` takes a `summaryPage` flag for the "not checked" detail, `BillDraftService.FinalizeAsync` requires all three numbers and no longer fills subtotal/tax from the calculation, and `Summary.cshtml` marks the inputs required with calculated hints; updated `ReceiptFormParserTests`, `SummaryPresenterTests` and `BillDraftSplitTests`.
- Added Basket.Core `BalanceCalculator` with `Debt`, `Payment`, `PairBalance` and `UserBalance` records (pair-by-pair netting, stable ordering, input validation, int overflow checks) and `BalanceCalculatorTests` covering the demo bills, netting, payments, validation, order stability and a fixed-seed invariant loop.
- Split page safety fixes: removed the unused `error` query parameter from GET `/Drafts/{id}/Split/{itemId}`, restricted `mode` and `style` to exact allowed values via `SplitPresenter.CleanMode`/`CleanStyle`, changed the POST next-item lookup to `SplitPresenter.NextByPosition`, and added tests in `SplitPresenterTests`.
- Downloaded Stitch screen `screens/settle-up/SettleUp.html`. Added Settle Up page (`/SettleUp`) with balance card, all-settled state, settle cards with receiver-only mark-received dialogs, recent payments with undo dialogs, `SettlePresenter` (+tests), `SettleUpController` actions (idempotency key per card, MoneyParser amount validation, TempData notices/errors, redirect after POST), Money-tab balance link, and settle/balance theme styles; added `undo` icon.
- Hardened `SettleUpController.Receive` to accept nullable inputs and reject missing payer/key before calling the settle service.
- Added Basket.Core grocery-list rules (no EF/web): `ListCategory`/`ListCategories` (store order, display names, strict parse), `ListItemInput`/`ListItemValidator` (normalize/validate/duplicate key), and `ListLayoutBuilder` (grouped unchecked by category, checked basket, counts) with xUnit tests.
- Added grocery list tables/service (no screens): `GroceryList`/`GroceryItem` entities, EF config/indexes/query filters, `AddGroceryList` migration (not applied), `IGroceryListService`/`GroceryListService` (open-list load/add/update/delete/check/finish with duplicate-key and ownership rules), scoped registration, house-filter coverage, and `GroceryListServiceTests`.
- Downloaded Stitch screen `screens/home-list/HomeList.html`. Added List tab (`/List`) plus Add/Edit list item pages (`/List/New`, `/List/Items/{id}`) with `ListController`, `ListPresenter` (+tests), list-row theme styles, `shopping_cart` icon, and `ListView.MyItemIds` so only the adder can edit/delete (checked in controller and service).
- Downloaded Stitch screen `screens/shopper-mode/ShopperMode.html`. Added Shopper mode (`/List/Shop`) with check/finish actions, `ShopPresenter` (+tests), shopper theme styles, `shop.js` (queued fetch ticks + root swap/refresh), and themed `.form-select` styling for the list item form.
- Added Payments entity, check constraint, indexes, query filter and `AddPayments` migration (not applied); registered scoped `ISettleService`/`SettleService` with overview, idempotent payment recording and 24-hour undo; extended `HouseFilterTests` and added `SettleServiceTests`.
- Downloaded Stitch screen `screens/settle-up/SettleUp.html`. Added Settle Up page (`/SettleUp`) with balance card, all-settled state, settle cards with receiver-only mark-received dialogs, recent payments with undo dialogs, `SettlePresenter` (+tests), `SettleUpController` actions (idempotency key per card, MoneyParser amount validation, TempData notices/errors, redirect after POST), Money-tab balance link, and settle/balance theme styles; added `undo` icon.
- Hardened `SettleUpController.Receive` to accept nullable inputs and reject missing payer/key before calling the settle service.

Next:
- Balance summary/settle-up signals and real List page.

Placeholders: List, Settle up and Admin are still "Coming soon".

# Key2Commerce

An e-commerce platform with a built-in **financial management system**: suppliers and purchases, FIFO inventory costing, a cash book, VAT returns, and a double-entry accounting ledger with a trial balance, profit & loss and budget vs actual reports.

Built with **ASP.NET Core**, **ABP Framework** (MVC / Razor Pages) and **Entity Framework Core**, in English and Arabic (RTL).

![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![ABP Framework](https://img.shields.io/badge/ABP-Framework-0A66C2)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core-CC2927)
![Languages](https://img.shields.io/badge/UI-English%20%7C%20Arabic-1d7f74)

![Storefront](docs/screenshots/01-shop.png)

---

## Contents

- [Features](#features)
- [Screenshots](#screenshots)
- [How the money flows](#how-the-money-flows)
- [Business rules](#business-rules)
- [The accounting model](#the-accounting-model)
- [Tech stack](#tech-stack)
- [Project structure](#project-structure)
- [Getting started](#getting-started)
- [First-run checklist](#first-run-checklist)
- [Known limitations](#known-limitations)
- [Roadmap](#roadmap)
- [Disclaimer](#disclaimer)

---

## Features

### Storefront (customers)

- Product catalog with a category / brand tree, search, list and grid views, and a product gallery (up to 5 extra images)
- Ratings and customer feedback on each product
- Bundle **offers**, shown in a scrolling ticker
- Cart that works for **guests** (cookie-based) and is merged into the account on login
- Checkout with three payment methods: **Visa**, **cash on delivery** and **wallet**
- Customer **wallet** with a transaction history (payments, refunds, reversals)
- **Returns**: damaged goods, wrong item or other, refunded to the wallet

### Back office (admin)

- Product, category and offer management
- Order approval: accept an order with a **carrier** or a **delegate** (delivery agent), or reject it
- Return request handling
- Audit logs and entity change history
- Role-based access: `admin`, `delegate` and customers

### Inventory and logistics

- Multiple **warehouses**, stock per warehouse, transfers between warehouses and **stocktakes**
- A full **stock movement** history (receipts, issues, returns, adjustments, transfers, failed deliveries)
- **Carriers** and **delegates**; delegates have their own page with deliveries, collected cash and failed-delivery reasons
- Cash handover from delegates to the shop, with a running cash balance per delegate

### Financial management system

| Area | What it does |
|---|---|
| **Suppliers and purchases** | Suppliers are plain records. A purchase takes the supplier's price **with VAT**, splits out the VAT, adds stock, and records a **down payment %**. The rest becomes a debt, visible and payable from the supplier page. |
| **FIFO costing** | Stock is kept in cost layers. Orders consume the oldest layer first. Returns and failed deliveries put units back at their original cost. |
| **Pricing** | The selling price follows the oldest layer that still has stock: `(cost + markup) x (1 + VAT)`. |
| **Cash book** | Every real money movement, with **TCI**, **TCO** and **net cash flow (NCF = TCI - TCO)**. Manual revenues and expenses are supported. |
| **Account statements** | Suppliers (receipt, quantity, unit price, VAT, total), delegates, carriers and clients, with opening and closing balances. |
| **Trip fees** | A fixed fee per trip for delegates and carriers, settled once at month end. |
| **VAT return** | Output VAT minus input VAT, with credit carried forward. Settling a month books the payment. |
| **Reports** | Gross and net sales, returns, cost of goods, gross profit, margin, cash flow, top products, charts for any period, and a **demand forecast** (expected units x average unit price). |
| **Double-entry accounting** | Chart of accounts, **journal**, **general ledger** (filter by account and party), **trial balance** (with year-end handling), **profit & loss**, and a **budget** with a budget vs actual report. |
| **Tie-out** | A check page that compares every ledger account with the screens that track the same thing. All differences should be 0. |

---

## Screenshots

### Storefront

| | |
|---|---|
| ![Shop](docs/screenshots/01-shop.png)<br>**Shop**: categories, product grid and the offers ticker | ![Cart and checkout](docs/screenshots/03-cart-checkout.png)<br>**Cart and checkout** with Visa, cash on delivery or wallet |

### Inventory and purchasing

| | |
|---|---|
| ![Inventory layers](docs/screenshots/05-inventory-layers.png)<br>**Inventory**: the FIFO cost layers of a product | ![Purchase form](docs/screenshots/06-purchase-form.png)<br>**New purchase**: price with VAT is split into price without VAT and VAT |
| ![Suppliers](docs/screenshots/08-suppliers.png)<br>**Suppliers**: debt, pay debt and payment history | ![Account statement](docs/screenshots/11-statements.png)<br>**Account statement** of a supplier |

### Money

| | |
|---|---|
| ![Cash book](docs/screenshots/10-cash-book.png)<br>**Revenues and expenses**: TCI, TCO and net cash flow | ![VAT return](docs/screenshots/13-vat-return.png)<br>**VAT return**: output, input, credit and settled months |
| ![Reports](docs/screenshots/14-reports.png)<br>**Reports**: sales, profit, margin, cash flow and charts | ![Ledger setup](docs/screenshots/21-ledger-setup.png)<br>**Ledger setup**: opening balances and the tie-out |

### Accounting

| | |
|---|---|
| ![Journal](docs/screenshots/16-journal.png)<br>**Journal**: every event as a balanced entry | ![Trial balance](docs/screenshots/18-trial-balance.png)<br>**Trial balance**: debits equal credits |
| ![Budget vs actual](docs/screenshots/20-budget-vs-actual.png)<br>**Budget vs actual** per account and month | ![Arabic UI](docs/screenshots/22-arabic-rtl.png)<br>**Arabic (RTL)** interface |

---

## How the money flows

```mermaid
flowchart LR
    A["Supplier quote<br/>(price with VAT)"] --> B["Purchase<br/>VAT split + down payment %"]
    B --> C[("FIFO cost layers")]
    B --> D["Supplier debt"]
    C --> E["Order accepted<br/>sale + VAT + cost of goods"]
    E --> F["Cash book<br/>TCI / TCO / NCF"]
    E --> G["Journal and ledger"]
    B --> G
    F --> H["Reports, VAT return,<br/>P&L, budget vs actual"]
    G --> H
```

---

## Business rules

| Rule | Value |
|---|---|
| VAT rate | 14% (`FinanceConsts.VatPercent`) |
| Profit markup | 5 per unit, before VAT (`FinanceConsts.ProfitMarkup`) |
| Trip fee | 10 per trip, paid monthly to delegates and carriers (`FinanceConsts.TripFee`) |
| Money type | Whole numbers (`int`). All VAT rounding goes through one helper, `VatMath`, so every part of the system rounds the same way. |
| Purchase VAT | Split **per unit** from the typed price, so every cost layer has an exact whole-number cost. |
| Selling price | `(oldest layer cost + 5) x 1.14`, rounded to a whole pound. It includes VAT. |
| Sale | The VAT inside the price is **output VAT**. The rest is revenue. |
| Delegate trip | Earned when an order is delivered **or** fails. |
| Carrier trip | Earned when an order is accepted with that carrier. |
| Cash on delivery via a delegate | Counts as cash when the delegate hands the money over. |
| Cash on delivery via a carrier | Counts as cash when the order is accepted (there is no carrier "delivered" step). |
| VAT return | A month can only be settled after it ends, once, and in order. |

---

## The accounting model

Every money event writes **one balanced journal entry** through a single class, `JournalRecorder`. It refuses to save an entry unless debits equal credits. Entries are never edited, and each event can only be booked once.

### Chart of accounts

| Code | Account | Type |
|---|---|---|
| 1010 | Cash | Asset |
| 1100 | Inventory | Asset |
| 1200 | Delegate cash receivable | Asset |
| 1300 | VAT input | Asset |
| 2100 | Accounts payable (suppliers) | Liability |
| 2200 | Customer wallet balances | Liability |
| 2300 | Accrued trip fees | Liability |
| 2400 | VAT payable | Liability |
| 2500 | Customer prepayments (pending orders) | Liability |
| 3100 | Owner capital | Equity |
| 4100 | Sales | Revenue |
| 4200 | Sales returns | Revenue (contra) |
| 4900 | Other revenue | Revenue |
| 5100 | Cost of goods sold | Expense |
| 5200 | Trip fee expense | Expense |
| 5300 | Other expenses | Expense |
| 5400 | Inventory adjustments | Expense |

### Entries by event

| Event | Debit | Credit |
|---|---|---|
| Purchase | Inventory, VAT input | Accounts payable (total with VAT) |
| Payment to a supplier (down payment or later) | Accounts payable | Cash |
| Order accepted (Visa or carrier COD) | Cash, Cost of goods sold | Sales, VAT payable, Inventory |
| Order accepted (delegate COD) | Delegate receivable, Cost of goods sold | Sales, VAT payable, Inventory |
| Delegate handover | Cash | Delegate receivable |
| Failed delivery | Sales, VAT payable, Inventory | Refund side, Cost of goods sold |
| Accepted return | Sales returns, VAT payable, Inventory | Customer wallets, Cost of goods sold |
| Trip fee earned | Trip fee expense | Accrued trip fees |
| Trip fees settled | Accrued trip fees | Cash |
| VAT return | VAT payable | VAT input, Cash |

### Reports built on the ledger

- **Journal**: all entries, with debit and credit columns
- **General ledger**: one account, with a running balance and an optional supplier / delegate / carrier / client filter
- **Trial balance**: revenue and expense accounts restart each year, and the profit of earlier years shows as retained earnings
- **Profit & loss**
- **Budget vs actual**: planned amounts per account and month against the ledger

---

## Tech stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core, ABP Framework (layered solution, MVC / Razor Pages) |
| Language | C# on .NET 10 |
| Data | Entity Framework Core, SQL Server |
| Object mapping | Mapperly |
| UI | Razor Pages, Bootstrap, LeptonX Lite theme (the layout is overridden with a horizontal, grouped navbar), jQuery, Chart.js |
| Auth | ABP Identity, OpenIddict, role-based permissions |
| Localization | English and Arabic (RTL) |

---

## Project structure

```
src/
  Acme.MyProject.Domain                  entities and enums
  Acme.MyProject.Application.Contracts   DTOs, service interfaces, constants (FinanceConsts, AccountCodes, VatMath)
  Acme.MyProject.Application             application services and the recorders (see below)
  Acme.MyProject.EntityFrameworkCore     DbContext and migrations
  Acme.MyProject.Web                     Razor Pages, localization files, theme override
```

The classes that hold the core logic:

| Class | Responsibility |
|---|---|
| `StockMovementRecorder` | Every stock change and its history |
| `CostLayerRecorder` | FIFO layers, consumption, restoring cost, price refresh |
| `WalletRecorder` | Customer wallet balance and transactions |
| `FinanceRecorder` | The cash book |
| `JournalRecorder` | The only way to write the ledger, with the balance check |
| `JournalPoster` | The entry rule for each business event |
| `VatMath` | VAT split and price calculation |

The navbar layout override lives in `Themes/LeptonXLite/Layouts/Application.cshtml` inside the Web project.

---

## Getting started

### Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) 10
- SQL Server (LocalDB, Express or a full instance)
- Visual Studio 2022+ or the `dotnet` CLI

### Run it

```bash
git clone https://github.com/<your-username>/<your-repo>.git
cd <your-repo>
```

1. Set the connection string `ConnectionStrings:Default` in `src/Acme.MyProject.Web/appsettings.json` (and in the DbMigrator project, if the solution has one).
2. Create the database:

   ```bash
   dotnet ef database update \
     --project src/Acme.MyProject.EntityFrameworkCore \
     --startup-project src/Acme.MyProject.EntityFrameworkCore
   ```

3. Start the web app:

   ```bash
   dotnet run --project src/Acme.MyProject.Web
   ```

4. Open the HTTPS address printed in the console (see `launchSettings.json`) and sign in as `admin`. ABP's default password is `1q2w3E*`, unless you changed it. **Change it before deploying anywhere.**

> If client-side libraries are missing, run `abp install-libs` in the Web project.

---

## First-run checklist

1. **Warehouses**: create at least one. Purchases and stock need a warehouse.
2. **Catalog**: add categories (parent = brand, child = category), then products.
3. **Suppliers**: add a supplier (a name is enough).
4. **Delivery**: add a carrier, and a delegate (this creates a user with the `delegate` role).
5. **Cost layers**: if the shop already had stock, open Inventory and click **Create opening costs** once. Then **make purchases through the Purchases page**, so every unit enters with a cost.
6. **Ledger**: open **Ledger Setup**, check the opening figures and post the opening entry. From then on every event is booked automatically.
7. **Check**: the **Tie-out** table on the same page should show 0 in every difference column, and the **Trial balance** should say "Balanced".

### A quick demo path

1. New purchase: one product, unit price `100` (with VAT), quantity `10`, down payment `10%`
2. Open the receipt and the **Journal** (a purchase entry and a payment entry)
3. Accept a customer order and watch the sale entry, the cost layers and the price
4. Record a delegate handover and look at the **cash book**
5. Settle trip fees and open **Reports**, **Profit & Loss** and **Budget vs actual**

---

## Known limitations

- The cost of stock that existed **before** cost tracking is estimated (`price` converted back to a cost). Replace it with real costs when you know them.
- An order that spans two cost layers is priced entirely at the older layer's price, so that one order's margin can differ from the usual markup.
- There is no carrier "delivered" step, so carrier cash and carrier trip fees are recorded when the order is accepted.
- A return is dated by the day it was **requested**, not accepted.
- A failed delivery after a VAT month was settled cannot change that month: correct it in the next return.
- The demand forecast is a plain moving average (it ignores seasons and campaigns).
- Chart.js is loaded from a CDN, so charts need internet access.
- Account statements are built in memory per account. That is fine for thousands of rows, not millions.
- There is no automated test suite yet.

---

## Roadmap

- [ ] A form to enter the **real cost** of existing stock
- [ ] Cost and profit per order in the order details
- [ ] Balance sheet and formal year-end closing entries
- [ ] Cash budget (planned cash in and out)
- [ ] A carrier "delivered" step with carrier cash settlement
- [ ] Unit and integration tests for the recorders (`JournalRecorder`, `CostLayerRecorder`, `VatMath`)

---

## Disclaimer

This project is a learning and demonstration system. The VAT handling, the accounting entries and the reports follow common practice, but they are **not tax or accounting advice**. Check the rules that apply to your business, such as VAT registration, return deadlines and invoice requirements, with a qualified accountant.

---

## License

Add a `LICENSE` file and name it here (for example MIT).

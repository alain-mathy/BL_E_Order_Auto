# Collect & Go — Full-Stack Grocery Click & Collect & Delivery Platform

A modern full-stack e-commerce and store logistics web application built with **ASP.NET Core** and **Blazor Interactive Auto (Server + WebAssembly)**, inspired by **Collect & Go**.

---

## Key Features

### Customer Experience
- **Smart Catalog & AI Semantic Search:** Browse by aisles (categories), filter by promotions, view product details with Nutri-Score badges, and search naturally using **Google Gemini AI** (e.g., *"red fruit"*, *"breakfast"*).
- **Flexible Units & Packs:** Purchase products by single unit or multi-pack with real-time stock validation.
- **Shopping List & Real-Time Cart:** Save favorite items to a personal wishlist and manage cart quantities with live badge counters.
- **Store Pickup & Home Delivery:**
  - **Store Pickup:** Select an active Collect & Go pickup point, pick a date (from tomorrow onwards), and book an available time slot with capacity tracking.
  - **Home Delivery:** Dynamic tiered shipping pricing (free delivery from **50.00 €**) with address autocomplete powered by **OpenStreetMap Photon** and customer profile pre-fill.
- **Promo Codes & Birthday Rewards:** Apply percentage or fixed-amount promo codes at checkout, plus automated single-use birthday discount codes sent via background worker.
- **Stripe Checkout & Self-Service Cancellation:** Secure hosted **Stripe** payments, automatic full Stripe refunds + stock restoration when cancelling a pending order, and one-click **Reorder** from order history.
- **Verified Customer Reviews:** Star ratings (1–5) and reviews restricted to customers who actually purchased and paid for the product.
- **PDF Receipts & Email Notifications:** Downloadable **QuestPDF** order receipts and automated transactional emails (**SMTP / Migadu**).

### Admin & Store Operations
- **Executive Dashboard:** Real-time KPIs (revenue, orders, active products, low-stock alerts) and period-based **Accounting & VAT CSV Export** (Excel-compatible).
- **Order & Warehouse Management:** Update order statuses (`Pending` → `Preparing` → `ReadyForPickup` → `Completed`) with automatic customer email notifications when orders are ready.
- **Batch Daily Picking Lists (ZIP of PDFs):** Prepare all paid orders for a selected day in one click, automatically generating a separate **QuestPDF** picking sheet per store/delivery mode sorted by aisle.
- **Full Back-Office CRUD:** Manage products (with **Cloudinary** image uploads), promotions, pickup points & time slots, delivery pricing tiers, promo codes, and users.

---

## Tech Stack

- **Framework:** .NET / ASP.NET Core & Blazor Interactive Auto (`Server` + `WebAssembly` + `Shared`)
- **Database & ORM:** Entity Framework Core (SQL Server)
- **Payments:** Stripe Checkout & Refunds API
- **AI Search:** Google Gemini API (`gemini-2.5-flash`)
- **Media Storage:** Cloudinary
- **PDF Generation:** QuestPDF
- **Geocoding / Autocomplete:** OpenStreetMap Photon API
- **Emails:** MailKit / SMTP (Migadu)
- **UI:** Bootstrap 5

---

## Prerequisites

- [.NET SDK](https://microsoft.com) (.NET 9 / .NET 10)
- SQL Server (LocalDB or full instance)
- Accounts / API keys for **Cloudinary**, **Stripe**, **Google AI Studio (Gemini)**, and an **SMTP provider**

---

## Configuration (`appsettings.json` / `appsettings.Development.json`)

Before running the application, configure your connection string and add the following service settings to `BL_E_Order_Auto/appsettings.json` (or `BL_E_Order_Auto/appsettings.Development.json` to keep secrets out of Git):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=CollectAndGoDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  },
  "Cloudinary": {
    "CloudName": "xxxxx",
    "ApiKey": "xxx",
    "ApiSecret": "xx",
    "UploadPreset": "xx",
    "Username": "xx@xx"
  },
  "StripeSettings": {
    "SecretKey": "xxxx",
    "PublishableKey": "xx",
    "WebhookSecret": "xxx"
  },
  "EmailSettings": {
    "Host": "smtp.migadu.com",
    "Port": 587,
    "Username": "no-reply@xxx",
    "Password": "xxx",
    "From": "no-reply@xxx"
  },
  "GeminiSettings": {
    "ApiKey": "xxx",
    "Model": "gemini-2.5-flash"
  }
}
```

---

## Getting Started

1. **Clone the repository:**
   ```bash
   git clone <your-repository-url>
   cd BL_E_Order_Auto
   ```

# Collect & Go — Full-Stack Grocery Click & Collect & Delivery Platform

A modern full-stack e-commerce and store logistics web application built with **ASP.NET Core** and **Blazor Interactive Auto (Server + WebAssembly)**, inspired by **Collect & Go**.

---

## Key Features

### Customer Experience
- **Smart Catalog & AI Semantic Search:** Browse by aisles (categories), filter by promotions, view product details with Nutri-Score badges, and search naturally using **Google Gemini AI** (e.g., *"red fruit"*, *"breakfast"*).
- **Flexible Units & Packs:** Purchase products by single unit or multi-pack with real-time stock validation.
- **Shopping List & Real-Time Cart:** Save favorite items to a personal wishlist and manage cart quantities with live badge counters.
- **Store Pickup & Home Delivery:**
  - **Store Pickup:** Select an active Collect & Go pickup point, pick a date (from tomorrow onwards), and book an available time slot with capacity tracking.
  - **Home Delivery:** Dynamic tiered shipping pricing (free delivery from **50.00 €**) with address autocomplete powered by **OpenStreetMap Photon** and customer profile pre-fill.
- **Promo Codes & Birthday Rewards:** Apply percentage or fixed-amount promo codes at checkout, plus automated single-use birthday discount codes sent via background worker.
- **Stripe Checkout & Self-Service Cancellation:** Secure hosted **Stripe** payments, automatic full Stripe refunds + stock restoration when cancelling a pending order, and one-click **Reorder** from order history.
- **Verified Customer Reviews:** Star ratings (1–5) and reviews restricted to customers who actually purchased and paid for the product.
- **PDF Receipts & Email Notifications:** Downloadable **QuestPDF** order receipts and automated transactional emails (**SMTP / Migadu**).

### Admin & Store Operations
- **Executive Dashboard:** Real-time KPIs (revenue, orders, active products, low-stock alerts) and period-based **Accounting & VAT CSV Export** (Excel-compatible).
- **Order & Warehouse Management:** Update order statuses (`Pending` → `Preparing` → `ReadyForPickup` → `Completed`) with automatic customer email notifications when orders are ready.
- **Batch Daily Picking Lists (ZIP of PDFs):** Prepare all paid orders for a selected day in one click, automatically generating a separate **QuestPDF** picking sheet per store/delivery mode sorted by aisle.
- **Full Back-Office CRUD:** Manage products (with **Cloudinary** image uploads), promotions, pickup points & time slots, delivery pricing tiers, promo codes, and users.

---

## Tech Stack

- **Framework:** .NET / ASP.NET Core & Blazor Interactive Auto (`Server` + `WebAssembly` + `Shared`)
- **Database & ORM:** Entity Framework Core (SQL Server)
- **Payments:** Stripe Checkout & Refunds API
- **AI Search:** Google Gemini API (`gemini-2.5-flash`)
- **Media Storage:** Cloudinary
- **PDF Generation:** QuestPDF
- **Geocoding / Autocomplete:** OpenStreetMap Photon API
- **Emails:** MailKit / SMTP (Migadu)
- **UI:** Bootstrap 5

---

## Prerequisites

- [.NET SDK](https://microsoft.com) (.NET 9 / .NET 10)
- SQL Server (LocalDB or full instance)
- Accounts / API keys for **Cloudinary**, **Stripe**, **Google AI Studio (Gemini)**, and an **SMTP provider**

---

## Configuration (`appsettings.json` / `appsettings.Development.json`)

Before running the application, configure your connection string and add the following service settings to `BL_E_Order_Auto/appsettings.json` (or `BL_E_Order_Auto/appsettings.Development.json` to keep secrets out of Git):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=CollectAndGoDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  },
  "Cloudinary": {
    "CloudName": "xxxxx",
    "ApiKey": "xxx",
    "ApiSecret": "xx",
    "UploadPreset": "xx",
    "Username": "xx@xx"
  },
  "StripeSettings": {
    "SecretKey": "xxxx",
    "PublishableKey": "xx",
    "WebhookSecret": "xxx"
  },
  "EmailSettings": {
    "Host": "smtp.migadu.com",
    "Port": 587,
    "Username": "no-reply@xxx",
    "Password": "xxx",
    "From": "no-reply@xxx"
  },
  "GeminiSettings": {
    "ApiKey": "xxx",
    "Model": "gemini-2.5-flash"
  }
}
```

---

## Getting Started

1. **Clone the repository:**
   ```bash
   git clone <your-repository-url>
   cd BL_E_Order_Auto
   ```

2. **Database Setup (Entity Framework Core Migrations):**
   - **Via .NET CLI:**
     ```bash
     dotnet ef migrations add InitialCreate --project BL_E_Order_Auto
     dotnet ef database update --project BL_E_Order_Auto
     ```
   - **Or via Visual Studio (Package Manager Console with Default Project set to `BL_E_Order_Auto`):**
     ```powershell
     Add-Migration InitialCreate
     Update-Database
     ```

3. **Run the application:**
   ```bash
   dotnet run --project BL_E_Order_Auto
   ```

4. **Open your browser** at the HTTPS URL displayed in the console (e.g., `https://localhost:7109`).


## Project Structure

- **`BL_E_Order_Auto`** — ASP.NET Core host, REST API controllers, EF Core `DbContext` & migrations, QuestPDF generators, Stripe integration, Gemini AI service, and background workers.
- **`BL_E_Order_Auto.Client`** — Blazor WebAssembly interactive UI pages (Catalog, Product Details, Cart, Checkout, My Orders, Profile, and Admin Back-Office).
- **`BL_E_Order_Auto.Shared`** — Shared DTOs, enums, validation models, and service interfaces.


3. **Run the application:**
   ```bash
   dotnet run --project BL_E_Order_Auto
   ```

4. **Open your browser** at the HTTPS URL displayed in the console (e.g., `https://localhost:7109`).

---

## Project Structure

- **`BL_E_Order_Auto`** — ASP.NET Core host, REST API controllers, EF Core `DbContext` & migrations, QuestPDF generators, Stripe integration, Gemini AI service, and background workers.
- **`BL_E_Order_Auto.Client`** — Blazor WebAssembly interactive UI pages (Catalog, Product Details, Cart, Checkout, My Orders, Profile, and Admin Back-Office).
- **`BL_E_Order_Auto.Shared`** — Shared DTOs, enums, validation models, and service interfaces.

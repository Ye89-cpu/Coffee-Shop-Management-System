# Coffee Shop Management System

## Backend Team Assignments

**Revised MVC structure**\
**Project period:** December 10--25, 2026\
**Revision:** December 13, 2026

This revision follows the existing ASP.NET Core MVC project shown in
Solution Explorer. It replaces the previous `Features/` and
`src/CoffeeShop.Web/` paths with paths relative to the existing project
root. `Services/` and `Contracts/` are proposed new folders; module
subfolders are added within the MVC layers.

------------------------------------------------------------------------

## 1. Project Structure

``` text
Coffee Shop Management System/
├── Areas/                         (existing; keep unchanged)
├── Controllers/                   (module subfolders)
├── Data/                          (shared business DbContext; auth context)
├── Models/                        (module entity subfolders)
├── Services/                      (new; module subfolders)
├── Contracts/                     (new; request and result DTOs)
├── Views/                          (UI later)
├── wwwroot/                        (static files)
├── Program.cs                      (shared registrations)
└── appsettings.json                (shared configuration)
```

## 2. Branch Ownership

  Developer          Git branch
  ------------------ ---------------------------
  Ye Man Bo          `feature/purchasing`
  Cho Tar Kyaw       `feature/inventory`
  Ye Myat Kyaw       `feature/orders`
  Ya Min Wai         `feature/unit-conversion`
  Nyein Chan Sithu   `feature/user-auth`

## 3. Team Integration Rules

-   Each member works in their own branch; merge reviewed changes into
    `master`.
-   Use one shared business `DbContext` for the 18 business tables. The
    auth module has a separate `AccountsDbContext`. Coordinate entity
    relationships, `DbContext` changes, migrations and `Program.cs`
    registrations with the team leader.
-   Agree on service signatures and base units before integration. Use
    atomic database operations to prevent duplicate stock movements or
    inconsistent balances.
-   Backend first: test controller endpoints and services before
    building Views.
-   Do not commit passwords or database credentials.

------------------------------------------------------------------------

## 4. Ye Man Bo --- Purchasing Module

**Git branch:** `feature/purchasing`

### Database Ownership

-   `Supplier`
-   `RawItemType`
-   `RawItem`
-   `SupplierDelivery`
-   `SupplierDeliveryItem`

### Responsibilities

-   Manage suppliers and raw material records.
-   Record each delivery and its lot quantities, purchase prices and
    expiry dates.
-   Use Cho Tar Kyaw's `Inventory` and `InventoryTransaction` services
    for stock-in operations.
-   Call the `PriceChange` service when raw material prices change.

### Integration Dependencies

-   `InventoryService`
-   `StockMovementService`
-   `PriceChangeService` (Inventory)

### C# File Assignments

All paths are relative to the existing MVC project root.

**`Controllers/Purchasing/`** - `SuppliersController.cs` -
`DeliveriesController.cs` - `RawItemsController.cs`

**`Services/Purchasing/`** - `SupplierService.cs` -
`RawItemService.cs` - `SupplierDeliveryService.cs`

**`Contracts/Purchasing/`** - `ReceiveDeliveryRequest.cs` -
`DeliveryLineRequest.cs`

**`Models/Purchasing/`** - `Supplier.cs` - `RawItemType.cs` -
`RawItem.cs` - `SupplierDelivery.cs` - `SupplierDeliveryItem.cs`

### Testing Requirements

-   Receiving 1,000 ml of milk creates a lot quantity of 1,000 ml.
-   Inventory balance becomes 1,000 ml (starting from zero).
-   Exactly one stock-in transaction is created for that receipt.

------------------------------------------------------------------------

## 5. Cho Tar Kyaw --- Inventory Module

**Git branch:** `feature/inventory`

### Database Ownership

-   `Inventory`
-   `InventoryTransaction`
-   `PriceChange`

### Responsibilities

-   Manage stock-in and stock-out operations; calculate and maintain
    stock balances.
-   Manage expiry dates and use FEFO (first expiry, first out) for lot
    selection.
-   Detect raw material price changes of 5% (proposed interpretation: at
    least 5% in either direction).
-   Provide stock increase/decrease services for Purchasing and Orders.

### Integration Dependencies

**Lot and stock reads:** - `SupplierDeliveryItem` - `RawItem` -
`OrderIngredientReservation`

**Reports:** - `Orders` - `Payments` - `Refunds`

### C# File Assignments

All paths are relative to the existing MVC project root.

**`Controllers/Inventory/`** - `InventoryController.cs` -
`PriceChangesController.cs` - `ReportsController.cs`

**`Services/Inventory/`** - `InventoryService.cs` -
`StockMovementService.cs` - `FefoStockService.cs` -
`PriceChangeService.cs` - `ReportsService.cs`

**`Contracts/Inventory/`** - `StockMovementRequest.cs` -
`StockBalanceResult.cs`

**`Models/Inventory/`** - `Inventory.cs` - `InventoryTransaction.cs` -
`PriceChange.cs`

### Testing Requirements

-   Expired lots are excluded from available stock.
-   Reserved quantities are deducted from available stock, not physical
    stock.
-   Lots with the earliest expiry dates are used first.

**Integration note:** Confirm the exact price-change threshold and
approval workflow with the team leader before implementation.

------------------------------------------------------------------------

## 6. Ye Myat Kyaw --- Orders Module

**Git branch:** `feature/orders`

### Database Ownership

-   `CafeTable`
-   `Orders`
-   `OrderItems`
-   `OrderIngredientReservation`
-   `Payments`
-   `Refunds`

### Responsibilities

-   Handle QR-based table ordering.
-   Reserve ingredients for orders; release reservations on rejection or
    expiry.
-   Handle cashier order confirmation and rejection.
-   Process payments and refunds.

### Integration Dependencies

**Ingredient calculation:** - `Menu` - `Recipe` - `RecipeItem` -
`UnitConversion` - `RawItem`

**Inventory integration:** - `SupplierDeliveryItem` - `Inventory` -
`InventoryTransaction`

Use shared stock and recipe services.

### C# File Assignments

All paths are relative to the existing MVC project root.

**`Controllers/Orders/`** - `TablesController.cs` -
`OrdersController.cs` - `PaymentsController.cs` - `RefundsController.cs`

**`Services/Orders/`** - `QrCodeService.cs` -
`OrderReservationService.cs` - `CashierOrderService.cs` -
`PaymentService.cs` - `RefundService.cs` - `ReservationExpiryWorker.cs`

**`Contracts/Orders/`** - `PlaceOrderRequest.cs` - `PaymentRequest.cs` -
`RefundRequest.cs`

**`Models/Orders/`** - `CafeTable.cs` - `Orders.cs` - `OrderItems.cs` -
`OrderIngredientReservation.cs` - `Payments.cs` - `Refunds.cs`

### Testing Requirements

-   Reserving 100 ml does not decrease physical inventory.
-   Cashier confirmation decreases stock by 100 ml exactly once.
-   Payment processing does not deduct stock again.

**Integration note:** Use idempotent confirmation and reservation
handling so repeated requests cannot deduct stock twice.

------------------------------------------------------------------------

## 7. Ya Min Wai --- UnitConversion Module

**Git branch:** `feature/unit-conversion`

### Database Ownership

-   `UnitConversion`
-   `Menu`
-   `Recipe`
-   `RecipeItem`

### Responsibilities

-   Handle unit conversions; manage menus and recipes.
-   Calculate available stock using the shared inventory rules.
-   Calculate how many menu items can be sold with available
    ingredients.
-   Provide required ingredient quantities for one menu item in base
    units for the Orders module.

### Integration Dependencies

Read the following tables and coordinate available-stock calculations
with Inventory:

-   `RawItem` (base unit)
-   `Inventory`
-   `SupplierDeliveryItem`
-   `OrderIngredientReservation`

### C# File Assignments

All paths are relative to the existing MVC project root.

**`Controllers/UnitConversion/`** - `UnitConversionsController.cs` -
`MenusController.cs` - `RecipesController.cs`

**`Services/UnitConversion/`** - `UnitConversionService.cs` -
`RecipeService.cs` - `MenuAvailabilityService.cs`

**`Contracts/UnitConversion/`** - `ConversionRequest.cs` -
`RecipeLineRequest.cs` - `MenuAvailabilityResult.cs`

**`Models/UnitConversion/`** - `UnitConversion.cs` - `Menu.cs` -
`Recipe.cs` - `RecipeItem.cs`

### Testing Requirements

-   With 1 L of available milk and 100 ml required per menu item,
    availability is 10 items (assuming all other ingredients are
    sufficient).

### Implementation Reference

- [Unit Conversion Module documentation](docs/UNIT_CONVERSION.md)

------------------------------------------------------------------------

## 8. Nyein Chan Sithu --- UserAuth Module

**Git branch:** `feature/user-auth`

### Database Ownership

-   `User` and `Role` account entities; not included in the 18 business
    tables.

### Responsibilities

-   Implement staff login and logout using C#.
-   Implement secure password hashing (use a standard password hasher).
-   Manage Admin and Cashier access control.
-   Provide the currently logged-in staff member's ID for other modules.
-   Develop account models and account storage separately; no
    business-table reads or writes are required.

### Integration Dependencies

-   Separate account database structure, outside the 18 business tables.
-   Expose staff identity to other modules through authentication claims
    or a shared accessor.

### C# File Assignments

All paths are relative to the existing MVC project root.

**`Controllers/UserAuth/`** - `AccountsController.cs` -
`StaffController.cs`

**`Services/UserAuth/`** - `AccountAuthenticationService.cs` -
`StaffAccountService.cs`

**`Contracts/UserAuth/`** - `LoginRequest.cs` -
`CreateCashierRequest.cs`

**`Models/UserAuth/`** - `User.cs` - `Role.cs`

**`Data/UserAuth/`** - `AccountsDbContext.cs`

### Testing Requirements

-   Unauthenticated users cannot perform staff actions.
-   Cashier users cannot access Admin-only actions.

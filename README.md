# Coffee Shop Management System
## Backend Team Assignments

**Period:** December 10–25, 2026

---

## 1. Ye Man Bo — Purchasing

**Git Branch:** `feature/purchasing`

**Module:** `Features/Purchasing/`

### Database Tables
- Supplier
- RawItemType
- RawItem
- SupplierDelivery
- SupplierDeliveryItem

### Responsibilities
- Manage suppliers and raw material records.
- Record each delivery and its lot quantities, purchase prices, and expiry dates.
- Use Cho Tar Kyaw's `Inventory` and `InventoryTransaction` services for stock-in operations.
- Call the `PriceChange` service when raw material prices change.

### Testing Requirements
When receiving 1,000 ml of milk:
- Lot quantity = 1,000 ml.
- Inventory balance = 1,000 ml.
- Only one stock-in transaction record is created.

### C# Files

**Path:** `src/CoffeeShop.Web/Features/Purchasing/`

**Controllers/**
- `SuppliersController.cs`
- `DeliveriesController.cs`
- `RawItemsController.cs`

**Services/**
- `SupplierService.cs`
- `RawItemService.cs`
- `SupplierDeliveryService.cs`

**Contracts/**
- `ReceiveDeliveryRequest.cs`
- `DeliveryLineRequest.cs`

---

## 2. Cho Tar Kyaw — Inventory

**Git Branch:** `feature/inventory`

**Module:** `Features/Inventory/`

### Database Tables
- Inventory
- InventoryTransaction
- PriceChange

### Responsibilities
- Manage stock-in and stock-out operations.
- Calculate and maintain stock balances.
- Manage expiry dates.
- Detect raw material price changes of 5%.
- Provide stock increase/decrease services for Purchasing and Orders modules.

**Tables to Read for Lot and Stock Management**
- SupplierDeliveryItem
- RawItem
- OrderIngredientReservation

**Tables to Read for Reports**
- Orders
- Payments
- Refunds

### Testing Requirements
- Exclude expired lots from available stock.
- Deduct reserved quantities from available stock.
- Prioritize lots with the earliest expiry dates (FEFO).

### C# Files

**Path:** `src/CoffeeShop.Web/Features/Inventory/`

**Controllers/**
- `InventoryController.cs`
- `PriceChangesController.cs`
- `ReportsController.cs`

**Services/**
- `InventoryService.cs`
- `StockMovementService.cs`
- `FefoStockService.cs`
- `PriceChangeService.cs`
- `ReportsService.cs`

**Contracts/**
- `StockMovementRequest.cs`
- `StockBalanceResult.cs`

---

## 3. Ye Myat Kyaw — Orders

**Git Branch:** `feature/orders`

**Module:** `Features/Orders/`

### Database Tables
- CafeTable
- Orders
- OrderItems
- OrderIngredientReservation
- Payments
- Refunds

### Responsibilities
- Handle QR-based table ordering.
- Reserve ingredients for orders.
- Handle cashier order confirmation and rejection.
- Process payments.
- Process refunds.

**Tables to Use for Ingredient Calculation**
- Menu
- Recipe
- RecipeItem
- UnitConversion
- RawItem

**Tables to Integrate with Inventory**
- SupplierDeliveryItem
- Inventory
- InventoryTransaction

### Testing Requirements
When reserving 100 ml of an ingredient:
- Inventory stock must not decrease during reservation.
- Stock must decrease only once when the cashier confirms the order.
- Payment processing must not deduct stock again.

### C# Files

**Path:** `src/CoffeeShop.Web/Features/Orders/`

**Controllers/**
- `TablesController.cs`
- `OrdersController.cs`
- `PaymentsController.cs`
- `RefundsController.cs`

**Services/**
- `QrCodeService.cs`
- `OrderReservationService.cs`
- `CashierOrderService.cs`
- `PaymentService.cs`
- `RefundService.cs`
- `ReservationExpiryWorker.cs`

**Contracts/**
- `PlaceOrderRequest.cs`
- `PaymentRequest.cs`
- `RefundRequest.cs`

---

## 4. Ya Min Wai — UnitConversion

**Git Branch:** `feature/unit-conversion`

**Module:** `Features/UnitConversion/`

### Database Tables
- UnitConversion
- Menu
- Recipe
- RecipeItem

### Responsibilities
- Handle unit conversions.
- Manage menus and recipes.
- Calculate available stock.
- Calculate how many menu items can be sold with available ingredients.
- Provide the required ingredient quantity for one menu item in its base unit for the Orders module.

**Tables to Read**
- RawItem (to get the base unit).
- Inventory
- SupplierDeliveryItem
- OrderIngredientReservation

### Testing Requirements
If 1 L of milk is available and each menu item requires 100 ml, the system must calculate that 10 menu items can be sold.

### C# Files

**Path:** `src/CoffeeShop.Web/Features/UnitConversion/`

**Controllers/**
- `UnitConversionsController.cs`
- `MenusController.cs`
- `RecipesController.cs`

**Services/**
- `UnitConversionService.cs`
- `RecipeService.cs`
- `MenuAvailabilityService.cs`

**Contracts/**
- `ConversionRequest.cs`
- `RecipeLineRequest.cs`
- `MenuAvailabilityResult.cs`

---

## 5. Nyein Chan Sithu — UserAuth

**Git Branch:** `feature/user-auth`

**Module:** `Features/UserAuth/`

### Database Tables
- Not included in the 18 business database tables.
- Uses a separate account database structure.

### Responsibilities
- Implement staff login and logout using C#.
- Implement secure password hashing.
- Manage Admin and Cashier access control.
- Provide the currently logged-in staff member's ID for other modules.
- Develop the account model and account storage separately within this branch.
- No need to read or write to existing business tables.

### Testing Requirements
- Users who are not logged in must not be allowed to perform staff actions.
- Cashier users must not be allowed to access Admin-only actions.

### C# Files

**Path:** `src/CoffeeShop.Web/Features/UserAuth/`

**Controllers/**
- `AccountsController.cs`
- `StaffController.cs`

**Services/**
- `AccountAuthenticationService.cs`
- `StaffAccountService.cs`

**Contracts/**
- `LoginRequest.cs`
- `CreateCashierRequest.cs`

**Models/**
- `User.cs`
- `Role.cs`

**Data/**
- `AccountsDbContext.cs`

---

## Team Integration

- Each member must develop their assigned module in their own Git branch.
- Shared services must be integrated between the relevant modules.
- Coordinate with other team members before integrating shared functionality.

---

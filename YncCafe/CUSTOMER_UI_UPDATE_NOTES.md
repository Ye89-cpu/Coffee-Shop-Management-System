# Customer Ordering UI Update

## Updated customer flow

1. Customer scans the table QR code.
2. The QR token opens `/CustomerMenu?token=...` and identifies the active table.
3. Customer browses the menu, searches by item name, and adjusts quantities.
4. The page checks current ingredient availability before allowing review.
5. Customer reviews item quantities and the total before confirming.
6. The server creates the order and reserves ingredients using the existing order-reservation service.
7. The customer is redirected to the order-tracking page.
8. The tracking page checks the order status every five seconds.
9. The customer pays at the counter. The cashier's existing payment workflow changes the order to `Completed`.

## Customer routes added or updated

- `GET /CustomerMenu?token={qrToken}` — customer menu.
- `POST /CustomerMenu/Check` — live availability validation.
- `POST /CustomerMenu/PlaceOrder` — submit and reserve the order; redirects to tracking.
- `GET /CustomerMenu/Track?id={orderId}&requestId={clientRequestId}` — order details and progress.
- `GET /CustomerMenu/TrackStatus?id={orderId}&requestId={clientRequestId}` — status polling endpoint.

The tracking routes require both the order ID and the client request GUID. The GUID is generated in the customer menu form and is stored on the order as `ClientRequestId`.

## Status mapping

The UI intentionally uses the statuses already present in the project:

- `Pending` — waiting for cashier confirmation.
- `Confirmed` — accepted by the cashier; payment is made at the counter.
- `Completed` — payment has been recorded and the order is completed.
- `Cancelled` — rejected or expired reservation.

There is no separate `Preparing` or `Ready` status in the current order model/workflow. Those should only be added if the backend and staff workflow are extended to support them.

## Files changed

- `Controllers/CustomerMenuController.cs`
- `ViewModels/Business/CustomerCartViewModel.cs`
- `Services/Business/OrderReservationService.cs`
- `Views/CustomerMenu/Index.cshtml`
- `Views/CustomerMenu/Track.cshtml` (new)
- `wwwroot/css/customer-order.css`
- `wwwroot/js/customer-order.js`
- `wwwroot/js/customer-tracking.js` (new)
- `Program.cs` (allow local HTTP for the tracking script in the existing QR local-development configuration)

## Verification

The JavaScript files pass `node --check`. A .NET build was not run in this environment because the .NET SDK is not installed here. Run `dotnet build` in Visual Studio or in a terminal with the project's .NET 10 SDK before merging.

## Local database configuration

The uploaded `appsettings.json` contained a hard-coded SQL Server login. The password was removed from this updated package so it is not redistributed in source control. Configure your own connection string with User Secrets before running locally:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=CoffeeShopDb;User Id=YOUR_USER;Password=YOUR_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

Because a database administrator password was present in the uploaded configuration, rotate that SQL Server password and remove any previously committed copy from the repository history where appropriate.

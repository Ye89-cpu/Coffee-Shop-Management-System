# YncCafe • Phase 3.18
Place Phase318 beside YncCafe under the solution root, outside the web project. No migrations or replacements. The .NET console runner links the installed ChoicePlanner source and references the YncCafe project. It runs in memory without starting the web host or connecting to SQL Server.

From the solution root in Developer PowerShell run

    dotnet run --project ".\Phase318\Phase318.csproj"

Expect 20 passed, 0 failed including four image checks. These checks cover pricing, quantities, invalid choices and image handling. They do not exercise SQL or HTTP.

## Integration on a disposable test database
1. Run 01-Setup.sql in SSMS against the same database used by the app. Check the three migrations and existing choices before creating any. The sample expects menu 1 Iced Latte at 3500, raw IDs 1 Coffee Beans (kg), 2 Fresh Milk (L), 4 Sugar (kg), 5 Ice (kg). Check these IDs locally. The standard recipe uses 0.018 kg beans, 0.150 L milk, 0.010 kg sugar and 0.120 kg ice. For other data use general mode or edit Targets and the line test.
2. On a published test menu, use Menu Management → Sizes & Extras. Create Large at 4500 with beans 0.024 and milk 0.200. Leave remaining fields blank. Create Extra Milk at 500 with milk 0.050 only. Use the exact names. Saved choices become visible immediately. These are example prices.
3. Scan a valid QR code, choose Large and Extra Milk, quantity 2 only. Preview should show 10000 MMK without creating an order. Check the review and submit once. Use the tracking page order ID in 02-OrderCheck.sql. Run before timeout. Expect eight PASS rows, Reserved, no OrderConsumption. SQL Server and the app should use the same local clock for the expiry check.
4. Confirm as cashier, then run the same query. Expect Consumed and matching movements. Check the printed selections and the batch IDs. Split stock across two eligible batches in a fixture to check earliest expiry first. The query checks the reserved batch against consumption, not historical FEFO ordering.
5. Complete a test payment using test data only. Check receipt options, one Paid payment and unchanged movement count. Repeat on a new order and reject while Pending. Expect Cancelled and Released without deduction. Test timeout cleanup with another order.
6. Switch @LatteTest to 0 for other unrefunded QR orders. Try two Large with Extra Milk plus one Standard as separate lines. Expect 13500, milk 0.650 L and beans 0.066 kg. Check an ordinary cake order and a mixed cart. Verify invalid options, insufficient shared stock and a retired option cannot create a new order. Test a second session competing for the last portion.
7. A CHECK row needs investigation. Keep the output and order ID. The SQL files only read data. The manual order flow writes normal order, stock and payment records. Never use a real payment method. No test action here changes historical ingredient prices.

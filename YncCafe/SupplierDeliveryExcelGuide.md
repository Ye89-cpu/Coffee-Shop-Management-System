# Supplier Delivery Excel Import

The Supplier Delivery form can import delivery rows from `.xlsx` files. Use the
[example workbook](./Examples/supplier-delivery-example.xlsx) as a starting
point, or download a blank template from the form.

## Workbook format

The first worksheet must have these column headers in its first row:

| Raw Item | Batch Number | Quantity | Unit Cost | Expiry Date |
| --- | --- | ---: | ---: | --- |
| Coffee Beans | BEAN-2026-01 | 25.5 | 8.75 | 2027-01-15 |
| Sugar | SUGAR-2026-02 | 10 | 3.25 | 2027-01-22 |

Headers are case-insensitive, but all five columns are required. The column
order may vary. Each delivery row must refer to one active raw item by its
database name (case-insensitive); the item name and unit shown in the form,
such as `Coffee Beans (kg)`, are also accepted.

## Validation

- Upload an `.xlsx` file no larger than 5 MB.
- Quantity must be greater than zero and have at most 3 decimal places.
- Unit cost must be zero or greater and have at most 2 decimal places.
- Batch number is optional and limited to 100 characters.
- Expiry date is optional; use an Excel date or `YYYY-MM-DD`.
- Empty rows are ignored. If any populated row is invalid, the import is
  rejected and the displayed error identifies the affected row.

Imported rows are added to the delivery form for review. They are not saved to
inventory until the delivery form is submitted successfully. The example uses
`Coffee Beans` and `Sugar`; replace these with active raw item names in your
database if those records are not available.

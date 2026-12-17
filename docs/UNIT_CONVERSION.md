# Unit Conversion Module

## Purpose

The unit-conversion module manages raw-material-specific conversion rules and
provides one conversion service for controllers, purchasing, recipes, and
inventory integration.

The database remains the source of truth. The service reads rows from
`UnitConversion` instead of using only hard-coded unit pairs.

## Project layout

```text
Coffee Shop Management System/
├── Controllers/UnitConversion/
│   └── UnitConversionsController.cs
├── Services/UnitConversion/
│   ├── IUnitConversionService.cs
│   └── UnitConversionService.cs
├── Contracts/UnitConversion/
│   └── UnitConversionContracts.cs
└── Views/UnitConversion/
    ├── Index.cshtml
    ├── Create.cshtml
    ├── Edit.cshtml
    ├── Details.cshtml
    └── Delete.cshtml
```

## Database behavior

Each conversion belongs to a specific raw item:

| Field | Meaning |
|---|---|
| `RawItemId` | Raw material that owns the conversion |
| `FromUnit` | Unit supplied as the input |
| `ToUnit` | Unit produced as the output |
| `Factor` | Multiplier for `FromUnit -> ToUnit` |

A typical record is:

```text
Raw item: Milk
FromUnit: liter
ToUnit: milliliter
Factor: 1000
```

The service normalizes unit names by trimming whitespace and converting them
to lowercase. Duplicate conversions are rejected for the same raw item,
`FromUnit`, and `ToUnit` pair.

## Conversion formula

For a configured direct conversion:

```text
ConvertedValue = Value * Factor
```

For the reverse direction:

```text
ConvertedValue = Value / Factor
```

Examples:

```text
2 liter -> milliliter: 2 * 1000 = 2000
500 milliliter -> liter: 500 / 1000 = 0.5
```

The service also searches for a chain of configured conversions and applies
each step in sequence. This can convert, for example, `kilogram -> gram ->
milligram` when a valid chain exists.

## Available service operations

`IUnitConversionService` provides:

- CRUD operations for unit-conversion records
- Raw-item dropdown data
- Direct and reverse conversion
- Conversion chaining
- Hard-coded compatibility for gram/milligram and liter/milliliter
- Inventory amount validation

The compatibility methods preserve the original project implementation:

```text
Gram -> Milligram: * 1000
Milligram -> Gram: / 1000
Liter -> Milliliter: * 1000
Milliliter -> Liter: / 1000
```

## Controller routes

The controller exposes standard MVC actions:

- `GET /UnitConversions`
- `GET /UnitConversions/Details/{id}`
- `GET /UnitConversions/Create`
- `POST /UnitConversions/Create`
- `GET /UnitConversions/Edit/{id}`
- `POST /UnitConversions/Edit/{id}`
- `GET /UnitConversions/Delete/{id}`
- `POST /UnitConversions/Delete/{id}`
- `POST /UnitConversions/Convert`

The index page includes a live conversion form that calls the JSON
`Convert` action.

## Integration guidance

For future purchasing, inventory, and recipe integration:

1. Store the raw item's `BaseUnit` and inventory quantity in that base unit.
2. Convert incoming purchasing quantities to the base unit before stock-in.
3. Convert recipe quantities to the base unit before stock comparison.
4. Store the result at database precision; use rounding only for display.
5. Validate that both units belong to the same raw item.
6. Never change the recorded inventory balance directly with an unvalidated
   unit name.

## Validation rules

The module currently validates:

- A raw item must be selected and exist.
- From-unit and to-unit are required.
- From-unit and to-unit must be different.
- Factor must be greater than zero.
- Conversion values cannot be negative.
- A duplicate raw-item/unit pair is not allowed.

# Commerce source model

`HarnessCommerce` is a disposable, externally modeled SQL Server source. The fixture uses one currency (USD), UTC timestamps and fixed identifiers. November 2026 is the reporting month for the demo. The 18 business tables and 3 views are discoverable through standard SQL Server metadata. `dbo.SampleVersion` is a provisioning marker and is outside the business model.

| Area | Tables | Relationships and constraints |
| --- | --- | --- |
| Identity | Tenants, Users, Roles, UserRoles | Users and roles have a many-to-many join. Tenant slugs are unique, and user emails and role names are unique within a tenant. |
| Catalog | Suppliers, Categories, Products, ProductVariants | Categories have an optional parent. Each product references a supplier and category. The variant SKU is unique per tenant. |
| Stock | Warehouses, Inventory | Stock belongs to a warehouse/variant pair. Quantity and reorder thresholds are nonnegative. |
| Sales | Customers, Discounts, Orders, OrderItems | Customers can have multiple orders. A discount is optional. An order line stores the sale price and actual discount amount independently of today's catalog price. |
| Settlement | Payments, Refunds | Orders can have multiple captured payments. Each refund points to its original payment. Amounts must be positive. |
| Delivery | Shipments, Returns | An order has at most one shipment. Each return references a specific order line. |

Every tenant-owned key begins with `TenantId`. Every foreign key includes it. IDs deliberately overlap between organizations. Some IDs exist in only one tenant so tests can distinguish valid local relationships from cross-tenant attempts. The hierarchy check prohibits direct self-parenting. General cycle detection and aggregate reconciliation of refunds or return quantities are future business rules.

```mermaid
erDiagram
    TENANTS ||--o{ CUSTOMERS : owns
    CUSTOMERS ||--o{ ORDERS : places
    DISCOUNTS o|--o{ ORDERS : applies
    ORDERS ||--|{ ORDERITEMS : contains
    ORDERS ||--o| SHIPMENTS : ships
    ORDERITEMS ||--o{ RETURNS : returned
    ORDERS ||--o{ PAYMENTS : settles
    PAYMENTS ||--o{ REFUNDS : reverses
    CATEGORIES o|--o{ CATEGORIES : parent
    CATEGORIES ||--o{ PRODUCTS : groups
    SUPPLIERS ||--o{ PRODUCTS : supplies
    PRODUCTS ||--o{ PRODUCTVARIANTS : varies
    PRODUCTVARIANTS ||--o{ ORDERITEMS : purchased
    PRODUCTVARIANTS ||--o{ INVENTORY : stocked
    WAREHOUSES ||--o{ INVENTORY : holds
    USERS ||--o{ USERROLES : assigned
    ROLES ||--o{ USERROLES : grants
```

## Reporting semantics

| View | Grain | Definition |
| --- | --- | --- |
| `dbo.CategorySales` | Tenant, order month, leaf or assigned category | Fulfilled order lines. `LineNet` is the persisted computed quantity × sale unit price minus the recorded line discount. Refunds are measured separately. |
| `dbo.MonthlyCashflow` | Tenant, posting month | Captures use capture dates and refunds use refund dates. Refund percentage is refunded value divided by captured value × 100, rounded to two decimals. A zero denominator yields NULL. |
| `dbo.LowStock` | Tenant, warehouse, SKU | Current stock is at or below the reorder point. |

Date-leading access paths within each tenant support monthly order, capture and refund analysis. The variant index supports line sales for a SKU. Reporting views omit user and customer emails and free-text return reasons. The fixture also masks customer email and filters reads on all 18 tenant tables. All fixture names and addresses are synthetic.

## Reference results

| November 2026 | Captured | Refunded | Refund % | Highest category sales |
| --- | ---: | ---: | ---: | --- |
| Northline Outfitters | 130.00 | 20.00 | 15.38 | Field equipment, 72.00 |
| Paperfield Studio | 100.00 | 10.00 | 10.00 | Paper goods, 90.00 |

The fixture contains 2 tenants, 4 customers, 4 products, 5 variants, 6 orders, 8 lines, 4 captures and 2 refunds. Each tenant has one low-stock SKU. Use this read-only query with a fixture administrator to inspect the results.

```sql
SELECT t.DisplayName, m.Captured, m.Refunded, m.RefundPercent
FROM dbo.MonthlyCashflow AS m
JOIN dbo.Tenants AS t ON t.TenantId = m.TenantId
WHERE m.CashMonth = '20261101'
ORDER BY t.TenantId;
```

## Provisioning contract

`database/scripts/provision.sql` takes a session-level application lock and creates the explicitly named sample database when absent. Schema, views, seed and the installed-version row commit in a single transaction. The script refuses to initialize an unmarked database containing user tables. The Compose initializer then creates the probe login and user, grants one object-level permission and verifies a real connection as the probe. Re-running initialization leaves the installed fixture intact. The probe setup uses a transaction lock to serialize repeat runs.

Run `database/scripts/validate.sql` on a pristine fixture for tenant-aware FK metadata, trusted constraints, seed counts and representative metrics. The integration suite also attempts an invalid relationship and verifies the engine's FK error. The same provisioner runs inside Testcontainers and Compose. Setup, replay and reset commands appear in [Getting started](GettingStarted.md).

INSERT dbo.Tenants (TenantId, Slug, DisplayName) VALUES
    (1,'northline','Northline Outfitters'), (2,'paperfield','Paperfield Studio');
INSERT dbo.Users (TenantId, UserId, Email, DisplayName) VALUES
    (1,1,'avery@example.invalid','Avery Frost'), (2,1,'sage@example.invalid','Sage Lake');
INSERT dbo.Roles (TenantId, RoleId, Name) VALUES (1,1,'Analyst'), (1,2,'Fulfillment'), (2,1,'Owner');
INSERT dbo.UserRoles (TenantId, UserId, RoleId) VALUES (1,1,1), (1,1,2), (2,1,1);
INSERT dbo.Customers (TenantId, CustomerId, Name, Email, JoinedAt) VALUES
    (1,1,'Mika Vale','mika@example.invalid','20260915'), (1,2,'Lee Park',NULL,'20261018'),
    (2,1,'Remy Finch','remy@example.invalid','20260802'), (2,3,'Linden Works',NULL,'20261021');
INSERT dbo.Suppliers (TenantId, SupplierId, Name) VALUES (1,1,'Slate Trail Supply'), (2,1,'Aster Mill');
INSERT dbo.Categories (TenantId, CategoryId, ParentCategoryId, Name) VALUES
    (1,1,NULL,'Outdoor'), (1,2,1,'Field equipment'), (2,1,NULL,'Stationery'), (2,2,1,'Paper goods');
INSERT dbo.Products (TenantId, ProductId, CategoryId, SupplierId, Name, IsActive) VALUES
    (1,1,2,1,'Trail lantern',1), (1,2,1,1,'Camp mug',1),
    (2,1,2,1,'Sketch folio',1), (2,2,1,1,'Brass clip',1);
INSERT dbo.ProductVariants (TenantId, VariantId, ProductId, Sku, OptionName, ListPrice) VALUES
    (1,1,1,'NL-LAMP','Amber',40), (1,2,2,'NL-MUG','Slate',20), (1,3,1,'NL-LAMP-S','Sand',42),
    (2,1,1,'PF-FOLIO','A5',30), (2,2,2,'PF-CLIP','Pair',10);
INSERT dbo.Warehouses (TenantId, WarehouseId, Name) VALUES (1,1,'Ridge depot'), (2,1,'Mill store');
INSERT dbo.Inventory (TenantId, WarehouseId, VariantId, OnHand, ReorderPoint) VALUES
    (1,1,1,2,4), (1,1,2,24,5), (1,1,3,10,3), (2,1,1,16,4), (2,1,2,5,5);
INSERT dbo.Discounts (TenantId, DiscountId, Code, PercentOff) VALUES (1,1,'RIDGE10',10), (2,1,'MILL10',10);
INSERT dbo.Orders (TenantId, OrderId, CustomerId, DiscountId, OrderedAt, Status) VALUES
    (1,1,1,1,'20261103','Fulfilled'), (1,2,2,NULL,'20261115','Fulfilled'),
    (1,3,1,NULL,'20261127','Cancelled'), (1,4,1,NULL,'20261202','Pending'),
    (2,1,1,NULL,'20261109','Fulfilled'), (2,2,3,1,'20261201','Fulfilled');
INSERT dbo.OrderItems (TenantId, OrderId, LineNumber, VariantId, Quantity, UnitPrice, DiscountAmount) VALUES
    (1,1,1,1,2,40,8), (1,1,2,2,1,20,2), (1,2,1,2,2,20,0),
    (1,3,1,1,1,40,0), (1,4,1,3,1,42,0), (2,1,1,1,3,30,0),
    (2,1,2,2,1,10,0), (2,2,1,1,1,30,3);
INSERT dbo.Payments (TenantId, PaymentId, OrderId, Amount, CapturedAt) VALUES
    (1,1,1,90,'20261103'), (1,2,2,40,'20261116'), (2,1,1,100,'20261110'), (2,2,2,27,'20261202');
INSERT dbo.Refunds (TenantId, RefundId, PaymentId, Amount, RefundedAt) VALUES
    (1,1,2,20,'20261121'), (2,1,1,10,'20261118');
INSERT dbo.Shipments (TenantId, OrderId, ShippedAt, DeliveredAt) VALUES
    (1,1,'20261104','20261106'), (1,2,'20261117','20261119'),
    (2,1,'20261111','20261113'), (2,2,'20261203',NULL);
INSERT dbo.Returns (TenantId, ReturnId, OrderId, LineNumber, Quantity, RequestedAt, Reason) VALUES
    (1,1,2,1,1,'20261120','Damaged rim'), (2,1,1,2,1,'20261117','Incorrect size');

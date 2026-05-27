-- Sample data for the actual MySQL tables.
-- Run this after the EF migrations have created the schema.

INSERT INTO `Categories` (`Name`, `Description`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Electronics', 'Devices and accessories', UTC_TIMESTAMP(6), NULL
WHERE NOT EXISTS (SELECT 1 FROM `Categories` WHERE `Name` = 'Electronics');

INSERT INTO `Categories` (`Name`, `Description`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Fashion', 'Clothing and accessories', UTC_TIMESTAMP(6), NULL
WHERE NOT EXISTS (SELECT 1 FROM `Categories` WHERE `Name` = 'Fashion');

INSERT INTO `Categories` (`Name`, `Description`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Home', 'Home essentials', UTC_TIMESTAMP(6), NULL
WHERE NOT EXISTS (SELECT 1 FROM `Categories` WHERE `Name` = 'Home');

INSERT INTO `Categories` (`Name`, `Description`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Beauty', 'Personal care and grooming', UTC_TIMESTAMP(6), NULL
WHERE NOT EXISTS (SELECT 1 FROM `Categories` WHERE `Name` = 'Beauty');

INSERT INTO `Categories` (`Name`, `Description`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Appliances', 'Kitchen and home appliances', UTC_TIMESTAMP(6), NULL
WHERE NOT EXISTS (SELECT 1 FROM `Categories` WHERE `Name` = 'Appliances');

INSERT INTO `PaymentTypes` (`Name`, `Code`, `Description`, `IsActive`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Cash on Delivery', 'COD', 'Pay at doorstep', 1, UTC_TIMESTAMP(6), NULL
WHERE NOT EXISTS (SELECT 1 FROM `PaymentTypes` WHERE `Code` = 'COD');

INSERT INTO `PaymentTypes` (`Name`, `Code`, `Description`, `IsActive`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'UPI', 'UPI', 'Online payment', 1, UTC_TIMESTAMP(6), NULL
WHERE NOT EXISTS (SELECT 1 FROM `PaymentTypes` WHERE `Code` = 'UPI');

INSERT INTO `PaymentTypes` (`Name`, `Code`, `Description`, `IsActive`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Card', 'CARD', 'Credit or debit card', 1, UTC_TIMESTAMP(6), NULL
WHERE NOT EXISTS (SELECT 1 FROM `PaymentTypes` WHERE `Code` = 'CARD');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Wireless Headphones', 'wireless-headphones', 'Premium noise isolation for daily use.', 'Comfortable over-ear wireless headphones with long battery life.', 2999.00, 3499.00, 24, 'https://images.unsplash.com/photo-1505740420928-5e560c06d30e?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Electronics'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'wireless-headphones');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Smart Watch', 'smart-watch', 'Track fitness, notifications, and calls.', 'Modern smartwatch built for everyday productivity and health tracking.', 4999.00, 5499.00, 18, 'https://images.unsplash.com/photo-1523275335684-37898b6baf30?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Electronics'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'smart-watch');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Bluetooth Speaker', 'bluetooth-speaker', 'Portable speaker with punchy bass.', 'Water-resistant Bluetooth speaker for indoor and outdoor listening.', 1899.00, 2499.00, 32, 'https://images.unsplash.com/photo-1608043152269-423dbba4e7e1?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Electronics'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'bluetooth-speaker');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Classic Denim Jacket', 'classic-denim-jacket', 'Everyday layer with a structured fit.', 'Durable denim jacket with button closure and clean stitching.', 2199.00, 2999.00, 16, 'https://images.unsplash.com/photo-1543076447-215ad9ba6923?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Fashion'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'classic-denim-jacket');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Running Shoes', 'running-shoes', 'Lightweight comfort for daily runs.', 'Breathable running shoes with cushioned sole and high-grip outsole.', 3299.00, 4299.00, 28, 'https://images.unsplash.com/photo-1542291026-7eec264c27ff?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Fashion'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'running-shoes');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Cotton Casual Shirt', 'cotton-casual-shirt', 'Soft cotton shirt for work and weekends.', 'Slim-fit cotton shirt with breathable fabric and button-down styling.', 1199.00, 1599.00, 40, 'https://images.unsplash.com/photo-1598033129183-c4f50c736f10?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Fashion'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'cotton-casual-shirt');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Ceramic Dinner Set', 'ceramic-dinner-set', 'Elegant tableware for family meals.', 'Microwave-safe ceramic dinner set with plates and bowls.', 2499.00, 3199.00, 14, 'https://images.unsplash.com/photo-1589849237715-6b87ea4cf76b?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Home'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'ceramic-dinner-set');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Desk Organizer', 'desk-organizer', 'Keep stationery and gadgets in order.', 'Compact desk organizer with multiple compartments for daily work.', 699.00, 999.00, 55, 'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Home'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'desk-organizer');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Aloe Skin Care Kit', 'aloe-skin-care-kit', 'Gentle daily skincare essentials.', 'Hydrating skincare kit with cleanser, toner, and moisturizer.', 1499.00, 1999.00, 22, 'https://images.unsplash.com/photo-1556228720-195a672e8a03?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Beauty'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'aloe-skin-care-kit');

INSERT INTO `Products` (`Name`, `Slug`, `ShortDescription`, `Description`, `Price`, `OldPrice`, `StockQuantity`, `ImageUrl`, `IsActive`, `CategoryId`, `CreatedOnUtc`, `ModifiedOnUtc`)
SELECT 'Mixer Grinder', 'mixer-grinder', 'Powerful appliance for quick kitchen prep.', 'Multi-jar mixer grinder with stainless steel blades and overload protection.', 3599.00, 4499.00, 12, 'https://images.unsplash.com/photo-1570222094114-d054a817e56b?auto=format&fit=crop&w=1200&q=80', 1, c.`Id`, UTC_TIMESTAMP(6), NULL
FROM `Categories` c
WHERE c.`Name` = 'Appliances'
  AND NOT EXISTS (SELECT 1 FROM `Products` WHERE `Slug` = 'mixer-grinder');

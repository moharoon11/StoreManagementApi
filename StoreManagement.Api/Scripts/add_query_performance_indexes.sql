-- Query-performance indexes for the StoreManagement API.
-- Run this once against the StoreManagement database used by the API.
-- The checks make this safe to run again.

SET @sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'Categories'
       AND index_name = 'idx_categories_user_name') = 0,
    'ALTER TABLE `Categories` ADD INDEX `idx_categories_user_name` (`UserId`, `Name`)',
    'SELECT 1'
);
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'Products'
       AND index_name = 'idx_products_user_created') = 0,
    'ALTER TABLE `Products` ADD INDEX `idx_products_user_created` (`UserId`, `CreatedAt`)',
    'SELECT 1'
);
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'StockMovements'
       AND index_name = 'idx_stockmovements_user_created') = 0,
    'ALTER TABLE `StockMovements` ADD INDEX `idx_stockmovements_user_created` (`UserId`, `CreatedAt`)',
    'SELECT 1'
);
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

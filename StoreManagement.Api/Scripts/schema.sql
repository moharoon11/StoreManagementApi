-- Store Management, Billing and Stock Management Database Schema
-- Compatible with MySQL 8.0+

CREATE DATABASE IF NOT EXISTS `store_management_db` DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE `store_management_db`;

-- 1. Users Table
CREATE TABLE IF NOT EXISTS `Users` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `Username` VARCHAR(100) NOT NULL UNIQUE,
    `PasswordHash` VARCHAR(255) NOT NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP,
    `UpdatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 2. StoreProfiles Table
CREATE TABLE IF NOT EXISTS `StoreProfiles` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `UserId` INT NOT NULL UNIQUE,
    `StoreName` VARCHAR(150) NOT NULL,
    `OwnerName` VARCHAR(150) NOT NULL,
    `LogoUrl` VARCHAR(500) DEFAULT NULL,
    `Address` TEXT DEFAULT NULL,
    `City` VARCHAR(100) DEFAULT NULL,
    `District` VARCHAR(100) DEFAULT NULL,
    `Pincode` VARCHAR(20) DEFAULT NULL,
    `Email` VARCHAR(150) DEFAULT NULL,
    `GstNumber` VARCHAR(50) DEFAULT NULL,
    `Phone` VARCHAR(20) DEFAULT NULL,
    `AlternatePhone` VARCHAR(20) DEFAULT NULL,
    `AboutUs` TEXT DEFAULT NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP,
    `UpdatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT `fk_storeprofiles_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 3. Categories Table
CREATE TABLE IF NOT EXISTS `Categories` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `UserId` INT NOT NULL,
    `Name` VARCHAR(100) NOT NULL,
    `ImageUrl` VARCHAR(500) DEFAULT NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP,
    `UpdatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT `fk_categories_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE,
    INDEX `idx_categories_user` (`UserId`),
    INDEX `idx_categories_user_name` (`UserId`, `Name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 4. Products Table
CREATE TABLE IF NOT EXISTS `Products` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `UserId` INT NOT NULL,
    `CategoryId` INT NOT NULL,
    `Name` VARCHAR(150) NOT NULL,
    `ImageUrl` VARCHAR(500) DEFAULT NULL,
    `CostPrice` DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    `SellingPrice` DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    `StockQuantity` DECIMAL(18,3) NOT NULL DEFAULT 0.000,
    `SoldsCount` DECIMAL(18,3) NOT NULL DEFAULT 0.000,
    `Unit` VARCHAR(20) NOT NULL DEFAULT 'Piece',
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP,
    `UpdatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT `fk_products_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `fk_products_category` FOREIGN KEY (`CategoryId`) REFERENCES `Categories` (`Id`) ON DELETE RESTRICT,
    INDEX `idx_products_user` (`UserId`),
    INDEX `idx_products_category` (`CategoryId`),
    INDEX `idx_products_name` (`Name`),
    INDEX `idx_products_solds` (`SoldsCount` DESC),
    INDEX `idx_products_user_created` (`UserId`, `CreatedAt`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 5. Favourites Table
CREATE TABLE IF NOT EXISTS `Favourites` (
    `UserId` INT NOT NULL,
    `ProductId` INT NOT NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`UserId`, `ProductId`),
    CONSTRAINT `fk_favourites_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `fk_favourites_product` FOREIGN KEY (`ProductId`) REFERENCES `Products` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 6. Invoices Table
CREATE TABLE IF NOT EXISTS `Invoices` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `UserId` INT NOT NULL,
    `InvoiceNumber` VARCHAR(50) NOT NULL,
    `CustomerName` VARCHAR(150) NOT NULL,
    `CustomerMobileNumber` VARCHAR(20) NOT NULL,
    `Subtotal` DECIMAL(18,2) NOT NULL,
    `DiscountType` VARCHAR(20) NULL,
    `DiscountValue` DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    `DiscountAmount` DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    `GrandTotal` DECIMAL(18,2) NOT NULL,
    `IsReceived` TINYINT(1) NOT NULL DEFAULT 1,
    `AmountReceived` DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    `BalanceDue` DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    `InvoiceDate` DATE DEFAULT NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT `fk_invoices_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE,
    INDEX `idx_invoices_user_date` (`UserId`, `InvoiceDate`),
    INDEX `idx_invoices_created_at` (`UserId`, `CreatedAt`),
    UNIQUE KEY `uq_invoices_user_invoice_number` (`UserId`, `InvoiceNumber`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Per-store sequential invoice number allocation.
CREATE TABLE IF NOT EXISTS `InvoiceNumberCounters` (
    `UserId` INT NOT NULL PRIMARY KEY,
    `LastInvoiceNumber` INT NOT NULL DEFAULT 0,
    CONSTRAINT `fk_invoicenumbercounters_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 7. InvoiceItems Table
CREATE TABLE IF NOT EXISTS `InvoiceItems` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `InvoiceId` INT NOT NULL,
    `ProductId` INT NULL,
    `ProductName` VARCHAR(150) NULL,
    `Quantity` DECIMAL(18,3) NOT NULL,
    `Unit` VARCHAR(20) NOT NULL DEFAULT 'Piece',
    `SellingPrice` DECIMAL(18,2) NOT NULL,
    `Total` DECIMAL(18,2) NOT NULL,
    CONSTRAINT `fk_invoiceitems_invoice` FOREIGN KEY (`InvoiceId`) REFERENCES `Invoices` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `fk_invoiceitems_product` FOREIGN KEY (`ProductId`) REFERENCES `Products` (`Id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 8. StockMovements Table
CREATE TABLE IF NOT EXISTS `StockMovements` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `UserId` INT NOT NULL,
    `ProductId` INT NOT NULL,
    `PreviousQuantity` DECIMAL(18,3) NOT NULL,
    `QuantityChanged` DECIMAL(18,3) NOT NULL,
    `NewQuantity` DECIMAL(18,3) NOT NULL,
    `Reason` ENUM('SALE', 'STOCK_ADDED', 'MANUAL_ADJUSTMENT', 'RETURN', 'BILL_UPLOAD') NOT NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT `fk_stockmovements_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `fk_stockmovements_product` FOREIGN KEY (`ProductId`) REFERENCES `Products` (`Id`) ON DELETE CASCADE,
    INDEX `idx_stockmovements_user` (`UserId`, `ProductId`),
    INDEX `idx_stockmovements_user_created` (`UserId`, `CreatedAt`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 9. Password-reset OTPs. OTPs and reset authorizations are HMAC-SHA-256 hashes only.
CREATE TABLE IF NOT EXISTS `PasswordResetOtps` (
    `Id` BIGINT AUTO_INCREMENT PRIMARY KEY,
    `UserId` INT NOT NULL,
    `Username` VARCHAR(100) NOT NULL,
    `Email` VARCHAR(150) NOT NULL,
    `OtpHmacHash` CHAR(64) NOT NULL,
    `ResetTokenHmacHash` CHAR(64) NULL,
    `CreatedAt` DATETIME NOT NULL,
    `ExpiresAt` DATETIME NOT NULL,
    `FailedAttempts` TINYINT UNSIGNED NOT NULL DEFAULT 0,
    `VerifiedAt` DATETIME NULL,
    `UsedAt` DATETIME NULL,
    `InvalidatedAt` DATETIME NULL,
    CONSTRAINT `fk_passwordresetotps_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE,
    UNIQUE KEY `uq_passwordresetotps_reset_token_hmac_hash` (`ResetTokenHmacHash`),
    INDEX `idx_passwordresetotps_user_created` (`UserId`, `CreatedAt`),
    INDEX `idx_passwordresetotps_expiry` (`ExpiresAt`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ============================================================================
-- MIGRATION SCRIPT FOR EXISTING DATABASES
-- Run the following statements if deploying to an existing database:
-- ============================================================================
-- ALTER TABLE `Invoices` ADD COLUMN `IsReceived` TINYINT(1) NOT NULL DEFAULT 1;
-- ALTER TABLE `Invoices` ADD COLUMN `AmountReceived` DECIMAL(18,2) NOT NULL DEFAULT 0.00;
-- ALTER TABLE `Invoices` ADD COLUMN `BalanceDue` DECIMAL(18,2) NOT NULL DEFAULT 0.00;

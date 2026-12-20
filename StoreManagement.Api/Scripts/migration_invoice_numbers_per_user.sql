-- Existing invoice numbers are preserved. New invoice numbers start at INV-1 per user.
ALTER TABLE `Invoices` DROP INDEX `InvoiceNumber`;
ALTER TABLE `Invoices` ADD UNIQUE KEY `uq_invoices_user_invoice_number` (`UserId`, `InvoiceNumber`);
CREATE TABLE IF NOT EXISTS `InvoiceNumberCounters` (
    `UserId` INT NOT NULL PRIMARY KEY,
    `LastInvoiceNumber` INT NOT NULL DEFAULT 0,
    CONSTRAINT `fk_invoicenumbercounters_user` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

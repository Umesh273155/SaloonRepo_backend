CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) NOT NULL,
    `ProductVersion` varchar(32) NOT NULL,
    PRIMARY KEY (`MigrationId`)
);

START TRANSACTION;
CREATE TABLE `Designations` (
    `DesignationId` int NOT NULL AUTO_INCREMENT,
    `DesignationName` varchar(100) NOT NULL,
    `IsActive` tinyint(1) NOT NULL,
    PRIMARY KEY (`DesignationId`)
);

CREATE TABLE `Roles` (
    `RoleId` int NOT NULL AUTO_INCREMENT,
    `RoleName` varchar(50) NOT NULL,
    `Description` varchar(250) NULL,
    PRIMARY KEY (`RoleId`)
);

CREATE TABLE `Salons` (
    `SalonId` int NOT NULL AUTO_INCREMENT,
    `SalonName` varchar(150) NOT NULL,
    `SalonType` longtext NOT NULL,
    `Website` longtext NULL,
    `Description` varchar(500) NULL,
    `LogoUrl` varchar(500) NULL,
    `Phone` varchar(20) NOT NULL,
    `Email` varchar(150) NULL,
    `Address` varchar(300) NULL,
    `City` varchar(100) NULL,
    `State` varchar(100) NULL,
    `Pincode` varchar(10) NULL,
    `IsActive` tinyint(1) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`SalonId`)
);

CREATE TABLE `ServiceCategories` (
    `CategoryId` int NOT NULL AUTO_INCREMENT,
    `CategoryName` varchar(100) NOT NULL,
    `Description` varchar(500) NULL,
    `IsActive` tinyint(1) NOT NULL DEFAULT TRUE,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`CategoryId`)
);

CREATE TABLE `AppointmentPreferences` (
    `AppointmentPreferenceId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `AppointmentDuration` int NOT NULL,
    `AdvanceBookingDays` int NOT NULL,
    `CancellationHours` int NOT NULL,
    `TimeZone` varchar(100) NOT NULL,
    `OnlineBooking` tinyint(1) NOT NULL,
    `RequireConfirmation` tinyint(1) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`AppointmentPreferenceId`),
    CONSTRAINT `FK_AppointmentPreferences_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE CASCADE
);

CREATE TABLE `Customers` (
    `CustomerId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `CustomerName` varchar(100) NOT NULL,
    `Email` varchar(150) NULL,
    `Phone` varchar(15) NOT NULL,
    `CustomerType` varchar(20) NOT NULL DEFAULT 'New',
    `IsActive` tinyint(1) NOT NULL DEFAULT TRUE,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NULL,
    PRIMARY KEY (`CustomerId`),
    CONSTRAINT `FK_Customers_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE TABLE `SalonBusinessHours` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `Day` longtext NOT NULL,
    `IsOpen` tinyint(1) NOT NULL,
    `OpenTime` time(6) NOT NULL,
    `CloseTime` time(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_SalonBusinessHours_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE CASCADE
);

CREATE TABLE `SalonNotificationPreferences` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `AppointmentNotifications` tinyint(1) NOT NULL,
    `PaymentNotifications` tinyint(1) NOT NULL,
    `StockNotifications` tinyint(1) NOT NULL,
    `EmailNotifications` tinyint(1) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_SalonNotificationPreferences_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE CASCADE
);

CREATE TABLE `Staff` (
    `StaffId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `FullName` varchar(150) NOT NULL,
    `Phone` varchar(15) NULL,
    `Email` varchar(150) NULL,
    `ProfileImage` varchar(500) NULL,
    `DesignationId` int NOT NULL,
    `JoiningDate` datetime(6) NULL,
    `Salary` decimal(10,2) NOT NULL,
    `IsActive` tinyint(1) NOT NULL DEFAULT TRUE,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`StaffId`),
    CONSTRAINT `FK_Staff_Designations_DesignationId` FOREIGN KEY (`DesignationId`) REFERENCES `Designations` (`DesignationId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Staff_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE TABLE `Users` (
    `UserId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NULL,
    `RoleId` int NOT NULL,
    `FullName` varchar(150) NOT NULL,
    `Email` varchar(150) NOT NULL,
    `Phone` varchar(20) NULL,
    `PasswordHash` varchar(500) NOT NULL,
    `ProfileImage` longtext NULL,
    `IsActive` tinyint(1) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `IsEmailVerified` tinyint(1) NOT NULL DEFAULT FALSE,
    PRIMARY KEY (`UserId`),
    CONSTRAINT `FK_Users_Roles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `Roles` (`RoleId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Users_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE TABLE `Services` (
    `ServiceId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `ServiceName` varchar(150) NOT NULL,
    `Description` varchar(500) NULL,
    `CategoryId` int NOT NULL,
    `DurationMinutes` int NOT NULL,
    `Price` decimal(10,2) NOT NULL,
    `IsActive` tinyint(1) NOT NULL DEFAULT TRUE,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`ServiceId`),
    CONSTRAINT `FK_Services_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Services_ServiceCategories_CategoryId` FOREIGN KEY (`CategoryId`) REFERENCES `ServiceCategories` (`CategoryId`) ON DELETE RESTRICT
);

CREATE TABLE `EmailOtps` (
    `EmailOtpId` int NOT NULL AUTO_INCREMENT,
    `UserId` int NOT NULL,
    `OtpHash` varchar(500) NOT NULL,
    `ExpiresAt` datetime(6) NOT NULL,
    `Attempts` int NOT NULL DEFAULT 0,
    `IsUsed` tinyint(1) NOT NULL DEFAULT FALSE,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`EmailOtpId`),
    CONSTRAINT `FK_EmailOtps_Users_UserId` FOREIGN KEY (`UserId`) REFERENCES `Users` (`UserId`) ON DELETE CASCADE
);

CREATE TABLE `PasswordResetTokens` (
    `PasswordResetTokenId` int NOT NULL AUTO_INCREMENT,
    `UserId` int NOT NULL,
    `TokenHash` varchar(64) NOT NULL,
    `ExpiresAt` datetime(6) NOT NULL,
    `IsUsed` tinyint(1) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`PasswordResetTokenId`),
    CONSTRAINT `FK_PasswordResetTokens_Users_UserId` FOREIGN KEY (`UserId`) REFERENCES `Users` (`UserId`) ON DELETE CASCADE
);

CREATE TABLE `Appointments` (
    `AppointmentId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `CustomerId` int NULL,
    `CustomerName` varchar(150) NOT NULL,
    `CustomerPhone` varchar(15) NOT NULL,
    `ServiceId` int NOT NULL,
    `StaffId` int NOT NULL,
    `AppointmentDate` datetime(6) NOT NULL,
    `AppointmentTime` time(6) NOT NULL,
    `Amount` decimal(10,2) NOT NULL,
    `Status` varchar(30) NOT NULL DEFAULT 'Pending',
    `Notes` varchar(500) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`AppointmentId`),
    CONSTRAINT `FK_Appointments_Customers_CustomerId` FOREIGN KEY (`CustomerId`) REFERENCES `Customers` (`CustomerId`) ON DELETE SET NULL,
    CONSTRAINT `FK_Appointments_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Appointments_Services_ServiceId` FOREIGN KEY (`ServiceId`) REFERENCES `Services` (`ServiceId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Appointments_Staff_StaffId` FOREIGN KEY (`StaffId`) REFERENCES `Staff` (`StaffId`) ON DELETE RESTRICT
);

INSERT INTO `Designations` (`DesignationId`, `DesignationName`, `IsActive`)
VALUES (1, 'Manager', TRUE);
SELECT ROW_COUNT();

INSERT INTO `Designations` (`DesignationId`, `DesignationName`, `IsActive`)
VALUES (2, 'Senior Beautician', TRUE);
SELECT ROW_COUNT();

INSERT INTO `Designations` (`DesignationId`, `DesignationName`, `IsActive`)
VALUES (3, 'Beautician', TRUE);
SELECT ROW_COUNT();

INSERT INTO `Designations` (`DesignationId`, `DesignationName`, `IsActive`)
VALUES (4, 'Hair Stylist', TRUE);
SELECT ROW_COUNT();

INSERT INTO `Designations` (`DesignationId`, `DesignationName`, `IsActive`)
VALUES (5, 'Makeup Artist', TRUE);
SELECT ROW_COUNT();

INSERT INTO `Designations` (`DesignationId`, `DesignationName`, `IsActive`)
VALUES (6, 'Nail Artist', TRUE);
SELECT ROW_COUNT();

INSERT INTO `Designations` (`DesignationId`, `DesignationName`, `IsActive`)
VALUES (7, 'Receptionist', TRUE);
SELECT ROW_COUNT();

INSERT INTO `Designations` (`DesignationId`, `DesignationName`, `IsActive`)
VALUES (8, 'Tattoo Artist', TRUE);
SELECT ROW_COUNT();


INSERT INTO `Roles` (`RoleId`, `Description`, `RoleName`)
VALUES (1, NULL, 'SuperAdmin');
SELECT ROW_COUNT();

INSERT INTO `Roles` (`RoleId`, `Description`, `RoleName`)
VALUES (2, NULL, 'SalonOwner');
SELECT ROW_COUNT();

INSERT INTO `Roles` (`RoleId`, `Description`, `RoleName`)
VALUES (3, NULL, 'Manager');
SELECT ROW_COUNT();

INSERT INTO `Roles` (`RoleId`, `Description`, `RoleName`)
VALUES (4, NULL, 'Receptionist');
SELECT ROW_COUNT();

INSERT INTO `Roles` (`RoleId`, `Description`, `RoleName`)
VALUES (5, NULL, 'Staff');
SELECT ROW_COUNT();


INSERT INTO `ServiceCategories` (`CategoryId`, `CategoryName`, `CreatedAt`, `Description`, `IsActive`)
VALUES (1, 'Hair', '2026-11-26 00:00:00.000000', 'Hair cutting, styling and hair treatments', TRUE);
SELECT ROW_COUNT();

INSERT INTO `ServiceCategories` (`CategoryId`, `CategoryName`, `CreatedAt`, `Description`, `IsActive`)
VALUES (2, 'Skin Care', '2026-11-26 00:00:00.000000', 'Facial, cleanup and skincare treatments', TRUE);
SELECT ROW_COUNT();

INSERT INTO `ServiceCategories` (`CategoryId`, `CategoryName`, `CreatedAt`, `Description`, `IsActive`)
VALUES (3, 'Nail Care', '2026-11-26 00:00:00.000000', 'Nail extensions, nail art and nail treatments', TRUE);
SELECT ROW_COUNT();

INSERT INTO `ServiceCategories` (`CategoryId`, `CategoryName`, `CreatedAt`, `Description`, `IsActive`)
VALUES (4, 'Tattoo', '2026-11-26 00:00:00.000000', 'Tattoo designing and tattoo services', TRUE);
SELECT ROW_COUNT();

INSERT INTO `ServiceCategories` (`CategoryId`, `CategoryName`, `CreatedAt`, `Description`, `IsActive`)
VALUES (5, 'Makeup', '2026-11-26 00:00:00.000000', 'Party makeup, bridal makeup and professional makeup', TRUE);
SELECT ROW_COUNT();

INSERT INTO `ServiceCategories` (`CategoryId`, `CategoryName`, `CreatedAt`, `Description`, `IsActive`)
VALUES (6, 'Waxing', '2026-11-26 00:00:00.000000', 'Facial and body waxing services', TRUE);
SELECT ROW_COUNT();

INSERT INTO `ServiceCategories` (`CategoryId`, `CategoryName`, `CreatedAt`, `Description`, `IsActive`)
VALUES (7, 'Threading', '2026-11-26 00:00:00.000000', 'Eyebrow, upper lip and facial threading', TRUE);
SELECT ROW_COUNT();

INSERT INTO `ServiceCategories` (`CategoryId`, `CategoryName`, `CreatedAt`, `Description`, `IsActive`)
VALUES (8, 'Spa & Massage', '2026-11-26 00:00:00.000000', 'Hair spa, body massage and relaxation treatments', TRUE);
SELECT ROW_COUNT();


CREATE UNIQUE INDEX `IX_AppointmentPreferences_SalonId` ON `AppointmentPreferences` (`SalonId`);

CREATE INDEX `IX_Appointments_CustomerId` ON `Appointments` (`CustomerId`);

CREATE INDEX `IX_Appointments_SalonId_AppointmentDate` ON `Appointments` (`SalonId`, `AppointmentDate`);

CREATE INDEX `IX_Appointments_ServiceId` ON `Appointments` (`ServiceId`);

CREATE INDEX `IX_Appointments_StaffId_AppointmentDate_AppointmentTime` ON `Appointments` (`StaffId`, `AppointmentDate`, `AppointmentTime`);

CREATE UNIQUE INDEX `IX_Customers_SalonId_Phone` ON `Customers` (`SalonId`, `Phone`);

CREATE UNIQUE INDEX `IX_Designations_DesignationName` ON `Designations` (`DesignationName`);

CREATE INDEX `IX_EmailOtps_UserId` ON `EmailOtps` (`UserId`);

CREATE UNIQUE INDEX `IX_PasswordResetTokens_TokenHash` ON `PasswordResetTokens` (`TokenHash`);

CREATE INDEX `IX_PasswordResetTokens_UserId_IsUsed` ON `PasswordResetTokens` (`UserId`, `IsUsed`);

CREATE UNIQUE INDEX `IX_Roles_RoleName` ON `Roles` (`RoleName`);

CREATE INDEX `IX_SalonBusinessHours_SalonId` ON `SalonBusinessHours` (`SalonId`);

CREATE UNIQUE INDEX `IX_SalonNotificationPreferences_SalonId` ON `SalonNotificationPreferences` (`SalonId`);

CREATE UNIQUE INDEX `IX_ServiceCategories_CategoryName` ON `ServiceCategories` (`CategoryName`);

CREATE INDEX `IX_Services_CategoryId` ON `Services` (`CategoryId`);

CREATE INDEX `IX_Services_SalonId_IsActive` ON `Services` (`SalonId`, `IsActive`);

CREATE INDEX `IX_Staff_DesignationId` ON `Staff` (`DesignationId`);

CREATE INDEX `IX_Staff_SalonId_Email` ON `Staff` (`SalonId`, `Email`);

CREATE INDEX `IX_Staff_SalonId_Phone` ON `Staff` (`SalonId`, `Phone`);

CREATE UNIQUE INDEX `IX_Users_Email` ON `Users` (`Email`);

CREATE INDEX `IX_Users_RoleId` ON `Users` (`RoleId`);

CREATE INDEX `IX_Users_SalonId` ON `Users` (`SalonId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261129113644_InitialMigration', '10.0.12');

CREATE TABLE `Payments` (
    `PaymentId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `AppointmentId` int NOT NULL,
    `CustomerId` int NULL,
    `InvoiceNumber` varchar(50) NOT NULL,
    `Amount` decimal(10,2) NOT NULL,
    `PaymentMethod` varchar(30) NOT NULL,
    `Status` varchar(30) NOT NULL DEFAULT 'Pending',
    `PaymentDate` datetime(6) NULL,
    `Notes` varchar(500) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NULL,
    PRIMARY KEY (`PaymentId`),
    CONSTRAINT `FK_Payments_Appointments_AppointmentId` FOREIGN KEY (`AppointmentId`) REFERENCES `Appointments` (`AppointmentId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Payments_Customers_CustomerId` FOREIGN KEY (`CustomerId`) REFERENCES `Customers` (`CustomerId`) ON DELETE SET NULL,
    CONSTRAINT `FK_Payments_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE TABLE `Refunds` (
    `RefundId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `PaymentId` int NOT NULL,
    `RefundAmount` decimal(10,2) NOT NULL,
    `Reason` varchar(500) NULL,
    `RefundDate` datetime(6) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`RefundId`),
    CONSTRAINT `FK_Refunds_Payments_PaymentId` FOREIGN KEY (`PaymentId`) REFERENCES `Payments` (`PaymentId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Refunds_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE INDEX `IX_Payments_AppointmentId` ON `Payments` (`AppointmentId`);

CREATE INDEX `IX_Payments_CustomerId` ON `Payments` (`CustomerId`);

CREATE UNIQUE INDEX `IX_Payments_SalonId_InvoiceNumber` ON `Payments` (`SalonId`, `InvoiceNumber`);

CREATE INDEX `IX_Refunds_PaymentId` ON `Refunds` (`PaymentId`);

CREATE INDEX `IX_Refunds_SalonId_PaymentId` ON `Refunds` (`SalonId`, `PaymentId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261201084024_AddBillingModule', '10.0.12');

CREATE TABLE `GalleryMedia` (
    `GalleryMediaId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `Title` varchar(150) NOT NULL,
    `Description` varchar(500) NULL,
    `MediaType` varchar(20) NOT NULL,
    `Category` varchar(100) NOT NULL,
    `MediaUrl` varchar(500) NOT NULL,
    `ThumbnailUrl` varchar(500) NULL,
    `IsActive` tinyint(1) NOT NULL DEFAULT TRUE,
    `DisplayOrder` int NOT NULL DEFAULT 0,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`GalleryMediaId`),
    CONSTRAINT `FK_GalleryMedia_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE INDEX `IX_GalleryMedia_SalonId_Category` ON `GalleryMedia` (`SalonId`, `Category`);

CREATE INDEX `IX_GalleryMedia_SalonId_IsActive` ON `GalleryMedia` (`SalonId`, `IsActive`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261202164436_AddGalleryMedia', '10.0.12');

ALTER TABLE `Services` ADD `ImageUrl` varchar(500) NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261203115207_AddServiceImageUrl', '10.0.12');

CREATE TABLE `ContactInquiries` (
    `ContactInquiryId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `Name` varchar(100) NOT NULL,
    `Email` varchar(150) NOT NULL,
    `Phone` varchar(15) NOT NULL,
    `Subject` varchar(100) NOT NULL,
    `Message` varchar(2000) NOT NULL,
    `Status` varchar(30) NOT NULL DEFAULT 'New',
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NULL,
    PRIMARY KEY (`ContactInquiryId`)
);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261204103210_AddContactInquiries', '10.0.12');

ALTER TABLE `Appointments` ADD `CustomerEmail` longtext NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261204123937_AddCustomerEmailToAppointment', '10.0.12');

ALTER TABLE `Appointments` MODIFY `CustomerEmail` varchar(254) NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261204130515_SetAppointmentCustomerEmailMaxLength', '10.0.12');

ALTER TABLE `Appointments` ADD `DiscountAmount` decimal(10,2) NOT NULL DEFAULT 0.0;

ALTER TABLE `Appointments` ADD `FinalAmount` decimal(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE `Appointments` ADD `OriginalAmount` decimal(10,2) NOT NULL DEFAULT 0.0;

CREATE TABLE `Coupons` (
    `CouponId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `Code` varchar(50) NOT NULL,
    `Description` varchar(300) NOT NULL,
    `DiscountType` varchar(20) NOT NULL,
    `DiscountValue` decimal(10,2) NOT NULL,
    `MinimumBookingAmount` decimal(10,2) NOT NULL,
    `MaximumDiscount` decimal(10,2) NULL,
    `StartDate` datetime(6) NOT NULL,
    `ExpiryDate` datetime(6) NOT NULL,
    `UsageLimit` int NULL,
    `PerCustomerLimit` int NOT NULL,
    `Eligibility` varchar(30) NOT NULL,
    `IsActive` tinyint(1) NOT NULL DEFAULT TRUE,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NULL,
    PRIMARY KEY (`CouponId`),
    CONSTRAINT `FK_Coupons_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE TABLE `CouponUsages` (
    `CouponUsageId` int NOT NULL AUTO_INCREMENT,
    `CouponId` int NOT NULL,
    `AppointmentId` int NOT NULL,
    `CustomerId` int NULL,
    `CustomerEmail` varchar(254) NULL,
    `CustomerPhone` varchar(20) NULL,
    `CouponCode` varchar(50) NOT NULL,
    `OriginalAmount` decimal(10,2) NOT NULL,
    `DiscountAmount` decimal(10,2) NOT NULL,
    `FinalAmount` decimal(10,2) NOT NULL,
    `UsedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`CouponUsageId`),
    CONSTRAINT `FK_CouponUsages_Appointments_AppointmentId` FOREIGN KEY (`AppointmentId`) REFERENCES `Appointments` (`AppointmentId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_CouponUsages_Coupons_CouponId` FOREIGN KEY (`CouponId`) REFERENCES `Coupons` (`CouponId`) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX `IX_Coupons_SalonId_Code` ON `Coupons` (`SalonId`, `Code`);

CREATE UNIQUE INDEX `IX_CouponUsages_AppointmentId` ON `CouponUsages` (`AppointmentId`);

CREATE INDEX `IX_CouponUsages_CouponId` ON `CouponUsages` (`CouponId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261205083851_AddCouponAmountFields', '10.0.12');

CREATE TABLE `Offers` (
    `OfferId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `Title` varchar(150) NOT NULL,
    `Description` varchar(1000) NOT NULL,
    `DiscountType` varchar(20) NOT NULL,
    `DiscountValue` decimal(18,2) NOT NULL,
    `StartDate` datetime(6) NOT NULL,
    `ExpiryDate` datetime(6) NOT NULL,
    `IsActive` tinyint(1) NOT NULL DEFAULT TRUE,
    `IsPublished` tinyint(1) NOT NULL DEFAULT FALSE,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NULL,
    PRIMARY KEY (`OfferId`),
    CONSTRAINT `FK_Offers_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE INDEX `IX_Offers_SalonId` ON `Offers` (`SalonId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261210174029_AddOffersTables', '10.0.12');

ALTER TABLE `Customers` ADD `IsMarketingConsent` tinyint(1) NOT NULL DEFAULT TRUE;

ALTER TABLE `Customers` ADD `MarketingConsentAt` datetime(6) NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261210185649_AddCustomerMarketingConsent', '10.0.12');

CREATE TABLE `OfferEmailLogs` (
    `OfferEmailLogId` int NOT NULL AUTO_INCREMENT,
    `SalonId` int NOT NULL,
    `OfferId` int NOT NULL,
    `CustomerId` int NOT NULL,
    `Email` varchar(255) NOT NULL,
    `Status` varchar(20) NOT NULL DEFAULT 'Pending',
    `SentAt` datetime(6) NULL,
    `ErrorMessage` varchar(2000) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`OfferEmailLogId`),
    CONSTRAINT `FK_OfferEmailLogs_Customers_CustomerId` FOREIGN KEY (`CustomerId`) REFERENCES `Customers` (`CustomerId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_OfferEmailLogs_Offers_OfferId` FOREIGN KEY (`OfferId`) REFERENCES `Offers` (`OfferId`) ON DELETE RESTRICT,
    CONSTRAINT `FK_OfferEmailLogs_Salons_SalonId` FOREIGN KEY (`SalonId`) REFERENCES `Salons` (`SalonId`) ON DELETE RESTRICT
);

CREATE INDEX `IX_OfferEmailLogs_CustomerId` ON `OfferEmailLogs` (`CustomerId`);

CREATE UNIQUE INDEX `IX_OfferEmailLogs_OfferId_CustomerId` ON `OfferEmailLogs` (`OfferId`, `CustomerId`);

CREATE INDEX `IX_OfferEmailLogs_SalonId` ON `OfferEmailLogs` (`SalonId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261210190121_AddOfferEmailLogs', '10.0.12');

COMMIT;


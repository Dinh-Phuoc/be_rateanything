CREATE TABLE IF NOT EXISTS `Logs` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `Timestamp` datetime(6) NOT NULL,
    `Level` varchar(20) NOT NULL,
    `Message` text NOT NULL,
    `Exception` text,
    `Properties` json DEFAULT NULL,
    `SourceContext` varchar(255) DEFAULT NULL,
    `RequestPath` varchar(500) DEFAULT NULL,
    `UserId` varchar(450) DEFAULT NULL,
    PRIMARY KEY (`Id`),
    KEY `idx_timestamp` (`Timestamp`),
    KEY `idx_level` (`Level`),
    KEY `idx_userid` (`UserId`)
) ENGINE = InnoDB AUTO_INCREMENT = 4860 DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_0900_ai_ci
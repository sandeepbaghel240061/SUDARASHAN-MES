DECLARE
V_COUNT INTEGER;
BEGIN
SELECT COUNT(TABLE_NAME) INTO V_COUNT from USER_TABLES where TABLE_NAME = '__EFMigrationsHistory_Archive';
IF V_COUNT = 0 THEN
Begin
BEGIN 
EXECUTE IMMEDIATE 'CREATE TABLE 
"__EFMigrationsHistory_Archive" (
    "MigrationId" NVARCHAR2(150) NOT NULL,
    "ProductVersion" NVARCHAR2(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory_Archive" PRIMARY KEY ("MigrationId")
)';
END;

End;

END IF;
EXCEPTION
WHEN OTHERS THEN
    IF(SQLCODE != -942)THEN
        RAISE;
    END IF;
END;
/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_ActionExecutions" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "EdgeGatewayId" RAW(16) NOT NULL,
        "ActionGroupId" RAW(16) NOT NULL,
        "GroupCode" NVARCHAR2(50),
        "ActionCode" NVARCHAR2(50),
        "Trigger" NVARCHAR2(20),
        "Status" NVARCHAR2(20),
        "Attempts" NUMBER(10) NOT NULL,
        "SnapshotJson" NCLOB,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Error" NVARCHAR2(1000),
        "Result" NVARCHAR2(500),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_ActionExecutions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_CustomRows" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "CustomTableId" RAW(16) NOT NULL,
        "TableCode" NVARCHAR2(50),
        "DataJson" NCLOB,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_CustomRows" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_IntegrationMessages" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "ConnectionCode" NVARCHAR2(50),
        "Direction" NVARCHAR2(20),
        "EntityType" NVARCHAR2(50),
        "EventType" NVARCHAR2(100),
        "BusinessKey" NVARCHAR2(100),
        "IdempotencyKey" NVARCHAR2(200),
        "Payload" NCLOB,
        "Status" NVARCHAR2(20),
        "AttemptCount" NUMBER(10) NOT NULL,
        "ReceivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ResponseStatusCode" NUMBER(10),
        "ErrorMessage" NVARCHAR2(2000),
        "ResultReference" NVARCHAR2(200),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_IntegrationMessages" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_InventoryMovements" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Type" NVARCHAR2(50),
        "PlantId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "LotId" RAW(16),
        "SerialUnitId" RAW(16),
        "FromLocationId" RAW(16),
        "ToLocationId" RAW(16),
        "Quantity" DECIMAL(18,6) NOT NULL,
        "UomId" RAW(16) NOT NULL,
        "ProductionOrderId" RAW(16),
        "OrderComponentId" RAW(16),
        "OperationNumber" NUMBER(10),
        "Reason" NVARCHAR2(500),
        "Reference" NVARCHAR2(100),
        "PostedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "PostedBy" NVARCHAR2(256),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_InventoryMovements" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_MachineAlarms" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "AlarmRuleId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Message" NVARCHAR2(500),
        "Severity" NVARCHAR2(20),
        "TriggerValue" NVARCHAR2(100),
        "RaisedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ClearedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "AcknowledgedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "AcknowledgedBy" NVARCHAR2(256),
        "AndonCallId" RAW(16),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_MachineAlarms" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_MachineEvents" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "ConnectionId" RAW(16),
        "Kind" NVARCHAR2(20),
        "Message" NVARCHAR2(1000),
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_MachineEvents" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_ProcessSteps" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ProcessInstanceId" RAW(16) NOT NULL,
        "InstanceNumber" NVARCHAR2(50),
        "ProcessCode" NVARCHAR2(50),
        "Sequence" NUMBER(10) NOT NULL,
        "NodeId" NVARCHAR2(50),
        "NodeName" NVARCHAR2(200),
        "ActivityType" NVARCHAR2(100),
        "Outcome" NVARCHAR2(20),
        "OutcomeName" NVARCHAR2(100),
        "Message" NVARCHAR2(2000),
        "Attempt" NUMBER(10) NOT NULL,
        "StartedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "FinishedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Actor" NVARCHAR2(256),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_ProcessSteps" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_ProductionOrders" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Type" NVARCHAR2(20),
        "Status" NVARCHAR2(20),
        "ProductCode" NVARCHAR2(50),
        "ProductName" NVARCHAR2(200),
        "PlantCode" NVARCHAR2(50),
        "Quantity" DECIMAL(18,6) NOT NULL,
        "GoodQuantity" DECIMAL(18,6) NOT NULL,
        "ScrapQuantity" DECIMAL(18,6) NOT NULL,
        "ExternalReference" NVARCHAR2(100),
        "BatchNumber" NVARCHAR2(50),
        "Priority" NUMBER(10) NOT NULL,
        "DueDate" TIMESTAMP(7) WITH TIME ZONE,
        "ActualStart" TIMESTAMP(7) WITH TIME ZONE,
        "ActualEnd" TIMESTAMP(7) WITH TIME ZONE,
        "FinishedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "SnapshotJson" NCLOB,
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_ProductionOrders" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_QualityMeasurements" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Source" NVARCHAR2(50),
        "MaterialId" RAW(16),
        "PlantId" RAW(16),
        "InspectionLotId" RAW(16),
        "InspectionResultId" RAW(16),
        "InspectionCharacteristicId" RAW(16),
        "ProductionOrderId" RAW(16),
        "OrderOperationId" RAW(16),
        "QualityCheckpointId" RAW(16),
        "MachineId" RAW(16),
        "CharacteristicName" NVARCHAR2(200),
        "LowerLimit" DECIMAL(18,6),
        "UpperLimit" DECIMAL(18,6),
        "SampleNumber" NUMBER(10) NOT NULL,
        "Value" DECIMAL(18,6),
        "IsConforming" NUMBER(1) NOT NULL,
        "SerialNumber" NVARCHAR2(50),
        "DefectCodeId" RAW(16),
        "Comment" NVARCHAR2(500),
        "IsValid" NUMBER(1) NOT NULL,
        "RecordedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RecordedBy" NVARCHAR2(256),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_QualityMeasurements" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_ReasonUsages" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ReasonCodeId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Category" NVARCHAR2(30),
        "ParentCode" NVARCHAR2(50),
        "Context" NVARCHAR2(30),
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RecordedBy" NVARCHAR2(256),
        "Comment" NVARCHAR2(500),
        "Quantity" DECIMAL(18,4),
        "Minutes" DECIMAL(18,2),
        "PlantId" RAW(16),
        "MaterialId" RAW(16),
        "MaterialLotId" RAW(16),
        "ProductionOrderId" RAW(16),
        "OrderOperationId" RAW(16),
        "MachineId" RAW(16),
        "MaintenanceWorkOrderId" RAW(16),
        "NonconformanceId" RAW(16),
        "SourceType" NVARCHAR2(50),
        "SourceId" RAW(16),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_ReasonUsages" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_RuleEvaluations" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "BusinessRuleId" RAW(16) NOT NULL,
        "RuleCode" NVARCHAR2(50),
        "RuleRevision" NUMBER(10) NOT NULL,
        "TriggerPoint" NVARCHAR2(100),
        "Action" NVARCHAR2(50),
        "EntityType" NVARCHAR2(100),
        "EntityReference" NVARCHAR2(200),
        "Message" NVARCHAR2(1000),
        "FactsJson" NCLOB,
        "Result" NVARCHAR2(500),
        "EvaluatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Actor" NVARCHAR2(256),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_RuleEvaluations" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_StateHistory" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "State" NVARCHAR2(20),
        "StartUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "EndUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_StateHistory" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_TagHistory" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "TagId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "Value" NVARCHAR2(1000),
        "NumericValue" DECIMAL(28,8),
        "Quality" NVARCHAR2(20),
        "TimestampUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_TagHistory" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "archive_ToolUsage" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ToolId" RAW(16) NOT NULL,
        "Quantity" DECIMAL(18,4) NOT NULL,
        "UsageCountAfter" DECIMAL(18,4) NOT NULL,
        "ProductionOrderId" RAW(16),
        "OrderNumber" NVARCHAR2(50),
        "OrderOperationId" RAW(16),
        "OperationNumber" NUMBER(10),
        "MachineId" RAW(16),
        "OperatorId" RAW(16),
        "RecordedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RecordedBy" NVARCHAR2(256),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_archive_ToolUsage" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ActionExecutions_TenantId_ActionGroupId_CreatedAtUtc" ON "archive_ActionExecutions" ("TenantId", "ActionGroupId", "CreatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ActionExecutions_TenantId_CreatedAtUtc" ON "archive_ActionExecutions" ("TenantId", "CreatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_CustomRows_TenantId_TableCode_CreatedAtUtc" ON "archive_CustomRows" ("TenantId", "TableCode", "CreatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_IntegrationMessages_TenantId_BusinessKey_ReceivedAtUtc" ON "archive_IntegrationMessages" ("TenantId", "BusinessKey", "ReceivedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_IntegrationMessages_TenantId_ConnectionId_ReceivedAtUtc" ON "archive_IntegrationMessages" ("TenantId", "ConnectionId", "ReceivedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_InventoryMovements_LotId" ON "archive_InventoryMovements" ("LotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_InventoryMovements_MaterialId_PostedAtUtc" ON "archive_InventoryMovements" ("MaterialId", "PostedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_InventoryMovements_ProductionOrderId" ON "archive_InventoryMovements" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_InventoryMovements_TenantId_PostedAtUtc" ON "archive_InventoryMovements" ("TenantId", "PostedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_MachineAlarms_MachineId_RaisedAtUtc" ON "archive_MachineAlarms" ("MachineId", "RaisedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_MachineEvents_MachineId_OccurredAtUtc" ON "archive_MachineEvents" ("MachineId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ProcessSteps_TenantId_ProcessCode_FinishedAtUtc" ON "archive_ProcessSteps" ("TenantId", "ProcessCode", "FinishedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ProcessSteps_TenantId_ProcessInstanceId_Sequence" ON "archive_ProcessSteps" ("TenantId", "ProcessInstanceId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ProductionOrders_TenantId_ExternalReference" ON "archive_ProductionOrders" ("TenantId", "ExternalReference")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ProductionOrders_TenantId_FinishedAtUtc" ON "archive_ProductionOrders" ("TenantId", "FinishedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ProductionOrders_TenantId_Number" ON "archive_ProductionOrders" ("TenantId", "Number")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_QualityMeasurements_InspectionCharacteristicId_RecordedAtUtc" ON "archive_QualityMeasurements" ("InspectionCharacteristicId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_QualityMeasurements_InspectionLotId" ON "archive_QualityMeasurements" ("InspectionLotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_QualityMeasurements_OrderOperationId" ON "archive_QualityMeasurements" ("OrderOperationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_QualityMeasurements_QualityCheckpointId_RecordedAtUtc" ON "archive_QualityMeasurements" ("QualityCheckpointId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_QualityMeasurements_TenantId_RecordedAtUtc" ON "archive_QualityMeasurements" ("TenantId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ReasonUsages_Category_OccurredAtUtc" ON "archive_ReasonUsages" ("Category", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ReasonUsages_MachineId" ON "archive_ReasonUsages" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ReasonUsages_TenantId_OccurredAtUtc" ON "archive_ReasonUsages" ("TenantId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_RuleEvaluations_TenantId_EvaluatedAtUtc" ON "archive_RuleEvaluations" ("TenantId", "EvaluatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_RuleEvaluations_TenantId_RuleCode_EvaluatedAtUtc" ON "archive_RuleEvaluations" ("TenantId", "RuleCode", "EvaluatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_StateHistory_MachineId_StartUtc" ON "archive_StateHistory" ("MachineId", "StartUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_TagHistory_TagId_TimestampUtc" ON "archive_TagHistory" ("TagId", "TimestampUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_TagHistory_TenantId_TimestampUtc" ON "archive_TagHistory" ("TenantId", "TimestampUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ToolUsage_ProductionOrderId" ON "archive_ToolUsage" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_archive_ToolUsage_TenantId_ToolId_RecordedAtUtc" ON "archive_ToolUsage" ("TenantId", "ToolId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory_Archive" WHERE "MigrationId" = N'20261225143525_InitialArchiveSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory_Archive" ("MigrationId", "ProductVersion")
    VALUES (N''20261225143525_InitialArchiveSchema'', N''10.0.16'')'
    ;
 END IF;
END;

/


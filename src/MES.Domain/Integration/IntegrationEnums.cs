namespace MES.Domain.Integration;

/// <summary>The kind of external system a connection talks to.</summary>
public enum IntegrationSystemType
{
    Erp = 1,
    Plm = 2,
    Wms = 3,
    Qms = 4,
    Custom = 9,
}

/// <summary>How the MES authenticates itself when it calls the external system.</summary>
public enum IntegrationAuthMode
{
    None = 1,
    /// <summary>The secret is sent in the header named by <c>AuthHeaderName</c> (for example X-Api-Key).</summary>
    ApiKeyHeader = 2,
    /// <summary>The secret is sent as "Authorization: Bearer ...".</summary>
    BearerToken = 3,
    /// <summary>The secret is "user:password" and is sent as "Authorization: Basic ...".</summary>
    Basic = 4,
}

/// <summary>Which way a message travels. Inbound = external system to MES, outbound = MES to external system.</summary>
public enum IntegrationDirection
{
    Inbound = 1,
    Outbound = 2,
}

/// <summary>The business object a message or flow carries.</summary>
public enum IntegrationEntityType
{
    /// <summary>Inbound: material master data (from ERP or PLM).</summary>
    Material = 1,
    /// <summary>Inbound: a production order to create (from ERP).</summary>
    ProductionOrder = 2,
    /// <summary>Outbound: a production order changed status or progress.</summary>
    ProductionOrderStatus = 10,
    /// <summary>Outbound: good, scrap or rework quantity reported on an operation.</summary>
    ProductionConfirmation = 11,
}

public enum IntegrationMessageStatus
{
    /// <summary>Waiting for its first delivery attempt (outbound) or for processing (inbound).</summary>
    Pending = 1,
    /// <summary>Handled successfully.</summary>
    Succeeded = 2,
    /// <summary>The last attempt failed; another attempt is planned.</summary>
    Failed = 3,
    /// <summary>Gave up (too many attempts or a permanent error). Can be retried or discarded by a person.</summary>
    DeadLetter = 4,
    /// <summary>A person decided that the message is not needed.</summary>
    Discarded = 5,
}

/// <summary>A change applied to a value while it is mapped from one field to another.</summary>
public enum FieldTransform
{
    None = 0,
    Trim = 1,
    UpperCase = 2,
    LowerCase = 3,
    Number = 4,
    Boolean = 5,
    Date = 6,
    /// <summary>Replace the value using the lookup table of the field (for example "PCS=EA"); unknown values stay as they are.</summary>
    Lookup = 7,
}

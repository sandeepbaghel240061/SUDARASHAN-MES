using System.Text.RegularExpressions;
using MES.Domain.Common;

namespace MES.Domain.ElectronicRecords;

/// <summary>
/// The design of one kind of electronic manufacturing record: its key, the records it is made of (arranged in a
/// breakdown structure) and the fields of each record. Once a report exists for a definition the design can no
/// longer change; a new version is made under a new code.
/// </summary>
public partial class EmrDefinition : TenantEntity
{
    private readonly List<EmrRecordDefinition> _records = [];

    private EmrDefinition() { }

    public EmrDefinition(
        string code,
        string name,
        string? description,
        IEnumerable<string> keyNames,
        string? reference,
        int? retentionDays)
    {
        Code = Guard.Code(code);
        Apply(name, description, keyNames, reference, retentionDays);
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }

    /// <summary>Names of the key parts, comma separated. A report is identified by the values of these parts.</summary>
    public string KeyNames { get; private set; } = default!;

    /// <summary>For example the regulation or document the report documents.</summary>
    public string? Reference { get; private set; }

    /// <summary>The report must be kept at least this many days after it is closed.</summary>
    public int? RetentionDays { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<EmrRecordDefinition> Records => _records;

    public IReadOnlyList<string> KeyNameList => KeyNames.Split(',', StringSplitOptions.RemoveEmptyEntries);

    public void Update(string name, string? description, IEnumerable<string> keyNames, string? reference, int? retentionDays)
    {
        Apply(name, description, keyNames, reference, retentionDays);
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
    }

    public EmrRecordDefinition AddRecord(
        string name,
        string? description,
        string breakdownCode,
        bool exceptionOnly,
        Guid? signatureDefinitionId)
    {
        var record = new EmrRecordDefinition(Id, name, description, breakdownCode, exceptionOnly, signatureDefinitionId);
        if (_records.Any(existing => string.Equals(existing.Name, record.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Record {record.Name} already exists in this definition.");
        }
        if (_records.Any(existing => existing.BreakdownCode == record.BreakdownCode))
        {
            throw new DomainException($"Breakdown structure code {record.BreakdownCode} is already used in this definition.");
        }
        _records.Add(record);
        return record;
    }

    public EmrRecordDefinition RecordDefinition(Guid recordDefinitionId)
    {
        return _records.FirstOrDefault(existing => existing.Id == recordDefinitionId)
            ?? throw new DomainException("Record definition not found.");
    }

    public void UpdateRecord(
        Guid recordDefinitionId,
        string? description,
        string breakdownCode,
        bool exceptionOnly,
        Guid? signatureDefinitionId)
    {
        var record = RecordDefinition(recordDefinitionId);
        var normalizedBreakdownCode = EmrRecordDefinition.NormalizeBreakdownCode(breakdownCode);
        if (_records.Any(existing => existing.Id != record.Id && existing.BreakdownCode == normalizedBreakdownCode))
        {
            throw new DomainException($"Breakdown structure code {normalizedBreakdownCode} is already used in this definition.");
        }
        record.Update(description, normalizedBreakdownCode, exceptionOnly, signatureDefinitionId);
    }

    public void RemoveRecord(Guid recordDefinitionId)
    {
        _records.Remove(RecordDefinition(recordDefinitionId));
    }

    private void Apply(string name, string? description, IEnumerable<string> keyNames, string? reference, int? retentionDays)
    {
        Name = Guard.Required(name, "Name", 200);
        Description = Guard.Optional(description, "Description", 1000);
        Reference = Guard.Optional(reference, "Reference", 500);
        if (retentionDays is < 1)
        {
            throw new DomainException("Retention must be at least one day.");
        }
        RetentionDays = retentionDays;

        var cleanedKeyNames = new List<string>();
        foreach (var keyName in keyNames)
        {
            var cleanedKeyName = Guard.Required(keyName, "Key name", 50);
            if (!KeyNamePattern().IsMatch(cleanedKeyName))
            {
                throw new DomainException($"Key name '{cleanedKeyName}' may only contain letters, digits and underscores.");
            }
            if (cleanedKeyNames.Contains(cleanedKeyName, StringComparer.OrdinalIgnoreCase))
            {
                throw new DomainException($"Key name '{cleanedKeyName}' is listed twice.");
            }
            cleanedKeyNames.Add(cleanedKeyName);
        }
        if (cleanedKeyNames.Count == 0)
        {
            throw new DomainException("At least one key name is required; the key identifies the report.");
        }
        KeyNames = string.Join(',', cleanedKeyNames);
    }

    [GeneratedRegex("^[A-Za-z0-9_]+$")]
    private static partial Regex KeyNamePattern();
}

/// <summary>One record of a definition: a group of fields that is saved together and signed as a unit.</summary>
public partial class EmrRecordDefinition : Entity
{
    private readonly List<EmrFieldDefinition> _fields = [];

    private EmrRecordDefinition() { }

    internal EmrRecordDefinition(
        Guid emrDefinitionId,
        string name,
        string? description,
        string breakdownCode,
        bool exceptionOnly,
        Guid? signatureDefinitionId)
    {
        EmrDefinitionId = emrDefinitionId;
        Name = Guard.Required(name, "Record name", 100);
        Description = Guard.Optional(description, "Description", 500);
        BreakdownCode = NormalizeBreakdownCode(breakdownCode);
        ExceptionOnly = exceptionOnly;
        SignatureDefinitionId = signatureDefinitionId;
    }

    public Guid EmrDefinitionId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }

    /// <summary>Position in the structure of the report, such as 1, 1.1 or 1.2.1.</summary>
    public string BreakdownCode { get; private set; } = default!;

    /// <summary>The record is only saved when it is reported as an exception (for example a failure).</summary>
    public bool ExceptionOnly { get; private set; }

    public Guid? SignatureDefinitionId { get; private set; }

    public IReadOnlyCollection<EmrFieldDefinition> Fields => _fields;

    internal void Update(string? description, string breakdownCode, bool exceptionOnly, Guid? signatureDefinitionId)
    {
        Description = Guard.Optional(description, "Description", 500);
        BreakdownCode = breakdownCode;
        ExceptionOnly = exceptionOnly;
        SignatureDefinitionId = signatureDefinitionId;
    }

    public EmrFieldDefinition AddField(
        string name,
        string? description,
        EmrFieldType fieldType,
        bool allowNull,
        bool allowEdit)
    {
        var field = new EmrFieldDefinition(Id, name, description, fieldType, allowNull, allowEdit);
        if (_fields.Any(existing => string.Equals(existing.Name, field.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Field {field.Name} already exists in record {Name}.");
        }
        _fields.Add(field);
        return field;
    }

    public void UpdateField(Guid fieldId, string? description, EmrFieldType fieldType, bool allowNull, bool allowEdit)
    {
        var field = _fields.FirstOrDefault(existing => existing.Id == fieldId)
            ?? throw new DomainException("Field definition not found.");
        field.Update(description, fieldType, allowNull, allowEdit);
    }

    public void RemoveField(Guid fieldId)
    {
        var field = _fields.FirstOrDefault(existing => existing.Id == fieldId)
            ?? throw new DomainException("Field definition not found.");
        _fields.Remove(field);
    }

    public static string NormalizeBreakdownCode(string? breakdownCode)
    {
        var cleanedCode = (breakdownCode ?? string.Empty).Trim();
        if (!BreakdownCodePattern().IsMatch(cleanedCode))
        {
            throw new DomainException($"Breakdown structure code '{breakdownCode}' is invalid. Use numbers separated by dots, such as 1.2.1.");
        }
        return cleanedCode;
    }

    [GeneratedRegex("^[0-9]{1,4}(\\.[0-9]{1,4}){0,7}$")]
    private static partial Regex BreakdownCodePattern();
}

/// <summary>One value that is collected in a record.</summary>
public class EmrFieldDefinition : Entity
{
    private EmrFieldDefinition() { }

    internal EmrFieldDefinition(
        Guid emrRecordDefinitionId,
        string name,
        string? description,
        EmrFieldType fieldType,
        bool allowNull,
        bool allowEdit)
    {
        EmrRecordDefinitionId = emrRecordDefinitionId;
        Name = Guard.Required(name, "Field name", 100);
        Update(description, fieldType, allowNull, allowEdit);
    }

    public Guid EmrRecordDefinitionId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public EmrFieldType FieldType { get; private set; }
    public bool AllowNull { get; private set; }

    /// <summary>The value may be corrected after the record was saved (with a reason and a signature).</summary>
    public bool AllowEdit { get; private set; }

    internal void Update(string? description, EmrFieldType fieldType, bool allowNull, bool allowEdit)
    {
        Description = Guard.Optional(description, "Description", 500);
        FieldType = fieldType;
        AllowNull = allowNull;
        AllowEdit = allowEdit;
    }
}

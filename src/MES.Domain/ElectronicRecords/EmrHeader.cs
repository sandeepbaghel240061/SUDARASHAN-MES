using System.Text;
using MES.Domain.Common;
using MES.Domain.Pharmaceutical;

namespace MES.Domain.ElectronicRecords;

/// <summary>
/// One electronic manufacturing record (report): the data collected for one key, for example one work order and
/// operation. It holds the records that were saved for it, their signatures and the history of what was done to
/// it. Nothing is ever deleted; mistakes are corrected with a reason and stay visible in the history.
/// </summary>
public class EmrHeader : TenantEntity
{
    private readonly List<EmrRecord> _records = [];
    private readonly List<EmrAnnotation> _annotations = [];

    private EmrHeader() { }

    public EmrHeader(
        string number,
        EmrDefinition definition,
        IReadOnlyDictionary<string, string> keyValues,
        string? description,
        Guid? productionOrderId,
        string? orderNumber,
        string actor,
        DateTimeOffset now)
    {
        Number = Guard.Required(number, "Number", 50);
        EmrDefinitionId = definition.Id;
        DefinitionCode = definition.Code;
        DefinitionName = definition.Name;
        KeyText = BuildKeyText(definition, keyValues);
        Description = Guard.Optional(description, "Description", 500);
        ProductionOrderId = productionOrderId;
        OrderNumber = Guard.Optional(orderNumber, "Order number", 50);
        RetentionDays = definition.RetentionDays;
        Status = EmrHeaderStatus.Open;
        OpenedBy = Guard.Required(actor, "User", 256);
        OpenedAtUtc = now;
    }

    public string Number { get; private set; } = default!;
    public Guid EmrDefinitionId { get; private set; }
    public string DefinitionCode { get; private set; } = default!;
    public string DefinitionName { get; private set; } = default!;

    /// <summary>The key of the report as text, for example "WorkOrder=PO-1|Operation=20". Unique per definition.</summary>
    public string KeyText { get; private set; } = default!;

    public string? Description { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public string? OrderNumber { get; private set; }
    public EmrHeaderStatus Status { get; private set; }
    public int? RetentionDays { get; private set; }
    public string OpenedBy { get; private set; } = default!;
    public DateTimeOffset OpenedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }

    /// <summary>Until this moment the report must be kept. Set when the report is closed.</summary>
    public DateTimeOffset? RetainUntilUtc { get; private set; }

    public IReadOnlyCollection<EmrRecord> Records => _records;
    public IReadOnlyCollection<EmrAnnotation> Annotations => _annotations;

    /// <summary>Signatures that stop production until they are signed.</summary>
    public IEnumerable<EmrSignature> ProductionBlockingSignatures => _records
        .Where(record => record.Status == EmrRecordStatus.Active)
        .SelectMany(record => record.Signatures)
        .Where(signature => signature.BlocksProduction);

    public bool IsFinished => Status is EmrHeaderStatus.Closed or EmrHeaderStatus.Cancelled;

    // ---- records --------------------------------------------------------------------------------

    /// <summary>
    /// Saves a record. Returns null when the record is only kept for exceptions and this is no exception.
    /// Values are checked against the field definitions; a field that is not supplied counts as empty.
    /// </summary>
    public EmrRecord? AddRecord(
        EmrRecordDefinition recordDefinition,
        EmrSignatureDefinition? signatureDefinition,
        IReadOnlyDictionary<string, string?> values,
        bool isException,
        string actor,
        DateTimeOffset now)
    {
        if (Status != EmrHeaderStatus.Open)
        {
            throw new DomainException(Status == EmrHeaderStatus.Blocked
                ? "The report is blocked until the signatures that are required are signed."
                : $"The report is {Status}; no more records can be added.");
        }
        if (recordDefinition.ExceptionOnly && !isException)
        {
            return null;
        }
        var knownFieldNames = recordDefinition.Fields.Select(field => field.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknownFieldName = values.Keys.FirstOrDefault(fieldName => !knownFieldNames.Contains(fieldName));
        if (unknownFieldName is not null)
        {
            throw new DomainException($"Record {recordDefinition.Name} has no field {unknownFieldName}.");
        }

        var record = new EmrRecord(Id, recordDefinition, signatureDefinition, isException, actor, now);
        foreach (var field in recordDefinition.Fields.OrderBy(field => field.Name, StringComparer.Ordinal))
        {
            var suppliedValue = values.FirstOrDefault(pair => string.Equals(pair.Key, field.Name, StringComparison.OrdinalIgnoreCase)).Value;
            record.AddValue(field, suppliedValue);
        }
        _records.Add(record);
        RefreshBlockedState();
        return record;
    }

    public EmrRecord FindRecord(Guid recordId)
    {
        return _records.FirstOrDefault(existing => existing.Id == recordId)
            ?? throw new DomainException("Record not found in this report.");
    }

    /// <summary>Corrects a field that allows it. The reason is kept; signatures already given must be given again.</summary>
    public void CorrectFieldValue(
        Guid recordId,
        string fieldName,
        string? newValue,
        string reason,
        string actor,
        DateTimeOffset now)
    {
        if (IsFinished)
        {
            throw new DomainException($"The report is {Status}; values can no longer be corrected.");
        }
        var record = FindRecord(recordId);
        if (record.Status != EmrRecordStatus.Active)
        {
            throw new DomainException("The record is cancelled; reactivate it before correcting a value.");
        }
        var cleanedReason = Guard.Required(reason, "Reason", 1000);
        var change = record.CorrectValue(fieldName, newValue, cleanedReason, actor, now);
        AddAnnotation(record.Id, EmrAnnotationKind.FieldCorrection, $"{fieldName}: '{change.OldValue}' → '{change.NewValue}'. {cleanedReason}", actor, now);
        RefreshBlockedState();
    }

    public void CancelRecord(Guid recordId, string reason, string actor, DateTimeOffset now)
    {
        EnsureNotFinished("cancelled");
        var record = FindRecord(recordId);
        record.Cancel();
        AddAnnotation(record.Id, EmrAnnotationKind.RecordCancelled, Guard.Required(reason, "Reason", 1000), actor, now);
        RefreshBlockedState();
    }

    public void ReactivateRecord(Guid recordId, string reason, string actor, DateTimeOffset now)
    {
        EnsureNotFinished("reactivated");
        var record = FindRecord(recordId);
        record.Reactivate();
        AddAnnotation(record.Id, EmrAnnotationKind.RecordReactivated, Guard.Required(reason, "Reason", 1000), actor, now);
        RefreshBlockedState();
    }

    // ---- signatures -----------------------------------------------------------------------------

    public EmrSignature RequestSignature(
        Guid recordId,
        string signatureClass,
        string roleName,
        bool isBlocking,
        EmrSignatureTimeline timeline,
        string? reason,
        string actor,
        DateTimeOffset now)
    {
        if (Status == EmrHeaderStatus.Cancelled)
        {
            throw new DomainException("The report is cancelled.");
        }
        if (Status == EmrHeaderStatus.Closed && (timeline == EmrSignatureTimeline.Inline || isBlocking))
        {
            throw new DomainException("The report is closed; only a signature that does not block can be requested.");
        }
        var record = FindRecord(recordId);
        var signature = record.RequestSignature(signatureClass, roleName, timeline, isBlocking, reason);
        AddAnnotation(
            record.Id,
            EmrAnnotationKind.SignatureRequested,
            $"{signature.SignatureClass} signature requested from role {signature.RoleName}. {reason}".Trim(),
            actor,
            now);
        RefreshBlockedState();
        return signature;
    }

    /// <summary>Signs. The caller has already checked the password; <paramref name="signerRoleNames"/> are the roles of the signer.</summary>
    public EmrSignature Sign(
        Guid recordId,
        Guid signatureId,
        Guid signerUserId,
        string signerUserName,
        IReadOnlyCollection<string> signerRoleNames,
        bool enforceSequence,
        string? comment,
        DateTimeOffset now)
    {
        if (Status == EmrHeaderStatus.Cancelled)
        {
            throw new DomainException("The report is cancelled.");
        }
        var record = FindRecord(recordId);
        if (record.Status != EmrRecordStatus.Active)
        {
            throw new DomainException("The record is cancelled and cannot be signed.");
        }
        var signature = record.Sign(signatureId, signerUserId, signerUserName, signerRoleNames, enforceSequence, comment, now);
        RefreshBlockedState();
        return signature;
    }

    public void CancelSignature(Guid recordId, Guid signatureId, string reason, string actor, DateTimeOffset now)
    {
        EnsureNotFinished("changed");
        var record = FindRecord(recordId);
        var signature = record.Signatures.FirstOrDefault(existing => existing.Id == signatureId)
            ?? throw new DomainException("Signature not found.");
        signature.Cancel(actor, now);
        AddAnnotation(
            record.Id,
            EmrAnnotationKind.SignatureCancelled,
            $"{signature.SignatureClass} signature of role {signature.RoleName} cancelled. {Guard.Required(reason, "Reason", 1000)}",
            actor,
            now);
        RefreshBlockedState();
    }

    // ---- status ---------------------------------------------------------------------------------

    public void ChangeStatus(EmrHeaderStatus newStatus, string annotation, string actor, DateTimeOffset now)
    {
        var cleanedAnnotation = Guard.Required(annotation, "Annotation", 1000);
        if (newStatus == Status)
        {
            throw new DomainException($"The report is already {Status}.");
        }
        if (newStatus == EmrHeaderStatus.Blocked)
        {
            throw new DomainException("Blocked is set by the system while required signatures are open; it cannot be chosen.");
        }
        if (Status == EmrHeaderStatus.Closed)
        {
            throw new DomainException("A closed report cannot be changed.");
        }
        if (Status == EmrHeaderStatus.Blocked && newStatus != EmrHeaderStatus.Cancelled)
        {
            throw new DomainException("The report is blocked by open signatures; sign them first, or cancel the report.");
        }

        if (newStatus is EmrHeaderStatus.Closed)
        {
            var openSignatures = _records
                .Where(record => record.Status == EmrRecordStatus.Active)
                .SelectMany(record => record.Signatures.Where(signature => signature.BlocksClosing)
                    .Select(signature => $"{record.Name}: {signature.SignatureClass} ({signature.RoleName})"))
                .ToList();
            if (openSignatures.Count > 0)
            {
                throw new DomainException("The report cannot be closed; signatures are missing: " + string.Join("; ", openSignatures) + ".");
            }
            ClosedAtUtc = now;
            RetainUntilUtc = RetentionDays is { } days ? now.AddDays(days) : null;
        }

        var oldStatus = Status;
        Status = newStatus;
        AddAnnotation(null, EmrAnnotationKind.StatusChange, $"{oldStatus} → {newStatus}. {cleanedAnnotation}", actor, now);
        RefreshBlockedState();
    }

    public EmrAnnotation AddAnnotation(Guid? recordId, EmrAnnotationKind kind, string text, string actor, DateTimeOffset now)
    {
        if (recordId is { } existingRecordId)
        {
            FindRecord(existingRecordId);
        }
        var annotation = new EmrAnnotation(Id, recordId, kind, text, actor, now);
        _annotations.Add(annotation);
        return annotation;
    }

    /// <summary>Open becomes Blocked while an inline signature is open, and Open again when none is left.</summary>
    internal void RefreshBlockedState()
    {
        var hasBlockingSignature = ProductionBlockingSignatures.Any();
        if (Status == EmrHeaderStatus.Open && hasBlockingSignature)
        {
            Status = EmrHeaderStatus.Blocked;
        }
        else if (Status == EmrHeaderStatus.Blocked && !hasBlockingSignature)
        {
            Status = EmrHeaderStatus.Open;
        }
    }

    private void EnsureNotFinished(string verb)
    {
        if (IsFinished)
        {
            throw new DomainException($"The report is {Status} and cannot be {verb}.");
        }
    }

    private static string BuildKeyText(EmrDefinition definition, IReadOnlyDictionary<string, string> keyValues)
    {
        var parts = new List<string>();
        foreach (var keyName in definition.KeyNameList)
        {
            var keyValue = keyValues.FirstOrDefault(pair => string.Equals(pair.Key, keyName, StringComparison.OrdinalIgnoreCase)).Value;
            if (string.IsNullOrWhiteSpace(keyValue))
            {
                throw new DomainException($"The key part {keyName} needs a value.");
            }
            parts.Add($"{keyName}={keyValue.Trim()}");
        }
        var unknownKeyName = keyValues.Keys.FirstOrDefault(
            suppliedName => !definition.KeyNameList.Contains(suppliedName, StringComparer.OrdinalIgnoreCase));
        if (unknownKeyName is not null)
        {
            throw new DomainException($"{unknownKeyName} is not a key part of {definition.Code}.");
        }
        var keyText = string.Join('|', parts);
        if (keyText.Length > 400)
        {
            throw new DomainException("The key is longer than 400 characters.");
        }
        return keyText;
    }
}

/// <summary>A record saved for a header, with the values, signatures and corrections that belong to it.</summary>
public class EmrRecord : Entity
{
    private readonly List<EmrFieldValue> _values = [];
    private readonly List<EmrSignature> _signatures = [];

    private EmrRecord() { }

    internal EmrRecord(
        Guid emrHeaderId,
        EmrRecordDefinition recordDefinition,
        EmrSignatureDefinition? signatureDefinition,
        bool isException,
        string actor,
        DateTimeOffset now)
    {
        EmrHeaderId = emrHeaderId;
        EmrRecordDefinitionId = recordDefinition.Id;
        Name = recordDefinition.Name;
        BreakdownCode = recordDefinition.BreakdownCode;
        IsException = isException;
        Status = EmrRecordStatus.Active;
        EnforceSequence = signatureDefinition?.EnforceSequence ?? false;
        CreatedBy = Guard.Required(actor, "User", 256);
        CreatedAtUtc = now;
        if (signatureDefinition is not null)
        {
            foreach (var step in signatureDefinition.Steps.OrderBy(step => step.SequenceNumber).ThenBy(step => step.Code, StringComparer.Ordinal))
            {
                _signatures.Add(new EmrSignature(
                    Id,
                    step.Code,
                    step.SignatureClass,
                    step.RoleName,
                    step.SequenceNumber,
                    step.Timeline,
                    step.IsBlocking,
                    isRequested: false,
                    reason: null));
            }
        }
    }

    public Guid EmrHeaderId { get; private set; }
    public Guid EmrRecordDefinitionId { get; private set; }
    public string Name { get; private set; } = default!;
    public string BreakdownCode { get; private set; } = default!;
    public bool IsException { get; private set; }
    public EmrRecordStatus Status { get; private set; }

    /// <summary>Copied from the signature definition: the steps must be signed in their sequence.</summary>
    public bool EnforceSequence { get; private set; }

    public string CreatedBy { get; private set; } = default!;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<EmrFieldValue> Values => _values;
    public IReadOnlyCollection<EmrSignature> Signatures => _signatures;

    /// <summary>The text that signatures vouch for: the record and its values as they are now.</summary>
    public string SignedContent()
    {
        var content = new StringBuilder();
        content.Append(EmrHeaderId.ToString("N")).Append('|').Append(Name).Append('|').Append(BreakdownCode)
            .Append('|').Append(IsException).Append('|').Append(Status);
        foreach (var value in _values.OrderBy(value => value.FieldName, StringComparer.Ordinal))
        {
            content.Append('\n').Append(value.FieldName).Append('=').Append(value.Value ?? "<null>");
        }
        return content.ToString();
    }

    internal void AddValue(EmrFieldDefinition field, string? suppliedValue)
    {
        var canonicalValue = EmrValueConverter.ToCanonicalText(field.Name, field.FieldType, field.AllowNull, suppliedValue);
        _values.Add(new EmrFieldValue(Id, field, canonicalValue));
    }

    internal EmrFieldValueChange CorrectValue(string fieldName, string? newValue, string reason, string actor, DateTimeOffset now)
    {
        var value = _values.FirstOrDefault(existing => string.Equals(existing.FieldName, fieldName, StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException($"Record {Name} has no field {fieldName}.");
        var change = value.Correct(newValue, reason, actor, now);

        // Signatures given for the old content no longer vouch for what is there now; ask for them again.
        var signedSignatures = _signatures.Where(signature => signature.Status == EmrSignatureStatus.Signed).ToList();
        foreach (var signedSignature in signedSignatures)
        {
            var alreadyAsked = _signatures.Any(signature => signature.Status == EmrSignatureStatus.Pending
                && signature.StepCode == signedSignature.StepCode
                && signature.IsRequested);
            if (!alreadyAsked)
            {
                _signatures.Add(new EmrSignature(
                    Id,
                    signedSignature.StepCode,
                    signedSignature.SignatureClass,
                    signedSignature.RoleName,
                    signedSignature.SequenceNumber,
                    signedSignature.Timeline,
                    signedSignature.IsBlocking,
                    isRequested: true,
                    reason: $"Sign again: {fieldName} was corrected."));
            }
        }
        return change;
    }

    internal void Cancel()
    {
        if (Status == EmrRecordStatus.Cancelled)
        {
            throw new DomainException("The record is already cancelled.");
        }
        Status = EmrRecordStatus.Cancelled;
    }

    internal void Reactivate()
    {
        if (Status == EmrRecordStatus.Active)
        {
            throw new DomainException("The record is not cancelled.");
        }
        Status = EmrRecordStatus.Active;
    }

    internal EmrSignature RequestSignature(
        string signatureClass,
        string roleName,
        EmrSignatureTimeline timeline,
        bool isBlocking,
        string? reason)
    {
        if (Status != EmrRecordStatus.Active)
        {
            throw new DomainException("The record is cancelled; signatures cannot be requested for it.");
        }
        if (timeline == EmrSignatureTimeline.Inline && isBlocking)
        {
            throw new DomainException("An inline signature already stops production; the blocking option is for delayed signatures.");
        }
        var nextSequence = _signatures.Count == 0 ? 1 : _signatures.Max(existing => existing.SequenceNumber) + 1;
        var signature = new EmrSignature(
            Id,
            $"REQ-{_signatures.Count(existing => existing.IsRequested) + 1}",
            signatureClass,
            roleName,
            nextSequence,
            timeline,
            isBlocking,
            isRequested: true,
            reason);
        _signatures.Add(signature);
        return signature;
    }

    internal EmrSignature Sign(
        Guid signatureId,
        Guid signerUserId,
        string signerUserName,
        IReadOnlyCollection<string> signerRoleNames,
        bool enforceSequence,
        string? comment,
        DateTimeOffset now)
    {
        var signature = _signatures.FirstOrDefault(existing => existing.Id == signatureId)
            ?? throw new DomainException("Signature not found.");
        if (signature.Status != EmrSignatureStatus.Pending)
        {
            throw new DomainException($"This signature is already {signature.Status}.");
        }
        if (!signerRoleNames.Contains(signature.RoleName, StringComparer.OrdinalIgnoreCase))
        {
            throw new DomainException($"Only a user with the role {signature.RoleName} can give this signature.");
        }
        if ((EnforceSequence || enforceSequence)
            && _signatures.Any(existing => existing.Status == EmrSignatureStatus.Pending
                && existing.SequenceNumber < signature.SequenceNumber))
        {
            throw new DomainException("The signatures must be given in sequence; an earlier signature is still open.");
        }

        var previousSignatureHash = _signatures
            .Where(existing => existing.Status == EmrSignatureStatus.Signed)
            .OrderByDescending(existing => existing.SignedAtUtc)
            .ThenByDescending(existing => existing.Id)
            .Select(existing => existing.SignatureHash)
            .FirstOrDefault();
        signature.Sign(signerUserId, signerUserName, comment, ElectronicSignature.DigestOf(SignedContent()), previousSignatureHash, now);
        return signature;
    }
}

/// <summary>The value of one field in a saved record, with every correction made to it.</summary>
public class EmrFieldValue : Entity
{
    private readonly List<EmrFieldValueChange> _changes = [];

    private EmrFieldValue() { }

    internal EmrFieldValue(Guid emrRecordId, EmrFieldDefinition field, string? value)
    {
        EmrRecordId = emrRecordId;
        FieldName = field.Name;
        FieldType = field.FieldType;
        AllowNull = field.AllowNull;
        AllowEdit = field.AllowEdit;
        Value = value;
    }

    public Guid EmrRecordId { get; private set; }
    public string FieldName { get; private set; } = default!;
    public EmrFieldType FieldType { get; private set; }
    public bool AllowNull { get; private set; }
    public bool AllowEdit { get; private set; }
    public string? Value { get; private set; }

    public IReadOnlyCollection<EmrFieldValueChange> Changes => _changes;

    internal EmrFieldValueChange Correct(string? newValue, string reason, string actor, DateTimeOffset now)
    {
        if (!AllowEdit)
        {
            throw new DomainException($"Field {FieldName} cannot be corrected after the record was saved.");
        }
        var canonicalValue = EmrValueConverter.ToCanonicalText(FieldName, FieldType, AllowNull, newValue);
        if (string.Equals(canonicalValue, Value, StringComparison.Ordinal))
        {
            throw new DomainException("The new value is the same as the current value.");
        }
        var change = new EmrFieldValueChange(Id, Value, canonicalValue, reason, actor, now);
        _changes.Add(change);
        Value = canonicalValue;
        return change;
    }
}

public class EmrFieldValueChange : Entity
{
    private EmrFieldValueChange() { }

    internal EmrFieldValueChange(
        Guid emrFieldValueId,
        string? oldValue,
        string? newValue,
        string reason,
        string changedBy,
        DateTimeOffset changedAtUtc)
    {
        EmrFieldValueId = emrFieldValueId;
        OldValue = oldValue;
        NewValue = newValue;
        Reason = Guard.Required(reason, "Reason", 1000);
        ChangedBy = Guard.Required(changedBy, "User", 256);
        ChangedAtUtc = changedAtUtc;
    }

    public Guid EmrFieldValueId { get; private set; }
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }
    public string Reason { get; private set; } = default!;
    public string ChangedBy { get; private set; } = default!;
    public DateTimeOffset ChangedAtUtc { get; private set; }
}

/// <summary>An entry in the history of a report: a comment, a status change, a correction, a cancellation.</summary>
public class EmrAnnotation : Entity
{
    private EmrAnnotation() { }

    internal EmrAnnotation(Guid emrHeaderId, Guid? emrRecordId, EmrAnnotationKind kind, string text, string createdBy, DateTimeOffset createdAtUtc)
    {
        EmrHeaderId = emrHeaderId;
        EmrRecordId = emrRecordId;
        Kind = kind;
        Text = Guard.Required(text, "Annotation", 1500);
        CreatedBy = Guard.Required(createdBy, "User", 256);
        CreatedAtUtc = createdAtUtc;
    }

    public Guid EmrHeaderId { get; private set; }

    /// <summary>The record the entry is about; empty when it is about the whole report.</summary>
    public Guid? EmrRecordId { get; private set; }

    public EmrAnnotationKind Kind { get; private set; }
    public string Text { get; private set; } = default!;
    public string CreatedBy { get; private set; } = default!;
    public DateTimeOffset CreatedAtUtc { get; private set; }
}

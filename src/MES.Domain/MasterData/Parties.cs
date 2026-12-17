using MES.Domain.Common;

namespace MES.Domain.MasterData;

/// <summary>Shared shape for supplier and customer masters.</summary>
public abstract class BusinessPartner : TenantEntity
{
    public string Code { get; protected set; } = default!;
    public string Name { get; protected set; } = default!;
    public string? ContactName { get; protected set; }
    public string? Email { get; protected set; }
    public string? Phone { get; protected set; }
    public string? CountryCode { get; protected set; }
    public string? ErpReference { get; protected set; }
    public bool IsActive { get; protected set; } = true;

    protected void SetDetails(
        string name,
        string? contactName,
        string? email,
        string? phone,
        string? countryCode,
        string? erpReference)
    {
        Name = Guard.Required(name, "Name");
        ContactName = Guard.Optional(contactName, "Contact name", 150);
        var mail = Guard.Optional(email, "Email", 256);
        if (mail is not null && (!mail.Contains('@') || mail.StartsWith('@') || mail.EndsWith('@')))
        {
            throw new DomainException($"Email '{mail}' is not valid.");
        }
        Email = mail;
        Phone = Guard.Optional(phone, "Phone", 50);
        var country = Guard.Optional(countryCode, "Country", 2)?.ToUpperInvariant();
        if (country is not null && country.Length != 2)
        {
            throw new DomainException("Country must be a 2-letter ISO 3166 code.");
        }
        CountryCode = country;
        ErpReference = Guard.Optional(erpReference, "ERP reference", 50);
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}

public enum SupplierApprovalStatus
{
    Pending = 1,
    Approved = 2,
    Conditional = 3,
    Blocked = 4,
}

public class Supplier : BusinessPartner
{
    private Supplier() { }

    public Supplier(
        string code,
        string name,
        string? contactName,
        string? email,
        string? phone,
        string? countryCode,
        string? erpReference)
    {
        Code = Guard.Code(code);
        SetDetails(name, contactName, email, phone, countryCode, erpReference);
        ApprovalStatus = SupplierApprovalStatus.Pending;
    }

    public SupplierApprovalStatus ApprovalStatus { get; private set; }

    public void Update(
        string name,
        string? contactName,
        string? email,
        string? phone,
        string? countryCode,
        string? erpReference)
    {
        SetDetails(name, contactName, email, phone, countryCode, erpReference);
    }

    public void SetApprovalStatus(SupplierApprovalStatus status) => ApprovalStatus = status;
}

public class Customer : BusinessPartner
{
    private Customer() { }

    public Customer(
        string code,
        string name,
        string? contactName,
        string? email,
        string? phone,
        string? countryCode,
        string? erpReference)
    {
        Code = Guard.Code(code);
        SetDetails(name, contactName, email, phone, countryCode, erpReference);
    }

    public void Update(
        string name,
        string? contactName,
        string? email,
        string? phone,
        string? countryCode,
        string? erpReference)
    {
        SetDetails(name, contactName, email, phone, countryCode, erpReference);
    }
}

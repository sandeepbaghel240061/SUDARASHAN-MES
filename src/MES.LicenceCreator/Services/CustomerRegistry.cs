using System.Text.Json;
using MES.Licensing;

namespace MES.LicenceCreator.Services;

/// <summary>The customers that licences are issued to, kept in a JSON file.</summary>
public sealed class CustomerRegistry(CreatorStorage storage)
{
    private readonly object _lock = new();

    public IReadOnlyList<LicenceCustomer> List()
    {
        lock (_lock)
        {
            return Read().OrderBy(customer => customer.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
    }

    public LicenceCustomer? Find(string customerId)
    {
        return List().FirstOrDefault(customer => string.Equals(customer.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
    }

    public (bool Succeeded, string Message) Save(LicenceCustomer customer)
    {
        if (string.IsNullOrWhiteSpace(customer.CustomerId) || string.IsNullOrWhiteSpace(customer.Name))
        {
            return (false, "A customer needs a code and a name.");
        }
        lock (_lock)
        {
            var customers = Read();
            customers.RemoveAll(existing => string.Equals(existing.CustomerId, customer.CustomerId, StringComparison.OrdinalIgnoreCase));
            customers.Add(new LicenceCustomer
            {
                CustomerId = customer.CustomerId.Trim().ToUpperInvariant(),
                Name = customer.Name.Trim(),
                ContactName = customer.ContactName.Trim(),
                ContactEmail = customer.ContactEmail.Trim(),
            });
            Directory.CreateDirectory(storage.RootDirectory);
            File.WriteAllText(storage.CustomersPath, JsonSerializer.Serialize(customers, LicenceJson.Options));
        }
        return (true, "Customer saved.");
    }

    private List<LicenceCustomer> Read()
    {
        if (!File.Exists(storage.CustomersPath))
        {
            return [];
        }
        return JsonSerializer.Deserialize<List<LicenceCustomer>>(File.ReadAllText(storage.CustomersPath), LicenceJson.Options) ?? [];
    }
}

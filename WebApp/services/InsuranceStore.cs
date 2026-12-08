using WebApp.Models;

namespace WebApp.Services;

public sealed class InsuranceStore
{
    public StoreSet<Client> Clients { get; } = new();
    public StoreSet<Policy> Policies { get; } = new();
    public StoreSet<Vehicle> Vehicles { get; } = new();
    public StoreSet<Claim> Claims { get; } = new();

    public InsuranceStore()
    {
        Seed();
    }

    public IReadOnlyList<Client> SearchClients(string? query)
    {
        var clients = Clients.All;

        if (string.IsNullOrWhiteSpace(query))
        {
            return clients;
        }

        var term = query.Trim();

        return clients
            .Where(client =>
                client.GovernmentId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                client.Surname.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                client.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                client.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                client.PhoneNumber.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public Client? FindClientByGovernmentId(string governmentId)
    {
        if (string.IsNullOrWhiteSpace(governmentId))
        {
            return null;
        }

        var term = governmentId.Trim();

        return Clients.All.FirstOrDefault(client =>
            string.Equals(client.GovernmentId, term, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<Policy> GetPolicies(Guid clientId)
    {
        var client = Clients.Get(clientId);
        return client?.Policies.ToList() ?? [];
    }

    public Policy? FindPolicyByNumber(string policyNumber)
    {
        if (string.IsNullOrWhiteSpace(policyNumber))
        {
            return null;
        }

        var term = policyNumber.Trim();

        return Policies.All.FirstOrDefault(policy =>
            string.Equals(policy.PolicyNumber, term, StringComparison.OrdinalIgnoreCase));
    }

    public Client SaveClient(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);

        if (client.Id == Guid.Empty)
        {
            var existing = FindClientByGovernmentId(client.GovernmentId);
            if (existing is not null)
            {
                return existing;
            }
        }

        return Clients.Save(client);
    }

    public Policy SavePolicy(Client client, Policy policy)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(policy);

        if (client.Id == Guid.Empty)
        {
            client = SaveClient(client);
        }

        Vehicles.Save(policy.InsuredVehicle);
        Policies.Save(policy);

        if (!client.Policies.Contains(policy))
        {
            client.Policies.Add(policy);
        }

        return policy;
    }

    public Claim SaveClaim(Claim claim)
    {
        ArgumentNullException.ThrowIfNull(claim);
        return Claims.Save(claim);
    }

    private void Seed()
    {
        var alice = new Client
        {
            GovernmentId = "10000001",
            Surname = "Johnson",
            Name = "Alice",
            Email = "alice.johnson@example.com",
            PhoneNumber = "555-0101"
        };
        AddSeedPolicy(
            alice,
            "POL-1001",
            "Acme Insurance",
            "Comprehensive",
            "AA-123-BB",
            "Toyota",
            "Corolla",
            "2020");

        var bob = new Client
        {
            GovernmentId = "10000002",
            Surname = "Smith",
            Name = "Bob",
            Email = "bob.smith@example.com",
            PhoneNumber = "555-0102"
        };
        AddSeedPolicy(
            bob,
            "POL-2002",
            "Beta Insurance",
            "Third Party",
            "CC-456-DD",
            "Honda",
            "Civic",
            "2019");

        var carol = new Client
        {
            GovernmentId = "10000003",
            Surname = "White",
            Name = "Carol",
            Email = "carol.white@example.com",
            PhoneNumber = "555-0103"
        };
        Clients.Save(carol);

        var david = new Client
        {
            GovernmentId = "10000004",
            Surname = "Brown",
            Name = "David",
            Email = "david.brown@example.com",
            PhoneNumber = "555-0104"
        };
        AddSeedPolicy(
            david,
            "POL-3003",
            "Gamma Insurance",
            "Comprehensive",
            "EE-789-FF",
            "Ford",
            "Focus",
            "2021");
    }

    private void AddSeedPolicy(
        Client client,
        string policyNumber,
        string company,
        string coverage,
        string licensePlate,
        string brand,
        string model,
        string year)
    {
        var policy = new Policy
        {
            PolicyNumber = policyNumber,
            Company = company,
            Coverage = coverage,
            InsuredVehicle = new Vehicle
            {
                LicensePlate = licensePlate,
                Brand = brand,
                Model = model,
                Year = year
            }
        };

        SavePolicy(client, policy);
    }
}

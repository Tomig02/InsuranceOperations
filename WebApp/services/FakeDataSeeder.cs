using System;
using System.Collections.Generic;
using System.Text;
using WebApp.Models;
using WebApp.Services;

namespace WebApp.services
{
    internal class FakeDataSeeder(InsuranceStore storage)
    {
        public void Seed()
        {
            var alice = new Client
            {
                GovernmentId = "10000001",
                Surname = "Johnson",
                Name = "Alice",
                Email = "alice.johnson@example.com",
                PhoneNumber = "555-0101"
            };
            var bob = new Client
            {
                GovernmentId = "10000002",
                Surname = "Smith",
                Name = "Bob",
                Email = "bob.smith@example.com",
                PhoneNumber = "555-0102"
            };
            var carol = new Client
            {
                GovernmentId = "10000003",
                Surname = "White",
                Name = "Carol",
                Email = "carol.white@example.com",
                PhoneNumber = "555-0103"
            };
            var david = new Client
            {
                GovernmentId = "10000004",
                Surname = "Brown",
                Name = "David",
                Email = "david.brown@example.com",
                PhoneNumber = "555-0104"
            };
            

            storage.SaveClient(alice);
            storage.SaveClient(bob);
            storage.SaveClient(carol);
            storage.SaveClient(david);

            AddSeedPolicy(
                bob,
                "POL-2002",
                "Beta Insurance",
                "Third Party",
                "CC-456-DD",
                "Honda",
                "Civic",
                "2019"
            );
            AddSeedPolicy(
                alice,
                "POL-1001",
                "Acme Insurance",
                "Comprehensive",
                "AA-123-BB",
                "Toyota",
                "Corolla",
                "2020"
            );
            AddSeedPolicy(
                david,
                "POL-3003",
                "Gamma Insurance",
                "Comprehensive",
                "EE-789-FF",
                "Ford",
                "Focus",
                "2021"
            );
        }

        private void AddSeedPolicy( Client client, string policyNumber, string company, string coverage,
            string licensePlate, string brand, string model, string year)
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

            storage.SavePolicy(client, policy);
        }
    }
}

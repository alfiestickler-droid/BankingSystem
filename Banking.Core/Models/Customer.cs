using System;
using System.Collections.Generic;
using System.Text;

namespace Banking.Core.Models
{
    public class Customer
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Customer() { }

        public Customer(string name, string email)
        {
            FullName = name;
            Email = email;
        }
    }
}

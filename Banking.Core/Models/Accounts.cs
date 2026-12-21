using System;
using System.Collections.Generic;
using System.Text;

namespace Banking.Core.Models
{
    public class Accounts
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string AccountNumber { get; set; } = string.Empty;
        public string AccountType { get; set; } = string.Empty;
        public Decimal Balence { get; set; }
        public Guid CustomerId { get; set; }

        public Accounts() { }
    }
}

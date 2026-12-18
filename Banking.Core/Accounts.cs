using System;
using System.Collections.Generic;
using System.Text;

namespace Banking.Core
{
    public class Accounts
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string AccountNumber { get; set; } = string.Empty;
        public string AccountType { get; set; } = string.Empty;
    }
}

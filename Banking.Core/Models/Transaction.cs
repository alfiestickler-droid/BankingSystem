using System;
using System.Collections.Generic;
using System.Text;

namespace Banking.Core.Models
{
    public class TransactionM
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid AccountId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Reference { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public TransactionM() { }

        public TransactionM(Guid accountId, string transactionType, decimal amount, string reference, DateTime? createdAt = null)
        {
            AccountId = accountId;
            TransactionType = transactionType;
            Amount = amount;
            Reference = reference;
            CreatedAt = createdAt ?? DateTime.UtcNow;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace Banking.Core.Models
{
    public class CustomerFinancialSummary
    {
        public string CustomerName { get; set; } = string.Empty;
        public decimal TotalIncome { get; set; }
        public decimal TotalOutgoing { get; set; }
        public decimal TotalBalance { get; set; }
    }
}

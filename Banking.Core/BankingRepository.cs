using Banking.Core.Models;
using Microsoft.Data.SqlClient;

namespace Banking.Core
{
    public class BankingRepository
    {
        private readonly string _connectionString;

        public BankingRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void AddCustomer(Customer customer)
        {
            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlAddCust = @"
                  INSERT INTO Customers (Id, FullName, Email, CreatedAt)
                  VALUES (@Id, @Name, @Email, @DateCreated);";

            using SqlCommand command = new SqlCommand(sqlAddCust, connection);
            command.Parameters.AddWithValue("@Id", customer.Id);
            command.Parameters.AddWithValue("@Name", customer.FullName);
            command.Parameters.AddWithValue("@Email", customer.Email);
            command.Parameters.AddWithValue("@DateCreated", customer.CreatedAt);
            command.ExecuteNonQuery();
        }

        public Customer? SearchCustomer(string customer)
        {

            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlSearchCustomer = @"
                  SELECT Id, FullName, Email, CreatedAt
                  FROM Customers
                  WHERE FullName = @customer;";
            using SqlCommand command = new SqlCommand(sqlSearchCustomer, connection);
            command.Parameters.AddWithValue("@customer", customer);

            using SqlDataReader reader = command.ExecuteReader();

            if (reader.Read())
            {
                return new Customer
                {
                    Id = reader.GetGuid(0),
                    FullName = reader.GetString(1),
                    Email = reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3)
                };
            }

            return null;

        }

        public void OpenAccount(Accounts account)
        {
            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlOpenAcct = @"
                  INSERT INTO Accounts (Id, AccountNumber, AccountType, Balance, CustomerId)
                  VALUES (@Id, @AcctNum, @AcctType, @Balance, @CustId);";

            using SqlCommand command = new SqlCommand(sqlOpenAcct, connection);
            command.Parameters.AddWithValue("@Id", account.Id);
            command.Parameters.AddWithValue("@AcctNum", account.AccountNumber);
            command.Parameters.AddWithValue("@AcctType", account.AccountType);
            command.Parameters.AddWithValue("@Balance", account.Balance);
            command.Parameters.AddWithValue("@CustId", account.CustomerId);
            command.ExecuteNonQuery();
        }

        public List<Accounts> SearchAccountByCustomerId(Guid custId)
        {
            List<Accounts> SearchResults = new List<Accounts>();

            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlSearchByNumber = @"
                  SELECT Id, AccountNumber, AccountType, Balance, CustomerId
                  FROM Accounts
                  WHERE CustomerId = @Id
                  ORDER BY AccountNumber ASC;";

            SqlCommand command = new SqlCommand(sqlSearchByNumber, connection);
            command.Parameters.AddWithValue("@Id", custId);

            using SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                SearchResults.Add(new Accounts
                {
                    Id = reader.GetGuid(0),
                    AccountNumber = reader.GetString(1),
                    AccountType = reader.GetString(2),
                    Balance = reader.GetDecimal(3),
                    CustomerId = reader.GetGuid(4)
                });
            }

            return SearchResults;
        }

        public List<Accounts> SearchAccountsByType(string accountType)
        {
            List<Accounts> searchResults = new List<Accounts>();

            SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlSearchByAcctType = @"
                  SELECT Id, AccountNumber, AccountType, Balance, CustomerId
                  FROM Accounts
                  WHERE AccountType = @accountType
                  ORDER BY AccountNumber ASC;";

            SqlCommand command = new SqlCommand(sqlSearchByAcctType, connection);
            command.Parameters.AddWithValue("@accountType", accountType);

            SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                searchResults.Add(new Accounts
                {
                    Id = reader.GetGuid(0),
                    AccountNumber = reader.GetString(1),
                    AccountType = reader.GetString(2),
                    Balance = reader.GetDecimal(3),
                    CustomerId = reader.GetGuid(4)
                });
            }
            return searchResults;
        }

        public Accounts SearchAccountByNumber(string number)
        {
            Accounts searchResult = new Accounts();

            SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlSearchByCustId = @"
                  SELECT Id, AccountNumber, AccountType, Balance, CustomerId
                  FROM Accounts
                  WHERE AccountNumber = @number
                  ORDER BY AccountNumber ASC;";

            SqlCommand command = new SqlCommand(sqlSearchByCustId, connection);
            command.Parameters.AddWithValue("@number", number);

            SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                searchResult = (new Accounts
                {
                    Id = reader.GetGuid(0),
                    AccountNumber = reader.GetString(1),
                    AccountType = reader.GetString(2),
                    Balance = reader.GetDecimal(3),
                    CustomerId = reader.GetGuid(4)
                });
            }
            return searchResult;
        }

        public void Deposit(Guid account, decimal amount, string reference)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Transfer amount must be greater than zero.");

            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            bool accountCheck = CheckAccountExsists(account, connection);
            if (!accountCheck)
            {
                throw new ArgumentException($"Account {account} does not exist.");
            }

            const string sqlDeposit = @"
                  UPDATE Accounts
                  SET Balance = Balance + @amount
                  WHERE Id = @accountId;";

            using SqlCommand command = new SqlCommand(sqlDeposit, connection);
            command.Parameters.AddWithValue("@amount", amount);
            command.Parameters.AddWithValue("@accountId", account);
            command.ExecuteNonQuery();

            TransactionM deposit = new TransactionM(account, "Deposit", amount, reference);

            const string sqlAddTransaction = @"
                      INSERT INTO Transactions (Id, AccountId, TransactionType, Amount, Reference, CreatedAt)
                      VALUES (@Id, @AcctId, @TransType, @Amount, @Reference, @CreatedAt);";

            using SqlCommand commandAddTransaction = new SqlCommand(sqlAddTransaction, connection);
            commandAddTransaction.Parameters.AddWithValue("@Id", deposit.Id);
            commandAddTransaction.Parameters.AddWithValue("@AcctId", deposit.AccountId);
            commandAddTransaction.Parameters.AddWithValue("@TransType", deposit.TransactionType);
            commandAddTransaction.Parameters.AddWithValue("@Amount", deposit.Amount);
            commandAddTransaction.Parameters.AddWithValue("@Reference", deposit.Reference);
            commandAddTransaction.Parameters.AddWithValue("@CreatedAt", deposit.CreatedAt);
            commandAddTransaction.ExecuteNonQuery();
        }

        public void Withdraw(Guid account, decimal amount, string reference)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Transfer amount must be greater than zero.");

            SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            bool checkAccount = CheckAccountExsists(account, connection);
            if (!checkAccount)
            {
                throw new ArgumentException($"Could not find account {account}");
            }

            const string sqlWithdraw = @"
                  UPDATE Accounts
                  SET Balance = Balance - @amount
                  WHERE Id = @accountId;";

            SqlCommand command = new SqlCommand(sqlWithdraw, connection);
            command.Parameters.AddWithValue("@amount", amount);
            command.Parameters.AddWithValue("@accountId", account);
            command.ExecuteNonQuery();

            TransactionM withdraw = new TransactionM(account, "Deposit", amount, reference);

            const string sqlAddTransaction = @"
                      INSERT INTO Transactions (Id, AccountId, TransactionType, Amount, Reference, CreatedAt)
                      VALUES (@Id, @AcctId, @TransType, @Amount, @Reference, @CreatedAt);";

            using SqlCommand commandAddTransaction = new SqlCommand(sqlAddTransaction, connection);
            commandAddTransaction.Parameters.AddWithValue("@Id", withdraw.Id);
            commandAddTransaction.Parameters.AddWithValue("@AcctId", withdraw.AccountId);
            commandAddTransaction.Parameters.AddWithValue("@TransType", withdraw.TransactionType);
            commandAddTransaction.Parameters.AddWithValue("@Amount", withdraw.Amount);
            commandAddTransaction.Parameters.AddWithValue("@Reference", withdraw.Reference);
            commandAddTransaction.Parameters.AddWithValue("@CreatedAt", withdraw.CreatedAt);
            commandAddTransaction.ExecuteNonQuery();
        }

        public void TransferFunds(Guid fromAcctId, Guid toAcctId, decimal amount, string reference)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Transfer amount must be greater than zero.");

            if (fromAcctId == toAcctId)
                throw new ArgumentException("Source and destination accounts cannot be the same.");

            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                bool fromAcctCheck = CheckAccountExsists(fromAcctId, connection, transaction);
                if (!fromAcctCheck)
                {
                    throw new InvalidOperationException($"Can't find account {fromAcctId} to send money from");
                }

                bool toAcctCheck = CheckAccountExsists(toAcctId, connection, transaction);
                if (!toAcctCheck)
                {
                    throw new InvalidOperationException($"Can't find account {toAcctId} to send money to");
                }

                const string sqlCheckFunds = @"
                      SELECT Balance
                      FROM Accounts
                      WHERE Id = @fromAcctId;";
                using SqlCommand commandCheck = new SqlCommand(sqlCheckFunds, connection, transaction);
                commandCheck.Parameters.AddWithValue("@fromAcctId", fromAcctId);
                object? checkResult = commandCheck.ExecuteScalar();
                if (checkResult == null || Convert.ToDecimal(checkResult) < amount)
                {
                    throw new InvalidOperationException($"Account {fromAcctId} Either doesn't exsist or has a balence below {amount:C} (transfer amount)");
                }

                const string sqlTransferOut = @"
                      UPDATE Accounts
                      SET Balance = Balance - @amount
                      WHERE Id = @fromAcct;";

                using SqlCommand commandOut = new SqlCommand(sqlTransferOut, connection, transaction);

                commandOut.Parameters.AddWithValue("@fromAcct", fromAcctId);
                SqlParameter amountParameter = commandOut.Parameters.Add("@amount", System.Data.SqlDbType.Decimal);
                amountParameter.Precision = 18;
                amountParameter.Scale = 2;
                amountParameter.Value = amount;
                commandOut.ExecuteNonQuery();

                const string sqlTransferIn = @"
                      UPDATE Accounts
                      SET Balance = Balance + @amount2
                      WHERE Id = @toAcct;";

                using SqlCommand commandIn = new SqlCommand(sqlTransferIn, connection, transaction);

                commandIn.Parameters.AddWithValue("@toAcct", toAcctId);
                SqlParameter amountParameter2 = commandIn.Parameters.Add("@amount2", System.Data.SqlDbType.Decimal);
                amountParameter2.Precision = 18;
                amountParameter2.Scale = 2;
                amountParameter2.Value = amount;
                commandIn.ExecuteNonQuery();

                TransactionM transferOut = new TransactionM(fromAcctId, "Transfer Out", amount, reference);
                TransactionM transferIn = new TransactionM(toAcctId, "Transfer In", amount, reference);

                const string sqlTransferOutData = @"
                      INSERT INTO Transactions (Id, AccountId, TransactionType, Amount, Reference, CreatedAt)
                      VALUES (@Id, @AcctId, @TransType, @Amount, @Reference, @CreatedAt);";

                using SqlCommand commandOutData = new SqlCommand(sqlTransferOutData, connection, transaction);
                commandOutData.Parameters.AddWithValue("@Id", transferOut.Id);
                commandOutData.Parameters.AddWithValue("@AcctId", transferOut.AccountId);
                commandOutData.Parameters.AddWithValue("@TransType", transferOut.TransactionType);
                commandOutData.Parameters.AddWithValue("@Amount", transferOut.Amount);
                commandOutData.Parameters.AddWithValue("@Reference", transferOut.Reference);
                commandOutData.Parameters.AddWithValue("@CreatedAt", transferOut.CreatedAt);
                commandOutData.ExecuteNonQuery();

                const string sqlTransferInData = @"
                      INSERT INTO Transactions (Id, AccountId, TransactionType, Amount, Reference, CreatedAt)
                      VALUES (@Id, @AcctId, @TransType, @Amount, @Reference, @CreatedAt);";

                using SqlCommand commandInData = new SqlCommand(sqlTransferInData, connection, transaction);
                commandInData.Parameters.AddWithValue("@Id", transferIn.Id);
                commandInData.Parameters.AddWithValue("@AcctId", transferIn.AccountId);
                commandInData.Parameters.AddWithValue("@TransType", transferIn.TransactionType);
                commandInData.Parameters.AddWithValue("@Amount", transferIn.Amount);
                commandInData.Parameters.AddWithValue("@Reference", transferIn.Reference);
                commandInData.Parameters.AddWithValue("@CreatedAt", transferIn.CreatedAt);
                commandInData.ExecuteNonQuery();

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public List<TransactionM> GetPast30DaysTransactions(Guid accountId)
        {

            List<TransactionM> result = new List<TransactionM>();

            SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            bool accountValid = CheckAccountExsists(accountId, connection);
            if (!accountValid)
            {
                throw new InvalidOperationException($"Could not find account {accountId}");
            }

            const string sql30Days = @"
                         SELECT Id, AccountId, TransactionType, Amount, Reference, CreatedAt
                         FROM Transactions
                         WHERE AccountId = @accountId AND CreatedAt >= @30Days
                         ORDER BY CreatedAt DESC;";
            SqlCommand command = new SqlCommand(sql30Days, connection);
            command.Parameters.AddWithValue("@accountId", accountId);
            command.Parameters.AddWithValue("@30Days", DateTime.UtcNow.AddDays(-30));

            SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                result.Add(new TransactionM
                {
                    Id = reader.GetGuid(0),
                    AccountId = reader.GetGuid(1),
                    TransactionType = reader.GetString(2),
                    Amount = reader.GetDecimal(3),
                    Reference = reader.GetString(4),
                    CreatedAt = reader.GetDateTime(5)
                });
            }
            return result;
        }

        public CustomerFinancialSummary? GetCustomerFinancialSummary(Guid customerId)
        {
            SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlCustomerSummary = @"
                  WITH AccountTotals AS (
                  SELECT CustomerId, SUM(Balance) AS TotalBalance
                  FROM Accounts
                  WHERE CustomerId = @CustomerId
                  GROUP BY CustomerId
                  ),

                  TransactionTotals AS (
                  SELECT a.CustomerId,
                         SUM(CASE WHEN t.TransactionType IN ('Deposit', 'Transfer In') THEN t.Amount ELSE 0 END) AS TotalIncome,
                         SUM(CASE WHEN t.TransactionType IN ('Withdraw', 'Transfer Out') THEN t.Amount ELSE 0 END) AS TotalOutgoing
                         FROM Accounts a
                         INNER JOIN Transactions t ON a.Id = t.AccountId
                         WHERE a.CustomerId = @CustomerId
                         GROUP BY a.CustomerId
                  )
                  SELECT c.FullName AS CustomerName,
                         ISNULL(tt.TotalIncome, 0.00) AS TotalIncome,
                         ISNULL(tt.TotalOutgoing, 0.00) AS TotalOutgoing,
                         ISNULL(at.TotalBalance, 0.00) AS TotalBalance
                  FROM Customers c
                  LEFT JOIN AccountTotals at ON c.Id = at.CustomerId
                  LEFT JOIN TransactionTotals tt ON c.Id = tt.CustomerId
                  WHERE c.Id = @CustomerId;";
            SqlCommand command = new SqlCommand(sqlCustomerSummary, connection);
            command.Parameters.AddWithValue("@CustomerId", customerId);

            SqlDataReader reader = command.ExecuteReader();

            if (reader.Read())
            {
                return new CustomerFinancialSummary
                {
                    CustomerName = reader.GetString(0),
                    TotalIncome = reader.GetDecimal(1),
                    TotalOutgoing = reader.GetDecimal(2),
                    TotalBalance = reader.GetDecimal(3)
                };
            }
            return null;
        }

        public bool CheckAccountExsists(Guid account, SqlConnection connection, SqlTransaction? transaction = null)
        {


            const string sqlCheckAcct = @"
                  SELECT AccountNumber
                  FROM Accounts
                  WHERE Id = @accountId;";

            SqlCommand commandCheck = new SqlCommand(sqlCheckAcct, connection, transaction);
            commandCheck.Parameters.AddWithValue("@accountId", account);
            object? checkResult = commandCheck.ExecuteScalar();
            if (checkResult == null)
            {
                return false;
            }
            else
            {
                return true;
            }
        }
    }
}

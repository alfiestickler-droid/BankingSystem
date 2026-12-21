using Banking.Core.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Markup;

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
                  INSERT INTO Accounts (Id, AccountNumber, AccountType, Balence, CustomerId)
                  VALUES (@Id, @AcctNum, @AcctType, @Balence, @CustId);";

            using SqlCommand command = new SqlCommand( sqlOpenAcct, connection);
            command.Parameters.AddWithValue("@Id", account.Id);
            command.Parameters.AddWithValue("@AcctNum", account.AccountNumber);
            command.Parameters.AddWithValue("@AcctType", account.AccountType);
            command.Parameters.AddWithValue("@Balence", account.Balence);
            command.Parameters.AddWithValue("@CustId", account.CustomerId);
            command.ExecuteNonQuery();
        }

        public List<Accounts> SearchAccountByCustomerId(Guid custId)
        {
            List<Accounts> SearchResults = new List<Accounts>();

            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlSearchByNumber = @"
                  SELECT (Id, AccountNumber, AccountType, Balence, CustomerId)
                  FROM Accounts
                  WHERE CustomerId = @Id
                  ORDER BY Account Number ASC;";

            SqlCommand command = new SqlCommand(sqlSearchByNumber, connection);
            command.Parameters.AddWithValue("@Id", custId);

            using SqlDataReader reader = command.ExecuteReader();

            while(reader.Read())
            {
                SearchResults.Add(new Accounts
                {
                    Id = reader.GetGuid(0),
                    AccountNumber = reader.GetString(1),
                    AccountType = reader.GetString(2),
                    Balence = reader.GetDecimal(3),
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
                  SELECT (Id, AccountNumber, AccountType, Balence, CustomerId)
                  FROM Accounts
                  WHERE Account Type = @accountType
                  ORDER BY AccountNumber ASC;";

            SqlCommand command = new SqlCommand(sqlSearchByAcctType, connection);
            command.Parameters.AddWithValue("@accountType", accountType);

            SqlDataReader reader = command.ExecuteReader();

            while(reader.Read())
            {
                searchResults.Add(new Accounts
                {
                    Id = reader.GetGuid(0),
                    AccountNumber = reader.GetString(1),
                    AccountType = reader.GetString(2),
                    Balence = reader.GetDecimal(3),
                    CustomerId = reader.GetGuid(4)
                });
            }
            return searchResults;
        }

        public List<Accounts> SearchAccountByNumber(string number)
        {
            List<Accounts> searchResults = new List<Accounts>();

            SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlSearchByCustId = @"
                  SELECT (Id, AccountNumber, AccountType, Balence, CustomerId)
                  FROM Accounts
                  WHERE AccountNumber = @number
                  ORDER BY AccountNumber ASC;";

            SqlCommand command = new SqlCommand(sqlSearchByCustId, connection);
            command.Parameters.AddWithValue("@number", number);

            SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                searchResults.Add(new Accounts
                {
                    Id= reader.GetGuid(0),
                    AccountNumber = reader.GetString(1),
                    AccountType = reader.GetString(2),
                    Balence = reader.GetDecimal(3),
                    CustomerId = reader.GetGuid(4)
                });
            }
            return searchResults;
        }

        public void TransferFunds(Guid fromAcctId, Guid toAcctId, decimal amount, string reference)
        {
            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                bool fromAcctCheck = CheckAccountExsists(fromAcctId);
                if (!fromAcctCheck)
                {
                    throw new InvalidOperationException($"Can't find account {fromAcctId} to send money from");
                }

                bool toAcctCheck = CheckAccountExsists(toAcctId);
                if (!toAcctCheck)
                {
                    throw new InvalidOperationException($"Can't find account {toAcctId} to send money to");
                }

                const string sqlCheckFunds = @"
                      SELECT Balence
                      FROM Account
                      WHERE CustomerId = @fromAcctId;";
                using SqlCommand commandCheck = new SqlCommand(sqlCheckFunds, connection);
                commandCheck.Parameters.AddWithValue("@fromAcctId", fromAcctId);
                object? checkResult = commandCheck.ExecuteScalar();
                if (checkResult == null || Convert.ToInt32(checkResult) < amount)
                {
                    throw new InvalidOperationException($"Account {fromAcctId} Either doesn't exsist or has a balence below {amount:C} (transfer amount)");
                }

                const string sqlTransferOut = @"
                      UPDATE Accounts
                      SET Balence = Balence - @amount
                      WHERE CustomerId = @fromAcct;";

                using SqlCommand commandOut = new SqlCommand( sqlTransferOut, connection);
                commandOut.Parameters.AddWithValue("@amount", amount);
                commandOut.Parameters.AddWithValue("@fromAcct", fromAcctId);
                commandOut.ExecuteNonQuery();

                const string sqlTransferIn = @"
                      UPDATE Accounts
                      SET Balence = Balence + @amount
                      WHERE CustomerId = @toAcct;";

                using SqlCommand commandIn = new SqlCommand(sqlTransferIn, connection);
                commandOut.Parameters.AddWithValue("@amount", amount);
                commandOut.Parameters.AddWithValue("@toAcct", toAcctId);
                commandOut.ExecuteNonQuery();

                Transaction transferOut = new Transaction(fromAcctId, "Transfer Out", amount, reference);
                Transaction transferIn = new Transaction(toAcctId, "Transfer In", amount, reference);

                const string sqlTransferOutData = @"
                      INSERT INTO Transactions (Id, AccountId, TransactionType, Amount, Reference, CreatedAt)
                      VALUES (@Id, @AcctId, @TransType, @Amount, @Reference, @CreatedAt);";

                using SqlCommand commandOutData = new SqlCommand(sqlTransferOutData, connection);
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

                using SqlCommand commandInData = new SqlCommand(sqlTransferInData, connection);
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

        public bool CheckAccountExsists(Guid account)
        {
            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlCheckAcct = @"
                  SELECT FullName
                  FROM Customer
                  WHERE Id = @accountId;";

            SqlCommand commandCheck = new SqlCommand(sqlCheckAcct, connection);
            commandCheck.Parameters.AddWithValue("@accountId", account);
            object? checkResult = commandCheck.ExecuteScalar();
            if(checkResult == null)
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

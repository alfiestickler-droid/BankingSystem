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
                  INSERT INTO Customers (Id, FullName, Email, DateCreated)
                  VALUES (@Id, @Name, @Email, @DateCreated);";

            using SqlCommand command = new SqlCommand(sqlAddCust, connection);
            command.Parameters.AddWithValue("@Id", customer.Id);
            command.Parameters.AddWithValue("@Name", customer.FullName);
            command.Parameters.AddWithValue("@Email", customer.Email);
            command.Parameters.AddWithValue("@DateCreated", customer.DateCreated);
            command.ExecuteNonQuery();
        }

        public void OpenAccount(Accounts account)
        {
            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlOpenAcct = @"
                  INSERT INTO Accounts (Id, AccountNumber, AccountType, Balence, CustomerId)
                  VALUES (@Id, @AcctNum, @AcctType, @Balence, @CustId);";

            SqlCommand command = new SqlCommand( sqlOpenAcct, connection);
            command.Parameters.AddWithValue("Id", account.Id);
            command.Parameters.AddWithValue("AcctNum", account.AccountNumber);
            command.Parameters.AddWithValue("AcctType", account.AccountType);
            command.Parameters.AddWithValue("Balence", account.Balence);
            command.Parameters.AddWithValue("CustId", account.CustomerId);
            command.ExecuteNonQuery();
        }
    }
}

using Banking.Core;
using Banking.Core.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Runtime.InteropServices.Marshalling;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Transactions;

namespace Banking.Tests
{
    public class BankingTests1 : IDisposable
    {

        private readonly string _dbname;
        private readonly string _connectionString;
        private readonly BankingRepository _bank;

        public BankingTests1()
        {
            _dbname = $"BankingTests1_{Guid.NewGuid()}";
            _connectionString = $"Server=(localdb)\\mssqllocaldb;Database={_dbname};Trusted_Connection=True;TrustServerCertificate=True;";

            CreateTestDatabaseAndTables();
            _bank = new BankingRepository(_connectionString);
        }

        [Fact]
        public void CreateNewCustomer_SearchCustomer_CreatethenSearchforCustomer()
        {
            Customer customer = new Customer("Kevin Jimanez", "kjim25@gmail.com");

            _bank.AddCustomer(customer);
            Customer? customerSearchResult = _bank.SearchCustomer("Kevin Jimanez");

            Assert.Equal("Kevin Jimanez", customerSearchResult.FullName);
            Assert.Equal("kjim25@gmail.com", customerSearchResult.Email);
        }

        [Fact]
        public void CreateNewAccounts_SearchBy_AccountType_AccountNumber_CustomerId()
        {
            Customer customer = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Accounts currentaccount = new Accounts("KnJz001", "Current", 1243.54m, customer.Id);
            Accounts savingaccount = new Accounts("KnJz002", "Saving", 20423.42m, customer.Id);

            _bank.AddCustomer(customer);
            _bank.OpenAccount(currentaccount);
            _bank.OpenAccount(savingaccount);

            List<Accounts> byType = _bank.SearchAccountsByType("Current");
            Accounts byNumber = _bank.SearchAccountByNumber("KnJz001");
            List<Accounts> byId = _bank.SearchAccountByCustomerId(customer.Id);

            Assert.Equal("KnJz001", byType[0].AccountNumber);
            Assert.Equal(1243.54m, byNumber.Balance);
            Assert.Equal("KnJz001", byId[0].AccountNumber);
            Assert.Equal("KnJz002", byId[1].AccountNumber);
        }

        [Fact]
        public void TransferFunds()
        {
            Customer customer1 = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Customer customer2 = new Customer("Kaine Applegate", "kapp84@gmail.com");
            Accounts currentaccount1 = new Accounts("KnJz001", "Current", 2000.00m, customer1.Id);
            Accounts currentaccount2 = new Accounts("KeAe001", "Current", 1000.00m, customer2.Id);

            _bank.AddCustomer(customer1);
            _bank.AddCustomer(customer2);
            _bank.OpenAccount(currentaccount1);
            _bank.OpenAccount(currentaccount2);

            _bank.TransferFunds(currentaccount1.Id, currentaccount2.Id, 100.00m, "Gift");
            Accounts fromAcct = _bank.SearchAccountByNumber("KnJz001");
            Accounts toAcct = _bank.SearchAccountByNumber("KeAe001");


            Assert.Equal(1900.00m, fromAcct.Balance);
            Assert.Equal(1100.00m, toAcct.Balance);

        }

        [Fact]
        public void TransferFunds_Fail_NegitiveAmount()
        {
            Customer customer1 = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Customer customer2 = new Customer("Kaine Applegate", "kapp84@gmail.com");
            Accounts currentaccount1 = new Accounts("KnJz001", "Current", 2000.00m, customer1.Id);
            Accounts currentaccount2 = new Accounts("KeAe001", "Current", 1000.00m, customer2.Id);

            _bank.AddCustomer(customer1);
            _bank.AddCustomer(customer2);
            _bank.OpenAccount(currentaccount1);
            _bank.OpenAccount(currentaccount2);

            Assert.Throws<ArgumentOutOfRangeException>(() => _bank.TransferFunds(currentaccount1.Id, currentaccount2.Id, -100.00m, "Gift"));
        }

        [Fact]
        public void TransferFunds_Fails_SameAccount()
        {
            Customer customer1 = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Accounts currentaccount1 = new Accounts("KnJz001", "Current", 2000.00m, customer1.Id);

            _bank.AddCustomer(customer1);
            _bank.OpenAccount(currentaccount1);

            Assert.Throws<ArgumentException>(() => _bank.TransferFunds(currentaccount1.Id, currentaccount1.Id, 100.00m, "Gift"));
        }

        [Fact]
        public void Get30DaysTransactions_transactionsIn30Days_transactionsOutside30DaysDont()
        {
            Customer customer1 = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Customer customer2 = new Customer("Kaine Applegate", "kapp84@gmail.com");
            Accounts currentaccount1 = new Accounts("KnJz001", "Current", 2000.00m, customer1.Id);
            Accounts currentaccount2 = new Accounts("KeAe001", "Current", 1000.00m, customer2.Id);

            _bank.AddCustomer(customer1);
            _bank.AddCustomer(customer2);
            _bank.OpenAccount(currentaccount1);
            _bank.OpenAccount(currentaccount2);
            _bank.TransferFunds(currentaccount1.Id, currentaccount2.Id, 100.00m, "Gift");
            _bank.TransferFunds(currentaccount2.Id, currentaccount1.Id, 500.00m, "Expense");


            using SqlConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            const string sqlnewTransactionOutside30Days = @"
                      INSERT INTO Transactions (Id, AccountId, TransactionType, Amount, Reference, CreatedAt)
                      VALUES (@Id, @AcctId, @TransType, @Amount, @Reference, @CreatedAt);";

            using SqlCommand command = new SqlCommand(sqlnewTransactionOutside30Days, connection);
            command.Parameters.AddWithValue("@Id", Guid.NewGuid());
            command.Parameters.AddWithValue("@AcctId", currentaccount1.Id);
            command.Parameters.AddWithValue("@TransType", "TransferOut");
            command.Parameters.AddWithValue("@Amount", 400.00m);
            command.Parameters.AddWithValue("@Reference", "Even");
            command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow.AddDays(-40));
            command.ExecuteNonQuery();

            List<Core.Models.TransactionM> result = _bank.GetPast30DaysTransactions(currentaccount1.Id);

            const string sqlNumOfRowsInTransactions = "SELECT COUNT(*) FROM Transactions;";
            using SqlCommand command1 = new SqlCommand(sqlNumOfRowsInTransactions, connection);
            int transactionRowCount = Convert.ToInt32(command1.ExecuteScalar());

            Assert.Equal(5, transactionRowCount);
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void GetCustomerFinancialSummary()
        {
            Customer customer1 = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Customer customer2 = new Customer("Kaine Applegate", "kapp84@gmail.com");
            Accounts currentaccount1 = new Accounts("KnJz001", "Current", 2000.00m, customer1.Id);
            Accounts currentaccount2 = new Accounts("KeAe001", "Current", 1000.00m, customer2.Id);

            _bank.AddCustomer(customer1);
            _bank.AddCustomer(customer2);
            _bank.OpenAccount(currentaccount1);
            _bank.OpenAccount(currentaccount2);

            _bank.TransferFunds(currentaccount1.Id, currentaccount2.Id, 100.00m, "Gift");
            _bank.TransferFunds(currentaccount2.Id, currentaccount1.Id, 500.00m, "Expense");
            _bank.TransferFunds(currentaccount1.Id, currentaccount2.Id, 800.00m, "Gift");
            _bank.TransferFunds(currentaccount2.Id, currentaccount1.Id, 300.00m, "Expense");
            _bank.TransferFunds(currentaccount1.Id, currentaccount2.Id, 500.00m, "Gift");
            _bank.TransferFunds(currentaccount2.Id, currentaccount1.Id, 200.00m, "Expense");

            CustomerFinancialSummary result = _bank.GetCustomerFinancialSummary(customer1.Id);

            Assert.Equal("Kevin Jimanez", result.CustomerName);
            Assert.Equal(1000.00m, result.TotalIncome);
            Assert.Equal(1400.00m, result.TotalOutgoing);
            Assert.Equal(1600.00m, result.TotalBalance);
        }

        [Fact]
        public void DepositIntoAccount()
        {
            Customer customer1 = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Accounts currentaccount1 = new Accounts("KnJz001", "Current", 2000.00m, customer1.Id);

            _bank.AddCustomer(customer1);
            _bank.OpenAccount(currentaccount1);

            _bank.Deposit(currentaccount1.Id, 256.65m, "Gift");

            Accounts account = _bank.SearchAccountByNumber("KnJz001");

            Assert.Equal(2256.65m, account.Balance);
        }

        [Fact]
        public void WithdrawFromAccount()
        {
            Customer customer1 = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Accounts currentaccount1 = new Accounts("KnJz001", "Current", 2000.00m, customer1.Id);

            _bank.AddCustomer(customer1);
            _bank.OpenAccount(currentaccount1);

            _bank.Withdraw(currentaccount1.Id, 256.65m, "Gift");

            Accounts account = _bank.SearchAccountByNumber("KnJz001");

            Assert.Equal(1743.35m, account.Balance);
        }

        [Fact]
        public void DepositToAccount_Fail_AmountBelowZero()
        {
            Customer customer1 = new Customer("Kevin Jimanez", "kjim25@gmail.com");
            Accounts currentaccount1 = new Accounts("KnJz001", "Current", 2000.00m, customer1.Id);

            _bank.AddCustomer(customer1);
            _bank.OpenAccount(currentaccount1);

            Assert.Throws<ArgumentOutOfRangeException>(()  => _bank.Deposit(currentaccount1.Id, -256.65m, "Gift"));
        }

        private void CreateTestDatabaseAndTables()
        {
            const string masterConnection = "Server=(localdb)\\mssqllocaldb;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
            using(SqlConnection connection = new SqlConnection(masterConnection))
            {
                connection.Open();
                using SqlCommand command = new SqlCommand($"CREATE DATABASE [{_dbname}];", connection);
                command.ExecuteNonQuery();
            }

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                const string sqlTestTables = @"
                      CREATE TABLE [dbo].[Customers] (
                      [Id]        UNIQUEIDENTIFIER NOT NULL,
                      [FullName]  NVARCHAR (100)   NOT NULL,
                      [Email]     NVARCHAR (150)   NOT NULL,
                      [CreatedAt] DATETIME2 (7)    NOT NULL,
                      PRIMARY KEY CLUSTERED ([Id] ASC)
                      );

                      CREATE TABLE [dbo].[Accounts] (
                      [Id]            UNIQUEIDENTIFIER NOT NULL,
                      [AccountNumber] NVARCHAR (20)    NOT NULL,
                      [AccountType]   NVARCHAR (30)    NOT NULL,
                      [Balance]       DECIMAL (18, 2)  NOT NULL,
                      [CustomerId]    UNIQUEIDENTIFIER NOT NULL,
                      PRIMARY KEY CLUSTERED ([Id] ASC),
                      FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers] ([Id]),
                      CHECK ([Balance]>=(0))
                      );

                      CREATE TABLE[dbo].[Transactions] (
                      [Id]              UNIQUEIDENTIFIER NOT NULL,
                      [AccountId] UNIQUEIDENTIFIER NOT NULL,
                      [TransactionType] NVARCHAR(20)    NOT NULL,
                      [Amount]          DECIMAL(18, 2)  NOT NULL,
                      [Reference]       NVARCHAR(100)   NOT NULL,
                      [CreatedAt]       DATETIME2(7)    NOT NULL,
                      PRIMARY KEY CLUSTERED([Id] ASC),
                      FOREIGN KEY([AccountId]) REFERENCES[dbo].[Accounts]([Id]),
                      CHECK([Amount] > (0))
                      );";

                using SqlCommand commandTables = new SqlCommand(sqlTestTables, connection);
                commandTables.ExecuteNonQuery();
            }
        }


        public void Dispose()
        {
            const string masterConnection = "Server=(localdb)\\mssqllocaldb;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
            using SqlConnection connection = new SqlConnection(masterConnection);
            connection.Open();

            using SqlCommand command = new SqlCommand($"ALTER DATABASE [{_dbname}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_dbname}]", connection);
            command.ExecuteNonQuery();
        }
    }
}

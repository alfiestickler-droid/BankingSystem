using Banking.Core;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.Marshalling;
using System.Text;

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

                      CREATE TABLE [dbo].[Transactions] (
                      [Id]              UNIQUEIDENTIFIER NOT NULL,
                      [AccountId]       UNIQUEIDENTIFIER NOT NULL,
                      [TransactionType] NVARCHAR (20)    NOT NULL,
                      [Amount]          DECIMAL (18, 2)  NOT NULL,
                      [Reference]       NVARCHAR (100)   NOT NULL,
                      [CreatedAt]       DATETIME2 (7)    NOT NULL,
                      PRIMARY KEY CLUSTERED ([Id] ASC),
                      FOREIGN KEY ([AccountId]) REFERENCES [dbo].[Accounts] ([Id]),
                      CHECK ([Amount]>(0))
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
                      );";

                using SqlCommand commandTables = new SqlCommand(sqlTestTables, connection);
                commandTables.ExecuteNonQuery();
            }
        }
    }
}

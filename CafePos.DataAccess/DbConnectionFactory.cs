using System.Data;
using Microsoft.Data.SqlClient;

namespace CafePos.DataAccess;

public class DbConnectionFactory
{
    public string ServerName { get; }
    public string DatabaseName { get; }
    public string ConnectionString { get; }
    public string MasterConnectionString { get; }

    public DbConnectionFactory(string serverName = @".\SQLEXPRESS", string databaseName = "CafePosDb")
    {
        ServerName = serverName;
        DatabaseName = databaseName;
        ConnectionString = $"Server={serverName};Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=10;";
        MasterConnectionString = $"Server={serverName};Database=master;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=10;";
    }

    public IDbConnection CreateConnection() => new SqlConnection(ConnectionString);
    public IDbConnection CreateMasterConnection() => new SqlConnection(MasterConnectionString);
}

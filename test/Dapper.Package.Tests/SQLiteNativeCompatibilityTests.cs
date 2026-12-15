using Microsoft.Data.Sqlite;

namespace Abp.Dapper.Tests;

public class SQLiteNativeCompatibilityTests
{
    [Fact]
    public void SQLitePCLRaw3_应完成初始化和Crud()
    {
        SQLitePCL.Batteries.Init();
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE contracts(id INTEGER, name TEXT);" +
                              "INSERT INTO contracts VALUES (7, '历史合同');" +
                              "SELECT name FROM contracts WHERE id = 7;";

        Assert.Equal("历史合同", command.ExecuteScalar());
    }
}

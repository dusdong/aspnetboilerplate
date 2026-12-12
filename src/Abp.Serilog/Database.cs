#nullable enable annotations
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Serilog.Exceptions.Core;
using Serilog.Exceptions.Destructurers;

namespace Abp.Serilog.Sql;

public class SqlExceptionDestructurer : ExceptionDestructurer
{
    public override Type[] TargetTypes => [typeof(SqlException)];

    public override void Destructure(Exception exception, IExceptionPropertiesBag propertiesBag,
        Func<Exception, IReadOnlyDictionary<string, object>> destructureException)
    {
        propertiesBag.AddProperty("Type", typeof(SqlException).FullName);
        propertiesBag.AddProperty("Number", ((SqlException)exception).Number);
    }
}

public class DbUpdateExceptionDestructurer : ExceptionDestructurer
{
    public override Type[] TargetTypes => [typeof(DbUpdateException), typeof(DbUpdateConcurrencyException)];

    public override void Destructure(Exception exception, IExceptionPropertiesBag propertiesBag,
        Func<Exception, IReadOnlyDictionary<string, object>> destructureException)
    {
        var category = exception is DbUpdateConcurrencyException
            ? typeof(DbUpdateConcurrencyException) : typeof(DbUpdateException);
        propertiesBag.AddProperty("Type", category.FullName);
        propertiesBag.AddProperty("Operation", "Update");
    }
}

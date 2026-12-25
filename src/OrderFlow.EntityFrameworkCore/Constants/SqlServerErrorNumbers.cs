namespace OrderFlow.EntityFrameworkCore.Constants;

/// <summary>The SQL Server error numbers the exception mapper knows.</summary>
public static class SqlServerErrorNumbers
{
    /// <summary>The client waited too long for an answer (a number of SqlClient, not of the server).</summary>
    public const int Timeout = -2;

    /// <summary>The first severity that ends the connection. A failed connection has it too.</summary>
    public const byte FatalSeverity = 20;

    /// <summary>A row conflicts with a CHECK or FOREIGN KEY constraint.</summary>
    public const int ConstraintConflict = 547;

    /// <summary>A duplicate key in a unique index.</summary>
    public const int UniqueIndexViolation = 2601;

    /// <summary>A duplicate key in a unique or primary key constraint.</summary>
    public const int UniqueConstraintViolation = 2627;
}

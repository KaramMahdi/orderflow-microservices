namespace Domain.Shared.Layer.Constants;

/// <summary>
/// The authorization policies the controllers name. The roles of each policy are defined once, in
/// Shared.AspNetCore. A policy that ends with Own opens only the data of the signed-in user; the application
/// services check the owner.
/// </summary>
public static class PolicyNames
{
    /// <summary>Changes categories, products, prices and stock, and sees inactive products.</summary>
    public const string ProductsManage = "Products.Manage";

    /// <summary>Registers as a customer and reads the own profile.</summary>
    public const string CustomersOwn = "Customers.Own";

    /// <summary>Reads every customer.</summary>
    public const string CustomersRead = "Customers.Read";

    /// <summary>Places orders and reads the own ones.</summary>
    public const string OrdersOwn = "Orders.Own";

    /// <summary>Works with the orders of every customer.</summary>
    public const string OrdersManage = "Orders.Manage";

    /// <summary>Pays the own orders and reads the own payments.</summary>
    public const string PaymentsOwn = "Payments.Own";

    /// <summary>Reads every payment.</summary>
    public const string PaymentsRead = "Payments.Read";

    /// <summary>Reads the own notifications.</summary>
    public const string NotificationsOwn = "Notifications.Own";

    /// <summary>Uploads files. Opening one has no policy: the record the file belongs to decides (ADR-0011).</summary>
    public const string FilesUpload = "Files.Upload";

    /// <summary>Reads the records of the files, whatever their status.</summary>
    public const string FilesRead = "Files.Read";

    /// <summary>Lists users, changes their roles and disables them.</summary>
    public const string UsersManage = "Users.Manage";
}

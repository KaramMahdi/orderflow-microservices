namespace OrderFlow.HttpApi.Constants;

/// <summary>
/// The addresses of the API, one nested class per controller. An id that is not a Guid matches no route, so it
/// answers 404. "mine" and "me" are the data of the signed-in user.
/// </summary>
public static class ApiRoutes
{
    private const string Prefix = "api/";
    private const string ById = "{id:guid}";

    /// <summary>Products with their categories and stock.</summary>
    public static class Products
    {
        /// <summary>The address of the controller, and of the public product list.</summary>
        public const string Root = Prefix + "products";

        /// <summary>One product.</summary>
        public const string Item = ById;

        /// <summary>The search by the start of the name (ADR-0014).</summary>
        public const string Search = "search";

        /// <summary>The administration list.</summary>
        public const string AdminList = "admin";

        /// <summary>One product with its audit columns.</summary>
        public const string AdminItem = AdminList + "/" + ById;

        /// <summary>The name of a product.</summary>
        public const string Name = ById + "/name";

        /// <summary>The price of a product in one currency.</summary>
        public const string Price = ById + "/price";

        /// <summary>The image of a product.</summary>
        public const string Image = ById + "/image";

        /// <summary>Lists a product again.</summary>
        public const string Activate = ById + "/activate";

        /// <summary>Takes a product out of the lists.</summary>
        public const string Deactivate = ById + "/deactivate";

        /// <summary>The categories.</summary>
        public const string Categories = "categories";

        /// <summary>One category.</summary>
        public const string Category = Categories + "/" + ById;

        /// <summary>The currencies that a user can choose for the prices.</summary>
        public const string Currencies = "currencies";

        /// <summary>The first stock record of a product.</summary>
        public const string Stock = "stock";

        /// <summary>The stock of a product.</summary>
        public const string StockOfProduct = "{productId:guid}/" + Stock;
    }

    /// <summary>Customers.</summary>
    public static class Customers
    {
        /// <summary>The address of the controller.</summary>
        public const string Root = Prefix + "customers";

        /// <summary>One customer.</summary>
        public const string Item = ById;

        /// <summary>The customer of the signed-in user.</summary>
        public const string Me = "me";
    }

    /// <summary>Orders.</summary>
    public static class Orders
    {
        /// <summary>The address of the controller.</summary>
        public const string Root = Prefix + "orders";

        /// <summary>One order of any customer.</summary>
        public const string Item = ById;

        /// <summary>One order of any customer, by its business number (ADR-0024).</summary>
        public const string ByNumber = "by-number/{orderNumber}";

        /// <summary>The orders of the signed-in customer.</summary>
        public const string Mine = "mine";

        /// <summary>One order of the signed-in customer.</summary>
        public const string MineItem = Mine + "/" + ById;
    }

    /// <summary>Payments.</summary>
    public static class Payments
    {
        /// <summary>The address of the controller.</summary>
        public const string Root = Prefix + "payments";

        /// <summary>One payment of any customer.</summary>
        public const string Item = ById;

        /// <summary>The attempts of one payment of the signed-in customer.</summary>
        public const string Attempts = ById + "/attempts";

        /// <summary>The payments of an order of the signed-in customer.</summary>
        public const string Mine = "mine";
    }

    /// <summary>Files.</summary>
    public static class Files
    {
        /// <summary>The address of the controller, of the upload and of the list.</summary>
        public const string Root = Prefix + "files";

        /// <summary>The record of a file.</summary>
        public const string Item = ById;

        /// <summary>The content of a file: the download.</summary>
        public const string Content = ById + "/content";
    }

    /// <summary>Users and roles, kept in Keycloak (ADR-0025).</summary>
    public static class Users
    {
        /// <summary>The address of the controller.</summary>
        public const string Root = Prefix + "users";

        /// <summary>One user.</summary>
        public const string Item = ById;

        /// <summary>One role of a user.</summary>
        public const string Role = ById + "/roles/{role}";

        /// <summary>Stops a user from signing in.</summary>
        public const string Disable = ById + "/disable";
    }
}

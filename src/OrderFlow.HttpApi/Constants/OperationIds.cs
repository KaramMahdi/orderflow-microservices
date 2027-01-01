namespace OrderFlow.HttpApi.Constants;

/// <summary>
/// The names of the actions in the OpenAPI document. The generated client of the website has a function for each of them
/// (ADR-0036), so a change breaks its code. They do not follow the names of the methods: those can change freely.
/// </summary>
internal static class OperationIds
{
    public const string GetProducts = "getProducts";
    public const string SearchProducts = "searchProducts";
    public const string GetProduct = "getProduct";
    public const string GetProductsForAdmin = "getProductsForAdmin";
    public const string GetProductForAdmin = "getProductForAdmin";
    public const string CreateProduct = "createProduct";
    public const string RenameProduct = "renameProduct";
    public const string SetProductPrice = "setProductPrice";
    public const string SetProductImage = "setProductImage";
    public const string ActivateProduct = "activateProduct";
    public const string DeactivateProduct = "deactivateProduct";
    public const string GetCategories = "getCategories";
    public const string GetCategory = "getCategory";
    public const string CreateCategory = "createCategory";
    public const string GetCurrencies = "getCurrencies";
    public const string CreateStock = "createStock";
    public const string GetStock = "getStock";
    public const string AdjustStock = "adjustStock";

    public const string RegisterCustomer = "registerCustomer";
    public const string GetMyCustomer = "getMyCustomer";
    public const string UpdateMyCustomer = "updateMyCustomer";
    public const string GetCustomer = "getCustomer";
    public const string GetCustomers = "getCustomers";

    public const string CreateOrder = "createOrder";
    public const string GetMyOrders = "getMyOrders";
    public const string GetMyOrder = "getMyOrder";
    public const string GetOrders = "getOrders";
    public const string GetOrder = "getOrder";
    public const string GetOrderByNumber = "getOrderByNumber";

    public const string StartPayment = "startPayment";
    public const string RetryPayment = "retryPayment";
    public const string GetMyPayments = "getMyPayments";
    public const string GetPayments = "getPayments";
    public const string GetPayment = "getPayment";

    public const string UploadFile = "uploadFile";
    public const string DownloadFile = "downloadFile";
    public const string GetFiles = "getFiles";
    public const string GetFile = "getFile";

    public const string GetUsers = "getUsers";
    public const string GetUser = "getUser";
    public const string AssignUserRole = "assignUserRole";
    public const string RemoveUserRole = "removeUserRole";
    public const string DisableUser = "disableUser";
}

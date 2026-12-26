using Envanex.Domain.Common;

namespace Envanex.Application.Products;

public static class ProductListErrors
{
    public static readonly Error PageOutOfRange = new("ProductList.PageOutOfRange", "The requested page is outside the range that the product list serves.");
}

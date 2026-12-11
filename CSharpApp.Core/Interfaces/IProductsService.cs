namespace CSharpApp.Core.Interfaces;

public interface IProductsService
{
    Task<IReadOnlyCollection<Product>> GetProducts(CancellationToken cancellationToken);

    /// <summary>Returns <c>null</c> when there is no product with this id.</summary>
    Task<Product?> GetProduct(int id, CancellationToken cancellationToken);
}
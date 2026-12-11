namespace CSharpApp.Core.Interfaces;

public interface ICategoriesService
{
    Task<IReadOnlyCollection<Category>> GetCategories(CancellationToken cancellationToken);

    /// <summary>Returns the category slugs only.</summary>
    Task<IReadOnlyCollection<string>> GetCategoryList(CancellationToken cancellationToken);

    /// <summary>Returns an empty collection when there is no category with this slug.</summary>
    Task<IReadOnlyCollection<Product>> GetProductsByCategory(string slug, CancellationToken cancellationToken);
}

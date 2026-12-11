namespace CSharpApp.Infrastructure.Configuration;

public static class DefaultConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDefaultConfiguration(IConfiguration configuration)
        {
            services.Configure<RestApiSettings>(configuration.GetSection(nameof(RestApiSettings)));
            services.Configure<HttpClientSettings>(configuration.GetSection(nameof(HttpClientSettings)));

            services.AddSingleton<IProductsService, ProductsService>();
            services.AddSingleton<ICategoriesService, CategoriesService>();
            services.AddSingleton<IAuthService, AuthService>();
            services.AddMediator(options => options.Assemblies = [typeof(GetProductsQuery)]);

            return services;
        }
    }
}

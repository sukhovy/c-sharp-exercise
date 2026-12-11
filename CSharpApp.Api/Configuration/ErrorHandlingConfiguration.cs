namespace CSharpApp.Api.Configuration;

public static class ErrorHandlingConfiguration
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Tells the exception handler which status a failure of the upstream API gets. The response stays
        /// the ProblemDetails it already writes, and the exception is still logged.
        /// </summary>
        public IServiceCollection AddErrorHandlingConfiguration() =>
            services.AddExceptionHandler(options => options.StatusCodeSelector = exception => exception switch
            {
                // The upstream API did not answer in time.
                TimeoutRejectedException => StatusCodes.Status504GatewayTimeout,
                // The circuit breaker is open: the upstream API keeps failing, so it is not even called.
                BrokenCircuitException => StatusCodes.Status503ServiceUnavailable,
                // The upstream API could not be reached or answered with an error.
                HttpRequestException => StatusCodes.Status502BadGateway,
                // Anything else is a fault of ours.
                _ => StatusCodes.Status500InternalServerError,
            });
    }
}

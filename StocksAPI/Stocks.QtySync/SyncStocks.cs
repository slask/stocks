using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Stocks.Data;
using Stocks.QtySync.Gomag.Requests;

namespace Stocks.QtySync;

public class SyncStocks(ILogger<SyncStocks> logger, StocksDbContext db, GomagApiClient apiClient)
{
    [Function("SyncStocks")]
    public async Task Run([TimerTrigger("0 */1 * * * *")] TimerInfo myTimer, CancellationToken cancellationToken)
    {
        logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        var productCount = await db.Products.CountAsync(cancellationToken);
        logger.LogInformation("Products in database: {productCount}", productCount);

        var products = await apiClient.ListProductsAsync(new ListProductsRequest(), allPages: true, cancellationToken);
        if (products.IsSuccess)
        {
            logger.LogInformation("Fetched {productCount} products from Gomag. Ids: {productIds}",
                products.Value.Products.Count,
                string.Join(", ", products.Value.Products.Select(product => product.Id)));
        }
        else
        {
            logger.LogError(products.Exception, "Could not list Gomag products. Status {statusCode}: {errorMessage}",
                products.StatusCode, products.ErrorMessage);
        }

        if (myTimer.ScheduleStatus is not null)
        {
            logger.LogInformation("Next timer schedule at: {nextSchedule}", myTimer.ScheduleStatus.Next);
            
        }
    }
}

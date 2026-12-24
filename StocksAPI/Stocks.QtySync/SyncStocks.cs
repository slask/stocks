using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Stocks.Data;

namespace Stocks.QtySync;

public class SyncStocks(ILogger<SyncStocks> logger, StocksDbContext db, GomagApiClient apiClient)
{
    [Function("SyncStocks")]
    public async Task Run([TimerTrigger("0 */1 * * * *")] TimerInfo myTimer, CancellationToken cancellationToken)
    {
        logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        var productCount = await db.Products.CountAsync(cancellationToken);
        logger.LogInformation("Products in database: {productCount}", productCount);

        var (statusCode, body) = await apiClient.GetHelloWorldAsync(cancellationToken);
        logger.LogInformation("API responded {statusCode} with {length} characters: {body}",
            statusCode, body.Length, body[..Math.Min(body.Length, 500)]);

        if (myTimer.ScheduleStatus is not null)
        {
            logger.LogInformation("Next timer schedule at: {nextSchedule}", myTimer.ScheduleStatus.Next);
            
        }
    }
}

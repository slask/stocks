using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Stocks.Data;

namespace Stocks.QtySync;

public class SyncStocks(ILogger<SyncStocks> logger, StocksDbContext db)
{
    [Function("SyncStocks")]
    public async Task Run([TimerTrigger("0 */1 * * * *")] TimerInfo myTimer)
    {
        logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        var productCount = await db.Products.CountAsync();
        logger.LogInformation("Products in database: {productCount}", productCount);

        if (myTimer.ScheduleStatus is not null)
        {
            logger.LogInformation("Next timer schedule at: {nextSchedule}", myTimer.ScheduleStatus.Next);
            
        }
    }
}

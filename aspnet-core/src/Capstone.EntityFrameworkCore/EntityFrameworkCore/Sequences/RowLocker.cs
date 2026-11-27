using Abp.Dependency;
using Abp.EntityFrameworkCore;
using Capstone.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;

namespace Capstone.EntityFrameworkCore.Sequences;

public class RowLocker : IRowLocker, ITransientDependency
{
    private readonly IDbContextProvider<CapstoneDbContext> _dbContextProvider;

    public RowLocker(IDbContextProvider<CapstoneDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task LockAsync(RowLockTarget target, Guid id)
    {
        var context = await _dbContextProvider.GetDbContextAsync();
        if (!context.Database.IsSqlServer())
        {
            return;
        }

        var table = target switch
        {
            RowLockTarget.FryDelivery => "FpmsFryDeliveries",
            RowLockTarget.HarvestGradeLine => "FpmsHarvestGradeLines",
            RowLockTarget.Harvest => "FpmsHarvests",
            RowLockTarget.Pond => "FpmsPonds",
            RowLockTarget.Batch => "FpmsPondBatches",
            RowLockTarget.Cycle => "FpmsProductionCycles",
            RowLockTarget.InventoryLot => "FpmsInventoryLots",
            _ => throw new ArgumentOutOfRangeException(nameof(target)),
        };

        await context.Database.ExecuteSqlRawAsync($"SELECT Id FROM [{table}] WITH (UPDLOCK, ROWLOCK) WHERE Id = @id", new SqlParameter("@id", id));
    }

    public async Task LockRequestAsync(string kind, Guid clientRequestId)
    {
        var context = await _dbContextProvider.GetDbContextAsync();
        if (!context.Database.IsSqlServer() || context.Database.CurrentTransaction == null || clientRequestId == Guid.Empty)
        {
            return;
        }

        await context.Database.ExecuteSqlRawAsync(
            "EXEC sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000",
            new SqlParameter("@resource", $"fpms-request:{kind}:{clientRequestId:N}"));
    }
}

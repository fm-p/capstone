using System;
using System.Threading.Tasks;

namespace Capstone.Domain;

public enum RowLockTarget { FryDelivery = 1, HarvestGradeLine = 2, Harvest = 3, Pond = 4, Batch = 5, Cycle = 6, InventoryLot = 7 }

public interface IRowLocker
{
    Task LockAsync(RowLockTarget target, Guid id);

    Task LockRequestAsync(string kind, Guid clientRequestId);
}

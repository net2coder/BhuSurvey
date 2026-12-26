using Microsoft.EntityFrameworkCore;

namespace BhuSurvey.Server;

public sealed class PurchaseGate { public SemaphoreSlim Mutex {get;}=new(1,1); }
public sealed class PurchaseService(StoreDb db,IPayments payments,PurchaseGate gate)
{
    public async Task<Purchase> Refresh(string id,string? user,CancellationToken token)
    {
        await gate.Mutex.WaitAsync(token);
        try {
            var order=await db.Purchases.SingleOrDefaultAsync(o=>o.Id==id&&(user==null||o.UserId==user),token)??throw new KeyNotFoundException();
            if(order.AmountPaise==0||order.ProviderId==null) return order;
            var state=await payments.Fetch(order.ProviderId,token);
            if(state.Reference!=order.Id||state.Amount!=order.AmountPaise||state.Currency!=order.Currency) throw new InvalidOperationException("Payment details do not match this order.");
            string status=state.Status switch {"paid"=>"Paid","refunded"=>"Refunded","cancelled"=>"Cancelled","expired"=>"Expired",_=>"Pending"};
            if(status==order.Status) return order;
            // A refunded order must never be re-granted by an old delivery.
            if(order.Status=="Refunded") return order;
            order.Status=status;
            if(status=="Paid"&&order.PaidAt==null) {
                order.PaidAt=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                order.ExpiresAt=order.PlanDays is {} days?order.PaidAt+days*86400L:null;
            }
            string eventId=order.Id+":"+status;
            if(!await db.Notices.AnyAsync(n=>n.UserId==order.UserId&&n.EventId==eventId,token)) db.Notices.Add(new Notice {UserId=order.UserId,EventId=eventId,Title=status=="Paid"?"Resource unlocked":"Order updated",Message=$"{order.Title}: {status}."});
            await db.SaveChangesAsync(token); return order;
        } finally { gate.Mutex.Release(); }
    }
}

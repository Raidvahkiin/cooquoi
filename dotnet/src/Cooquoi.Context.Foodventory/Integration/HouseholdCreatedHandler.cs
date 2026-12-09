using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.Pantries;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Household.PublicApi.Events;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Cooquoi.Context.Foodventory.Integration;

/// <summary>Gives a new household its default Pantry aggregates, once (a second delivery finds them and does nothing).</summary>
public static class HouseholdCreatedHandler
{
    /// <summary>
    /// Sign-in invokes this inline while the outbox copy may run at once: the loser of that race (duplicate
    /// name or deadlock on the unique index) retries and finds the pantries.
    /// </summary>
    public static void Configure(HandlerChain chain) =>
        chain.OnAnyException().RetryWithCooldown(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(200));

    public static async Task Handle(HouseholdCreatedEvent created, FoodventoryDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Pantries.AnyAsync(pantry => pantry.HouseholdId == created.HouseholdId, cancellationToken))
        {
            return;
        }

        db.Pantries.AddRange(DefaultPantries.For(created.HouseholdId, Locale.FromTagOrDefault(created.Locale), PantryId.New).Select(PantryAggregate.Create));
    }
}

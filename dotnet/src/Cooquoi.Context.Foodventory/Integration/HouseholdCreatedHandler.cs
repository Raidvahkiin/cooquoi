using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.Pantries;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Household.PublicApi.Events;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Foodventory.Integration;

/// <summary>Gives a new household its default Pantry aggregates, once (a second delivery finds them and does nothing).</summary>
public static class HouseholdCreatedHandler
{
    /// <summary>
    /// Household sign-in (<c>UserSignIn.CreateOnceAsync</c>) invokes this inline while the outbox copy may run at once.
    /// A transaction-scoped advisory lock per household serializes them: the second waits, then finds the pantries.
    /// </summary>
    public static async Task Handle(HouseholdCreatedEvent created, FoodventoryDbContext db, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var lockKey = $"foodventory.defaultPantries:{created.HouseholdId}";
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", cancellationToken);
        if (await db.Pantries.AnyAsync(pantry => pantry.HouseholdId == created.HouseholdId, cancellationToken))
        {
            return;
        }

        db.Pantries.AddRange(DefaultPantries.For(created.HouseholdId, Locale.FromTagOrDefault(created.Locale), PantryId.New).Select(PantryAggregate.Create));
        // Saved and committed here, under the lock; the transactional middleware then has nothing left to save.
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

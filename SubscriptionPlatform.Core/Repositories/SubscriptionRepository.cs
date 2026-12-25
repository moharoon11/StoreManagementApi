using Dapper;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using SubscriptionPlatform.Api.Data;
using SubscriptionPlatform.Api.Models;

namespace SubscriptionPlatform.Api.Repositories;

public sealed class SubscriptionRepository(ConnectionFactory connections)
{
    public sealed record OrderData(
        Guid SubscriptionId,
        Guid PaymentId,
        string Status,
        long Amount,
        string Currency,
        string? RazorpayOrderId = null);

    public async Task<OrderData?> CreateAsync(Guid appId, CreateSubscriptionRequest request)
    {
        await using var db = connections.Create();
        await db.OpenAsync();
        await using var transaction = await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var customer = await db.ExecuteScalarAsync<Guid?>(
            "SELECT id FROM customers WHERE id=@CustomerId AND application_id=@appId FOR UPDATE",
            new { request.CustomerId, appId }, transaction);
        var plan = await db.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT currency,trial_days,pricing_json FROM plans WHERE id=@PlanId AND application_id=@appId AND active=1",
            new { request.PlanId, appId }, transaction);

        if (customer is null || plan is null)
        {
            return null;
        }

        var scopedKey = Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes($"{appId:N}:{request.IdempotencyKey}")));
        var prior = await db.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT p.id,p.subscription_id,p.status,p.amount_minor,p.currency,p.razorpay_order_id FROM payments p JOIN subscriptions s ON s.id=p.subscription_id WHERE p.idempotency_key=@key AND s.application_id=@appId",
            new { key = scopedKey, appId }, transaction);

        if (prior is not null)
        {
            return new(
                (Guid)prior.subscription_id,
                (Guid)prior.id,
                (string)prior.status,
                (long)prior.amount_minor,
                (string)prior.currency,
                (string?)prior.razorpay_order_id);
        }

        var existingSubscriptions = (await db.QueryAsync<dynamic>(
            "SELECT s.id,s.status,s.ends_utc,s.grace_ends_utc,p.id payment_id,p.status payment_status,CASE WHEN (s.status IN ('active','trialing') AND s.ends_utc>UTC_TIMESTAMP(6)) OR (s.status='grace' AND s.grace_ends_utc>UTC_TIMESTAMP(6)) THEN 1 ELSE 0 END has_access FROM subscriptions s LEFT JOIN payments p ON p.subscription_id=s.id WHERE s.customer_id=@customerId AND s.status NOT IN ('expired','cancelled') ORDER BY s.created_utc DESC FOR UPDATE",
            new { customerId = request.CustomerId }, transaction)).ToList();

        if (existingSubscriptions.Any(row => (int)row.has_access == 1))
        {
            throw new InvalidOperationException("Customer already has a current subscription.");
        }

        foreach (var existing in existingSubscriptions)
        {
            var oldStatus = (string)existing.status;
            var reason = oldStatus == "pending_payment"
                ? "checkout_replaced_by_new_purchase"
                : "subscription_expired_on_purchase_attempt";

            var updated = await db.ExecuteAsync(
                "UPDATE subscriptions SET status='expired',version=version+1 WHERE id=@id AND status=@oldStatus",
                new { id = (Guid)existing.id, oldStatus }, transaction);

            if (updated == 0)
            {
                continue;
            }

            if (oldStatus == "pending_payment" && existing.payment_id is not null)
            {
                await db.ExecuteAsync(
                    "UPDATE payments SET status='order_expired' WHERE id=@paymentId AND status IN ('order_pending','order_failed')",
                    new { paymentId = (Guid)existing.payment_id }, transaction);
            }

            await db.ExecuteAsync(
                "INSERT INTO subscription_audits(subscription_id,from_status,to_status,reason,at_utc) VALUES(@id,@oldStatus,'expired',@reason,UTC_TIMESTAMP(6))",
                new { id = (Guid)existing.id, oldStatus, reason }, transaction);
        }

        var priorSubscriptions = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM subscriptions WHERE customer_id=@customerId",
            new { customerId = request.CustomerId }, transaction);
        var trialDays = (int)plan.trial_days;

        if (request.StartTrial && (trialDays == 0 || priorSubscriptions > 0))
        {
            throw new InvalidOperationException("Trial is not eligible.");
        }

        var subscriptionId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        var amount = request.StartTrial
            ? 0L
            : GetConfiguredPrice((string)plan.pricing_json, request.BillingPeriod);

        if (!request.StartTrial && amount <= 0)
        {
            throw new InvalidOperationException("This paid term has no configured price.");
        }

        var currency = (string)plan.currency;
        var now = DateTime.UtcNow;
        var status = request.StartTrial ? "trialing" : "pending_payment";
        var ends = request.StartTrial ? now.AddDays(trialDays) : now;

        await db.ExecuteAsync(
            "INSERT INTO subscriptions(id,application_id,customer_id,plan_id,status,billing_period,starts_utc,ends_utc,version,created_utc) VALUES(@subscriptionId,@appId,@CustomerId,@PlanId,@status,@BillingPeriod,@now,@ends,0,@now)",
            new { subscriptionId, appId, request.CustomerId, request.PlanId, status, request.BillingPeriod, now, ends }, transaction);

        if (request.StartTrial)
        {
            await db.ExecuteAsync(
                "INSERT INTO subscription_audits(subscription_id,from_status,to_status,reason,at_utc) VALUES(@subscriptionId,'new','trialing','eligible_trial_started',@now)",
                new { subscriptionId, now }, transaction);
            await transaction.CommitAsync();
            return new(subscriptionId, Guid.Empty, status, 0, currency);
        }

        await db.ExecuteAsync(
            "INSERT INTO payments(id,subscription_id,idempotency_key,amount_minor,currency,status,created_utc) VALUES(@paymentId,@subscriptionId,@key,@amount,@currency,'order_pending',@now)",
            new { paymentId, subscriptionId, key = scopedKey, amount, currency, now }, transaction);
        await transaction.CommitAsync();

        // The payment row is ready for Razorpay order creation. The payment status
        // is intentionally returned here, not the subscription status.
        return new(subscriptionId, paymentId, "order_pending", amount, currency);
    }

    private static long GetConfiguredPrice(string pricingJson, string billingPeriod)
    {
        using var document = JsonDocument.Parse(pricingJson);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("The configured plan pricing must be a JSON array.");
        }

        foreach (var option in document.RootElement.EnumerateArray())
        {
            if (option.ValueKind != JsonValueKind.Object ||
                !TryGetProperty(option, "code", out var code) ||
                !string.Equals(code.GetString(), billingPeriod, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (TryGetProperty(option, "active", out var active) &&
                active.ValueKind == JsonValueKind.False)
            {
                break;
            }

            if (TryGetProperty(option, "amountMinor", out var amount) && amount.TryGetInt64(out var minor) && minor > 0)
            {
                return minor;
            }

            throw new InvalidOperationException($"The configured price for '{billingPeriod}' is invalid.");
        }

        throw new InvalidOperationException($"No active price is configured for '{billingPeriod}'.");
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.TryGetProperty(name, out value)) return true;

        var snakeCaseName = string.Concat(name.Select((character, index) =>
            char.IsUpper(character) ? "_" + char.ToLowerInvariant(character) : character.ToString()));
        return element.TryGetProperty(snakeCaseName, out value);
    }
    public async Task SetOrderAsync(Guid paymentId, string orderId)
    {
        await using var db = connections.Create();
        await db.ExecuteAsync(
            "UPDATE payments SET razorpay_order_id=@orderId WHERE id=@paymentId",
            new { paymentId, orderId });
    }

    public async Task MarkOrderFailedAsync(Guid paymentId)
    {
        await using var db = connections.Create();
        await db.ExecuteAsync(
            "UPDATE payments SET status='order_failed' WHERE id=@paymentId AND status='order_pending'",
            new { paymentId });
    }

    public async Task<object?> GetAsync(Guid id, Guid appId)
    {
        await using var db = connections.Create();
        return await db.QuerySingleOrDefaultAsync(
            "SELECT s.*,p.name plan_name FROM subscriptions s JOIN plans p ON p.id=s.plan_id WHERE s.id=@id AND s.application_id=@appId",
            new { id, appId });
    }

    public async Task<object?> GetByExternalCustomerAsync(Guid appId, string externalId)
    {
        await using var db = connections.Create();
        await db.OpenAsync();
        var row = await db.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT s.id subscription_id,s.status,s.billing_period,s.starts_utc,s.ends_utc,s.grace_ends_utc,s.cancel_at_period_end,CASE WHEN s.status IN ('active','trialing') AND s.ends_utc>UTC_TIMESTAMP(6) THEN 1 WHEN s.status='grace' AND s.grace_ends_utc>UTC_TIMESTAMP(6) THEN 1 ELSE 0 END has_access,CASE WHEN (s.status IN ('active','trialing') AND s.ends_utc<=UTC_TIMESTAMP(6)) OR (s.status='grace' AND s.grace_ends_utc<=UTC_TIMESTAMP(6)) THEN 1 ELSE 0 END should_expire FROM subscriptions s JOIN customers c ON c.id=s.customer_id WHERE s.application_id=@appId AND c.external_id=@externalId ORDER BY s.created_utc DESC LIMIT 1",
            new { appId, externalId });

        if (row is null)
        {
            return null;
        }

        var status = (string)row.status;
        if ((int)row.should_expire == 1)
        {
            await using var transaction = await db.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
            var updated = await db.ExecuteAsync(
                "UPDATE subscriptions SET status='expired',version=version+1 WHERE id=@id AND ((status IN ('active','trialing') AND ends_utc<=UTC_TIMESTAMP(6)) OR (status='grace' AND grace_ends_utc<=UTC_TIMESTAMP(6)))",
                new { id = (Guid)row.subscription_id }, transaction);
            if (updated > 0)
            {
                await db.ExecuteAsync(
                    "INSERT INTO subscription_audits(subscription_id,from_status,to_status,reason,at_utc) VALUES(@id,@status,'expired','subscription_expired_on_access_check',UTC_TIMESTAMP(6))",
                    new { id = (Guid)row.subscription_id, status }, transaction);
            }
            await transaction.CommitAsync();
            status = "expired";
        }

        return new
        {
            subscription_id = (Guid)row.subscription_id,
            status,
            billing_period = (string)row.billing_period,
            starts_utc = (DateTime)row.starts_utc,
            ends_utc = (DateTime)row.ends_utc,
            grace_ends_utc = (DateTime?)row.grace_ends_utc,
            cancel_at_period_end = (bool)row.cancel_at_period_end,
            has_access = (int)row.has_access == 1 ? 1 : 0
        };
    }

    public async Task<bool> CancelAsync(Guid id, Guid appId)
    {
        await using var db = connections.Create();
        return await db.ExecuteAsync(
            "UPDATE subscriptions SET cancel_at_period_end=1,version=version+1 WHERE id=@id AND application_id=@appId AND status IN ('active','trialing')",
            new { id, appId }) > 0;
    }

    public async Task<bool> ChangePlanAsync(Guid id, Guid appId, Guid planId)
    {
        await using var db = connections.Create();
        return await db.ExecuteAsync(
            "UPDATE subscriptions s JOIN plans p ON p.id=@planId AND p.application_id=@appId AND p.active=1 SET s.plan_id=p.id,s.version=s.version+1 WHERE s.id=@id AND s.application_id=@appId AND s.status IN ('active','trialing')",
            new { id, planId, appId }) > 0;
    }
}

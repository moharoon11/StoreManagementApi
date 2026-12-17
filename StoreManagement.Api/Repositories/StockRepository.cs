using Dapper;
using StoreManagement.Api.Data;
using StoreManagement.Api.Models;
using StoreManagement.Api.Helpers;

namespace StoreManagement.Api.Repositories
{
    public class StockRepository : IStockRepository
    {
        private readonly IDbConnectionFactory _dbConnectionFactory;

        public StockRepository(IDbConnectionFactory dbConnectionFactory)
        {
            _dbConnectionFactory = dbConnectionFactory;
        }

        public async Task<IEnumerable<StockMovement>> GetMovementsByUserIdAsync(int userId, int? productId = null, int limit = 50)
        {
            using var connection = await _dbConnectionFactory.CreateConnectionAsync();

            var whereClause = "sm.UserId = @UserId";
            if (productId.HasValue)
            {
                whereClause += " AND sm.ProductId = @ProductId";
            }

            var sql = $@"
                SELECT 
                    sm.Id, sm.UserId, sm.ProductId, p.Name AS ProductName,
                    sm.PreviousQuantity, sm.QuantityChanged, sm.NewQuantity, p.Unit, sm.Reason, sm.CreatedAt
                FROM StockMovements sm
                INNER JOIN Products p ON sm.ProductId = p.Id
                WHERE {whereClause}
                ORDER BY sm.CreatedAt DESC
                LIMIT @Limit;";

            return await connection.QueryAsync<StockMovement>(sql, new { UserId = userId, ProductId = productId, Limit = limit });
        }

        public async Task<bool> AdjustStockAsync(int userId, int productId, decimal quantityChanged, string reason)
        {
            using var connection = await _dbConnectionFactory.CreateConnectionAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // Lock product
                const string getProductSql = "SELECT * FROM Products WHERE Id = @Id AND UserId = @UserId FOR UPDATE;";
                var product = await connection.QuerySingleOrDefaultAsync<Product>(getProductSql, new { Id = productId, UserId = userId }, transaction);

                if (product == null)
                {
                    throw new KeyNotFoundException("Product not found.");
                }

                decimal previousQty = product.StockQuantity;
                decimal newQty = previousQty + quantityChanged;

                if (newQty < 0)
                {
                    throw new InvalidOperationException($"Stock cannot be negative. Current: {previousQty}, Adjust: {quantityChanged}.");
                }

                // Update Product
                const string updateStockSql = "UPDATE Products SET StockQuantity = @NewQty, UpdatedAt = @nowIst WHERE Id = @Id AND UserId = @UserId;";
                var nowIst = IndiaTime.Now;
                await connection.ExecuteAsync(updateStockSql, new { NewQty = newQty, Id = productId, UserId = userId, nowIst }, transaction);

                // Insert Stock Movement
                const string insertMovementSql = @"
                    INSERT INTO StockMovements (UserId, ProductId, PreviousQuantity, QuantityChanged, NewQuantity, Reason, CreatedAt)
                    VALUES (@UserId, @ProductId, @PreviousQuantity, @QuantityChanged, @NewQuantity, @Reason, @nowIst);";

                await connection.ExecuteAsync(insertMovementSql, new
                {
                    UserId = userId,
                    ProductId = productId,
                    PreviousQuantity = previousQty,
                    QuantityChanged = quantityChanged,
                    NewQuantity = newQty,
                    Reason = reason,
                    nowIst
                }, transaction);

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}

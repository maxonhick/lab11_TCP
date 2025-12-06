using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MyLogger;
using Lab11_TCP.Server.Models;

namespace Lab11_TCP.Server.Services
{
    /// <summary>
    /// Service for accessing stock data from database
    /// </summary>
    public class StockDataService
    {
        /// <summary>
        /// Database context
        /// </summary>
        private readonly StockContext _context;

        /// <summary>
        /// Logger instance
        /// </summary>
        private readonly Logger _logger;

        /// <summary>
        /// Initializes a new instance of StockDataService
        /// </summary>
        /// <param name="logger">Logger for event recording</param>
        public StockDataService(Logger logger)
        {
            _logger = logger;
            _context = new StockContext();
        }

        /// <summary>
        /// Gets latest price for specified ticker
        /// </summary>
        /// <param name="ticker">Stock ticker symbol</param>
        /// <returns>Latest price or null if not found</returns>
        public async Task<decimal?> GetLatestPriceAsync(string ticker)
        {
            try
            {
                _logger.Debug($"Getting latest price for ticker: {ticker}");

                var latestPrice = await _context.StockPrices
                    .Include(sp => sp.Company)
                    .Where(sp => sp.Company.Ticker == ticker.ToUpper())
                    .OrderByDescending(sp => sp.Date)
                    .FirstOrDefaultAsync();

                if (latestPrice != null)
                {
                    _logger.Info($"Found latest price for {ticker}: {latestPrice.ClosePrice:F2}");
                    return latestPrice.ClosePrice;
                }
                else
                {
                    _logger.Warning($"No price data found for ticker: {ticker}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error getting latest price for {ticker}");
                return null;
            }
        }

        /// <summary>
        /// Gets all available tickers
        /// </summary>
        /// <returns>List of ticker symbols</returns>
        public async Task<List<string>> GetAllTickersAsync()
        {
            try
            {
                _logger.Debug("Getting all tickers from database");

                var tickers = await _context.Companies
                    .Select(c => c.Ticker)
                    .OrderBy(t => t)
                    .ToListAsync();

                _logger.Info($"Found {tickers.Count} tickers in database");
                return tickers;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error getting all tickers");
                return new List<string>();
            }
        }
    }

    /// <summary>
    /// Database context for stock data (из Lab 10)
    /// </summary>
    public class StockContext : DbContext
    {
        public DbSet<Company> Companies { get; set; }
        public DbSet<StockPrice> StockPrices { get; set; }
        public DbSet<TodaysCondition> TodaysConditions { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=stocks.db");
        }
    }
}
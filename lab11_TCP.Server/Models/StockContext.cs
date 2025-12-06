using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;

namespace Lab11_TCP.Server.Models
{
    /// <summary>
    /// Database context for stock data management
    /// </summary>
    public class StockContext : DbContext
    {
        /// <summary>
        /// Companies table
        /// </summary>
        public DbSet<Company> Companies { get; set; }

        /// <summary>
        /// Stock prices table
        /// </summary>
        public DbSet<StockPrice> StockPrices { get; set; }

        /// <summary>
        /// Today's conditions table
        /// </summary>
        public DbSet<TodaysCondition> TodaysConditions { get; set; }

        /// <summary>
        /// Configures database connection
        /// </summary>
        /// <param name="optionsBuilder">DbContext options builder</param>
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=stocks.db");
        }

        /// <summary>
        /// Configures model relationships and constraints
        /// </summary>
        /// <param name="modelBuilder">Model builder instance</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Company>()
                .HasKey(c => c.CompanyID);

            modelBuilder.Entity<StockPrice>()
                .HasKey(sp => sp.StockPriceID);

            modelBuilder.Entity<TodaysCondition>()
                .HasKey(tc => tc.TodaysConditionID);

            modelBuilder.Entity<StockPrice>()
                .HasOne(sp => sp.Company)
                .WithMany(c => c.StockPrices)
                .HasForeignKey(sp => sp.CompanyID);

            modelBuilder.Entity<TodaysCondition>()
                .HasOne(tc => tc.Company)
                .WithMany()
                .HasForeignKey(tc => tc.CompanyID);
        }
    }

    /// <summary>
    /// Represents a company (stock issuer)
    /// </summary>
    public class Company
    {
        /// <summary>
        /// Primary key for company
        /// </summary>
        public int CompanyID { get; set; }

        /// <summary>
        /// Stock ticker symbol
        /// </summary>
        public string Ticker { get; set; } = string.Empty;

        /// <summary>
        /// Company name
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Sector classification
        /// </summary>
        public string? Sector { get; set; }

        /// <summary>
        /// Industry classification
        /// </summary>
        public string? Industry { get; set; }
        
        /// <summary>
        /// Navigation property for stock prices
        /// </summary>
        public virtual ICollection<StockPrice> StockPrices { get; set; } = new List<StockPrice>();

        /// <summary>
        /// Navigation property for today's condition
        /// </summary>
        public virtual TodaysCondition? TodaysCondition { get; set; }
    }

    /// <summary>
    /// Represents stock price data for a specific date
    /// </summary>
    public class StockPrice
    {
        /// <summary>
        /// Primary key for stock price
        /// </summary>
        public int StockPriceID { get; set; }

        /// <summary>
        /// Foreign key to Company
        /// </summary>
        public int CompanyID { get; set; }

        /// <summary>
        /// Date of the price data
        /// </summary>
        public DateTime Date { get; set; }

        /// <summary>
        /// Opening price
        /// </summary>
        public decimal OpenPrice { get; set; }

        /// <summary>
        /// Closing price
        /// </summary>
        public decimal ClosePrice { get; set; }

        /// <summary>
        /// Highest price during the day
        /// </summary>
        public decimal HighPrice { get; set; }

        /// <summary>
        /// Lowest price during the day
        /// </summary>
        public decimal LowPrice { get; set; }

        /// <summary>
        /// Trading volume
        /// </summary>
        public long Volume { get; set; }
        
        /// <summary>
        /// Navigation property to Company
        /// </summary>
        public virtual Company Company { get; set; } = null!;
    }

    /// <summary>
    /// Represents today's condition analysis for a stock
    /// </summary>
    public class TodaysCondition
    {
        /// <summary>
        /// Primary key for today's condition
        /// </summary>
        public int TodaysConditionID { get; set; }

        /// <summary>
        /// Foreign key to Company
        /// </summary>
        public int CompanyID { get; set; }

        /// <summary>
        /// Date of analysis
        /// </summary>
        public DateTime AnalysisDate { get; set; }

        /// <summary>
        /// Previous day's closing price
        /// </summary>
        public decimal PreviousClosePrice { get; set; }

        /// <summary>
        /// Current day's closing price
        /// </summary>
        public decimal CurrentClosePrice { get; set; }

        /// <summary>
        /// Absolute price change
        /// </summary>
        public decimal PriceChange { get; set; }

        /// <summary>
        /// Percentage price change
        /// </summary>
        public decimal PriceChangePercent { get; set; }

        /// <summary>
        /// Condition description (UP or DOWN)
        /// </summary>
        public string Condition { get; set; } = string.Empty;
        
        /// <summary>
        /// Navigation property to Company
        /// </summary>
        public virtual Company Company { get; set; } = null!;
    }
}
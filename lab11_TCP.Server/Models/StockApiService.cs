using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using MyLogger;

namespace Lab11_TCP.Server.Models
{
    /// <summary>
    /// Service for retrieving stock data from MarketData API
    /// </summary>
    public class StockApiService
    {
        /// <summary>
        /// HttpClient for API requests
        /// </summary>
        private readonly HttpClient _httpClient;

        /// <summary>
        /// Logger for event recording
        /// </summary>
        private readonly Logger _logger;

        /// <summary>
        /// API key for MarketData access
        /// </summary>
        private readonly string _apiKey;

        /// <summary>
        /// Initializes a new instance of StockApiService
        /// </summary>
        /// <param name="apiKey">API key for MarketData access</param>
        /// <param name="logger">Logger for event recording</param>
        public StockApiService(string apiKey, Logger logger)
        {
            _httpClient = new HttpClient();
            _apiKey = apiKey;
            _logger = logger;
        }

        /// <summary>
        /// Retrieves historical stock data for specified ticker
        /// </summary>
        /// <param name="ticker">Stock ticker symbol</param>
        /// <param name="days">Number of days of historical data to retrieve</param>
        /// <returns>List of StockPriceData objects or empty list if error occurs</returns>
        public async Task<List<StockPriceData>> GetHistoricalDataAsync(string ticker, int days = 30)
        {
            try
            {
                string fromDate = DateTime.Now.AddDays(-days).ToString("yyyy-MM-dd");
                string toDate = DateTime.Now.ToString("yyyy-MM-dd");

                string url = $"https://api.marketdata.app/v1/stocks/candles/D/{ticker}?from={fromDate}&to={toDate}&token={_apiKey}";

                _logger.Info($"Requesting stock data for {ticker} from {fromDate} to {toDate}");

                HttpResponseMessage response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    var result = ParseStockData(json, ticker);
                    
                    _logger.Info($"Successfully retrieved {result.Count} data points for {ticker}");
                    return result;
                }
                else
                {
                    _logger.Warning($"API returned error for {ticker}: {response.StatusCode}");
                    return new List<StockPriceData>();
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error retrieving stock data for {ticker}");
                return new List<StockPriceData>();
            }
        }

        /// <summary>
        /// Parses JSON response from MarketData API
        /// </summary>
        /// <param name="json">JSON string from API</param>
        /// <param name="ticker">Stock ticker symbol</param>
        /// <returns>List of parsed StockPriceData objects</returns>
        private List<StockPriceData> ParseStockData(string json, string ticker)
        {
            var stockDataList = new List<StockPriceData>();

            try
            {
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                if (root.TryGetProperty("c", out JsonElement closePrices) &&
                    root.TryGetProperty("o", out JsonElement openPrices) &&
                    root.TryGetProperty("h", out JsonElement highPrices) &&
                    root.TryGetProperty("l", out JsonElement lowPrices) &&
                    root.TryGetProperty("v", out JsonElement volumes) &&
                    root.TryGetProperty("t", out JsonElement timestamps) &&
                    closePrices.GetArrayLength() > 0)
                {
                    int dataPoints = closePrices.GetArrayLength();
                    _logger.Debug($"Parsing {dataPoints} data points for {ticker}");

                    for (int i = 0; i < dataPoints; i++)
                    {
                        long timestamp = timestamps[i].GetInt64();
                        DateTime date = DateTimeOffset.FromUnixTimeSeconds(timestamp).DateTime;

                        stockDataList.Add(new StockPriceData
                        {
                            Ticker = ticker,
                            Date = date,
                            Open = openPrices[i].GetDecimal(),
                            High = highPrices[i].GetDecimal(),
                            Low = lowPrices[i].GetDecimal(),
                            Close = closePrices[i].GetDecimal(),
                            Volume = volumes[i].GetInt64()
                        });
                    }

                    _logger.Debug($"Successfully parsed {stockDataList.Count} records for {ticker}");
                }
                else
                {
                    _logger.Warning($"No valid data found in API response for {ticker}");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error parsing stock data for {ticker}");
            }

            return stockDataList;
        }
    }

    /// <summary>
    /// Represents stock price data structure
    /// </summary>
    public class StockPriceData
    {
        /// <summary>
        /// Stock ticker symbol
        /// </summary>
        public string Ticker { get; set; } = string.Empty;

        /// <summary>
        /// Date of the price data
        /// </summary>
        public DateTime Date { get; set; }

        /// <summary>
        /// Opening price
        /// </summary>
        public decimal Open { get; set; }

        /// <summary>
        /// Highest price during the day
        /// </summary>
        public decimal High { get; set; }

        /// <summary>
        /// Lowest price during the day
        /// </summary>
        public decimal Low { get; set; }

        /// <summary>
        /// Closing price
        /// </summary>
        public decimal Close { get; set; }

        /// <summary>
        /// Trading volume
        /// </summary>
        public long Volume { get; set; }
    }
}
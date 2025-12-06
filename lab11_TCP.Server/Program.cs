using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using MyLogger;
using Lab11_TCP.Server.Services;

namespace Lab11_TCP.Server
{
    /// <summary>
    /// TCP Server for stock price data retrieval
    /// </summary>
    class Program
    {
        /// <summary>
        /// Server port
        /// </summary>
        private const int PORT = 8888;

        /// <summary>
        /// Server IP address
        /// </summary>
        private const string IP_ADDRESS = "127.0.0.1";

        /// <summary>
        /// Logger instance
        /// </summary>
        private static Logger _logger;

        /// <summary>
        /// Stock data service
        /// </summary>
        private static StockDataService _stockService;

        /// <summary>
        /// Server cancellation token source
        /// </summary>
        private static CancellationTokenSource _serverCts;

        /// <summary>
        /// Server listener instance
        /// </summary>
        private static TcpListener _server;

        /// <summary>
        /// Main entry point
        /// </summary>
        static async Task Main(string[] args)
        {
            _logger = new Logger(new LoggerConfig
            {
                WriteToConsole = false,
                WriteToFile = true,
                LogFilePath = $"tcp_server_{DateTime.Now:yyyy-MM-dd_HH.mm.ss}.log",
                MinLogLevel = LogLevel.INFO
            });

            _logger.Info("   Laboratory work №11: TCP Server ===");
            _logger.Info($"Starting TCP server on {IP_ADDRESS}:{PORT}");

            _stockService = new StockDataService(_logger);
            _serverCts = new CancellationTokenSource();

            Console.CancelKeyPress += OnCancelKeyPress;

            try
            {
                await StartServerAsync();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Critical error of serving");
            }
            finally
            {
                _logger.Info("Server is stoped");
            }
        }

        /// <summary>
        /// Starts TCP server
        /// </summary>
        private static async Task StartServerAsync()
        {
            try
            {
                IPAddress localAddr = IPAddress.Parse(IP_ADDRESS);
                _server = new TcpListener(localAddr, PORT);
                _server.Start();

                _logger.Info($"Server is starting and waiting connection on port {PORT}");
                Console.WriteLine($"Server is starting. Waiting connection on port {PORT}...");
                Console.WriteLine("Commands to control server:");
                Console.WriteLine("  stop    - Stop server");
                Console.WriteLine("  status  - Show server status");
                Console.WriteLine("  help    - Show control commands");
                Console.WriteLine("  Ctrl+C  - Emergency stop");

                _ = Task.Run(() => HandleConsoleCommandsAsync(), _serverCts.Token);

                while (!_serverCts.Token.IsCancellationRequested)
                {
                    try
                    {
                        var acceptTask = _server.AcceptTcpClientAsync();
                        var completedTask = await Task.WhenAny(acceptTask, Task.Delay(-1, _serverCts.Token));

                        if (completedTask == acceptTask && !_serverCts.Token.IsCancellationRequested)
                        {
                            TcpClient client = await acceptTask;

                            _logger.Info($"Client is connected: {((IPEndPoint)client.Client.RemoteEndPoint!).Address}");
                            Console.WriteLine("New client is connected");

                            _ = Task.Run(() => HandleClientAsync(client, _serverCts.Token), _serverCts.Token);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    } catch (Exception ex)
                    {
                        if (!_serverCts.Token.IsCancellationRequested)
                        {
                            _logger.Error(ex, "Error while waiting connection");
                            Console.WriteLine($"Error: {ex.Message}");
                        }
                    }
                }
            }
            catch (SocketException ex)
            {
                _logger.Error(ex, "Socet error");
                Console.WriteLine($"Socer error: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Server error");
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                _server?.Stop();
            }
        }

        /// <summary>
        /// Handles console commands for server management
        /// </summary>
        private static async Task HandleConsoleCommandsAsync()
        {
            while (!_serverCts.Token.IsCancellationRequested)
            {
                try
                {
                    string? input = await Task.Run(() => Console.ReadLine(), _serverCts.Token);
                    
                    if (string.IsNullOrWhiteSpace(input))
                        continue;

                    string command = input.Trim().ToLower();

                    switch (command)
                    {
                        case "stop":
                            _logger.Info("Recive command to stop server");
                            Console.WriteLine("Stoping server...");
                            _serverCts.Cancel();
                            break;

                        case "status":
                            ShowServerStatus();
                            break;

                        case "help":
                            ShowHelp();
                            break;

                        case "clear":
                            Console.Clear();
                            Console.WriteLine($"Server is started. Waiting connection on port {PORT}...");
                            break;

                        case "log":
                            Console.WriteLine($"Log file: {_logger.GetLogFilePath()}");
                            break;

                        default:
                            Console.WriteLine($"Unknown command: {command}");
                            Console.WriteLine("Available commands: stop, status, help, clear, log");
                            break;
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (!_serverCts.Token.IsCancellationRequested)
                    {
                        Console.WriteLine($"Error while handling command: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Handles client connection
        /// </summary>
        /// <param name="client">TCP client</param>
        /// <param name="cancellationToken">Cancellation token</param>
        private static async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
        {
            NetworkStream? stream = null;
            string clientId = $"{((IPEndPoint)client.Client.RemoteEndPoint!).Address}";

            try
            {
                stream = client.GetStream();
                byte[] buffer = new byte[4096];
                StringBuilder messageBuilder = new StringBuilder();

                _logger.Info($"Start working with client {clientId}");

                while (!cancellationToken.IsCancellationRequested && client.Connected)
                {
                    try
                    {
                        var readTask = stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                        var timeoutTask = Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
                        var completedTask = await Task.WhenAny(readTask, timeoutTask);

                        if (completedTask == timeoutTask)
                        {
                            byte[] ping = Encoding.UTF8.GetBytes("PING\n");
                            await stream.WriteAsync(ping, 0, ping.Length, cancellationToken);
                            continue;
                        }

                        int bytesRead = await readTask;
                        
                        if (bytesRead == 0)
                        {
                            _logger.Info($"Client {clientId} disconected");
                            break;
                        }

                        string receivedMessage = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        messageBuilder.Append(receivedMessage);

                        if (receivedMessage.Contains('\n'))
                        {
                            string fullMessage = messageBuilder.ToString().Trim();
                            messageBuilder.Clear();

                            _logger.Info($"Recive from {clientId}: {fullMessage}");

                            string response = await ProcessCommandAsync(fullMessage);
                            
                            byte[] responseData = Encoding.UTF8.GetBytes(response + "\n");
                            await stream.WriteAsync(responseData, 0, responseData.Length, cancellationToken);
                            await stream.FlushAsync(cancellationToken);

                            _logger.Info($"Sended {clientId}: {response}");

                            if (fullMessage.ToUpper() == "EXIT")
                            {
                                _logger.Info($"Client {clientId} disconected");
                                break;
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        _logger.Info($"Working with client {clientId} canceled");
                        break;
                    }
                    catch (IOException ex) when (ex.InnerException is SocketException)
                    {
                        _logger.Info($"Client {clientId} broke the connection");
                        break;
                    }
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.Error(ex, $"Error working with client {clientId}");
            }
            finally
            {
                try
                {
                    stream?.Close();
                    client.Close();
                    _logger.Info($"Connection with client {clientId} closed");
                    Console.WriteLine($"Клиент отключен: {clientId}");
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, $"Error while closing connection with client {clientId}");
                }
            }
        }

        /// <summary>
        /// Processes client command
        /// </summary>
        /// <param name="command">Client command</param>
        /// <returns>Response string</returns>
        private static async Task<string> ProcessCommandAsync(string command)
        {
            try
            {
                command = command.Trim().ToUpper();

                if (string.IsNullOrEmpty(command))
                {
                    return "ERROR: Empty command";
                }

                if (command == "EXIT")
                {
                    return "GOODBYE";
                }

                if (command == "HELP")
                {
                    return "Available commands:\n" +
                           "HELP - Show this help\n" +
                           "LIST - List all available tickers\n" +
                           "EXIT - Disconnect from server\n" +
                           "<TICKER> - Get latest price for specified ticker";
                }

                if (command == "LIST")
                {
                    var tickers = await _stockService.GetAllTickersAsync();
                    if (tickers.Count == 0)
                    {
                        return "No tickers found in database";
                    }
                    
                    return $"Available tickers ({tickers.Count}):\n{string.Join("\n", tickers)}";
                }

                decimal? latestPrice = await _stockService.GetLatestPriceAsync(command);
                
                if (latestPrice.HasValue)
                {
                    return $"{command}: {latestPrice.Value:F2}";
                }
                else
                {
                    return $"ERROR: Ticker '{command}' not found or no price data";
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error processing command: {command}");
                return $"ERROR: {ex.Message}";
            }
        }

        /// <summary>
        /// Shows server status
        /// </summary>
        private static void ShowServerStatus()
        {
            Console.WriteLine("\n   Server status");
            Console.WriteLine($"Address: {IP_ADDRESS}");
            Console.WriteLine($"Port: {PORT}");
            Console.WriteLine($"Condition: {( _serverCts.IsCancellationRequested ? "Stopping" : "Working")}");
            Console.WriteLine($"Log file: {_logger.GetLogFilePath()}");
            Console.WriteLine($"Database: {(System.IO.File.Exists("stocks.db") ? "Connected" : "Empty")}");
            Console.WriteLine("\n");
        }

        /// <summary>
        /// Shows help information
        /// </summary>
        private static void ShowHelp()
        {
            Console.WriteLine("\n    Command for server");
            Console.WriteLine("stop     - Stop server");
            Console.WriteLine("status   - Show server status");
            Console.WriteLine("help     - Show this text");
            Console.WriteLine("clear    - Clier console");
            Console.WriteLine("log      - Path to log file");
            Console.WriteLine("Ctrl+C   - emergancy stop");
            Console.WriteLine("\n");
        }

        /// <summary>
        /// Handles Ctrl+C
        /// </summary>
        private static void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
        {
            _logger.Info("recive command Ctrl+C");
            Console.WriteLine("\nRecive command. Finishing...");
            e.Cancel = true;
            _serverCts.Cancel();
        }
    }
}
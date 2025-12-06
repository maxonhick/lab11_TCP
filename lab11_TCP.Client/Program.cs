using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using MyLogger;

namespace Lab11_TCP.Client
{
    /// <summary>
    /// TCP Client for stock price data retrieval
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
        /// Main entry point
        /// </summary>
        static async Task Main(string[] args)
        {
            _logger = new Logger(new LoggerConfig
            {
                WriteToConsole = false,
                WriteToFile = true,
                LogFilePath = $"tcp_client_{DateTime.Now:yyyy-MM-dd_HH.mm.ss}.log",
                MinLogLevel = LogLevel.INFO
            });

            _logger.Info("  Laboratory work №11: TCP Client");
            _logger.Info($"Connetion to server {IP_ADDRESS}:{PORT}");

            try
            {
                await RunClientAsync();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Critical client error");
            }
            finally
            {
                _logger.Info("Client finished");
            }
        }

        /// <summary>
        /// Runs TCP client
        /// </summary>
        private static async Task RunClientAsync()
        {
            TcpClient? client = null;
            NetworkStream? stream = null;

            try
            {
                client = new TcpClient();
                _logger.Info("Trying connect to server...");
                
                await client.ConnectAsync(IP_ADDRESS, PORT);
                
                _logger.Info("Succesfully connected to srver");
                Console.WriteLine("Succesfully connected to server!");
                Console.WriteLine("Write HELP for comand list");

                stream = client.GetStream();
                byte[] buffer = new byte[1024];

                bool isRunning = true;

                while (isRunning && client.Connected)
                {
                    Console.Write("\n> ");
                    string? input = Console.ReadLine();

                    if (string.IsNullOrWhiteSpace(input))
                    {
                        continue;
                    }

                    byte[] requestData = Encoding.UTF8.GetBytes(input + "\n");
                    await stream.WriteAsync(requestData, 0, requestData.Length);
                    await stream.FlushAsync();

                    _logger.Info($"Sended: {input}");

                    if (input.ToUpper() == "EXIT")
                    {
                        isRunning = false;
                    }

                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    string response = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                    _logger.Info($"Recived: {response}");

                    Console.WriteLine($"\nServer response:\n{response}");
                }
            }
            catch (SocketException ex)
            {
                _logger.Error(ex, "Connection to server error");
                Console.WriteLine($"Connection Error: {ex.Message}");
                Console.WriteLine("Check the server is running");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Client error");
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                stream?.Close();
                client?.Close();
                _logger.Info("Connection is finished");
            }
        }
    }
}
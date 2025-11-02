using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace AuctionClient
{
    internal class Client
    {
        private readonly string _host;
        private readonly int _port;
        private TcpClient _client;
        private NetworkStream _stream;
        private bool _running = true;
        private int sumaLicytacji;
        public string nick = "admin";

        public Client(string host = "127.0.0.1", int port = 11000)
        {
            _host = host;
            _port = port;
        }

        public async Task StartAsync()
        {
            _client = new TcpClient();
            await _client.ConnectAsync(_host, _port);
            _stream = _client.GetStream();

            Console.WriteLine($"Connected to server {_host}:{_port}");

            _ = Task.Run(ListenForMessagesAsync);

            await RunCommandLoopAsync();
        }

        private async Task ListenForMessagesAsync()
        {
            byte[] buffer = new byte[1024];
            try
            {
                while (_running)
                {
                    int received = await _stream.ReadAsync(buffer, 0, buffer.Length);
                    if (received == 0) break;

                    string message = Encoding.UTF8.GetString(buffer, 0, received);
                    ProcessMessageAsync(message).Wait();
                    Console.Write("> ");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {ex.Message}");
            }
        }

        private async Task ProcessMessageAsync(string message)
        {
            string command, arg = null;
            var parts = message.Split(["::"], 2, StringSplitOptions.None);
            command = parts[0].ToUpperInvariant();
            if (parts.Length > 1)
                arg = parts[1];

            switch (command)
            {
                case "SEND_NICKNAME":
                    await SendMessageAsync($"SEND_NICKNAME::{nick}");
                    break;
                case "UPDATE":
                    sumaLicytacji = int.Parse(arg ?? "0");
                    Log($"Status: {sumaLicytacji}");
                    break;
                case "INFO":
                    Log($"{arg}");
                    break;
                default:
                    Error($"Unknown command: {message}");
                    break;
            }
        }

        private async Task RunCommandLoopAsync()
        {
            Console.WriteLine("\n------ Commands: ------");
            Console.WriteLine("  ADMIN_SET::<value>");
            Console.WriteLine("  ADMIN_RESET");
            Console.WriteLine("  NICK::<value>");
            Console.WriteLine("  CLICK::<value>");
            Console.WriteLine("  EXIT");
            Console.WriteLine("-----------------------");

            while (_running)
            {
                string? input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                    continue;
                if (input.ToUpperInvariant() == "EXIT")
                    _running = false;
                else
                    await SendMessageAsync(input);
            }

            _client.Close();
            Console.WriteLine("Disconnected from server.");
        }

        private async Task SendMessageAsync(string message)
        {
            if (_stream == null) return;
            byte[] data = Encoding.UTF8.GetBytes(message);
            await _stream.WriteAsync(data, 0, data.Length);
        }

        private static void Log(string msg) => Console.WriteLine($"[INFO] {msg}");
        private static void Error(string msg) => Console.WriteLine($"[ERROR] {msg}");
    }
}

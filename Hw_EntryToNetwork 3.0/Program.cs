using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Net;
using System.Text;

namespace Hw_EntryToNetwork_3._0
{
    internal class Program
    {
        static TcpListener listener;
        static ConcurrentBag<TcpClient> clients = new();
        static int secretNumber;
        static bool gameOver = false;

        static async Task Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            listener = new TcpListener(IPAddress.Any, 8888);
            listener.Start();
            Console.WriteLine("Сервер запущено. Очікуємо підключення...");

            Random rnd = new Random();
            secretNumber = rnd.Next(1, 101);
            Console.WriteLine($"Загадане число: {secretNumber}");

            _ = AcceptClientsAsync(); // приймаємо підключення паралельно

            while (!gameOver)
            {
                await Task.Delay(100);
            }

            Console.WriteLine("Гра завершена. Сервер зупинено.");
            listener.Stop();
        }

        static async Task AcceptClientsAsync()
        {
            while (!gameOver)
            {
                TcpClient client = await listener.AcceptTcpClientAsync();
                clients.Add(client);
                Console.WriteLine($"Підключився клієнт {client.Client.RemoteEndPoint}");

                _ = HandleClientAsync(client);
            }
        }

        static async Task HandleClientAsync(TcpClient client)
        {
            var stream = client.GetStream();
            byte[] buffer = new byte[1024];

            while (!gameOver)
            {
                int bytesRead;
                try
                {
                    bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break;
                }
                catch { break; }

                string message = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
                Console.WriteLine($"[{client.Client.RemoteEndPoint}] спроба: {message}");

                if (int.TryParse(message, out int guess))
                {
                    string response;
                    if (guess < secretNumber) response = "Занадто мало";
                    else if (guess > secretNumber) response = "Занадто багато";
                    else
                    {
                        response = "Вгадав!";
                        gameOver = true;
                        await BroadcastAsync($"Гравець {client.Client.RemoteEndPoint} переміг!");
                    }

                    await SendMessageAsync(client, response);
                }
                else
                {
                    await SendMessageAsync(client, "Введіть число!");
                }
            }

            client.Close();
        }

        static async Task SendMessageAsync(TcpClient client, string message)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            try { await client.GetStream().WriteAsync(data, 0, data.Length); } catch { }
        }

        static async Task BroadcastAsync(string message)
        {
            Console.WriteLine($"[Оповіщення всім]: {message}");
            byte[] data = Encoding.UTF8.GetBytes(message);

            foreach (var c in clients)
            {
                try { await c.GetStream().WriteAsync(data, 0, data.Length); } catch { }
            }
        }
    }
}

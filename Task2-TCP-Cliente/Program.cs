using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Task2_TCP_Cliente
{
    public class UserDto
    {
        public string username { get; set; }
        public string remoteendpoint { get; set; }
    }

    internal class Program
    {
        static void Main(string[] args)
        {
            var client = new TcpClient();
            var ip = IPAddress.Parse("172.22.160.1");
            var port = 5000;
            var ep = new IPEndPoint(ip, port);

            try
            {
                client.Connect(ep);
                if (client.Connected)
                {
                    var stream = client.GetStream();
                    var bw = new BinaryWriter(stream);
                    var br = new BinaryReader(stream);

                    var writer = Task.Run(() =>
                    {
                        Console.Write("Enter your Name : ");
                        var name = Console.ReadLine();

                        
                        bw.Write(name ?? "no name");

                        while (true)
                        {
                            Console.Write("Enter your Message : ");
                            var text = Console.ReadLine();
                            bw.Write(text ?? "no message");
                        }
                    });

                    var reader = Task.Run(() =>
                    {
                        while (true)
                        {
                            try
                            {
                                var result = br.ReadString();

                                if (result.StartsWith("USER_LIST:"))
                                {
                                    var json = result.Replace("USER_LIST:", "");
                                    var users = JsonSerializer.Deserialize<List<UserDto>>(json);

                                    Console.WriteLine("\n--- ONLINE USERS ---");
                                    foreach (var u in users)
                                    {
                                        Console.WriteLine($"{u.username} | {u.remoteendpoint}");
                                    }
                                    Console.WriteLine("--------------------\n");
                                }
                                else if (result != "_ping")
                                {
                                    Console.WriteLine($"FROM Server : {result}");
                                }
                            }
                            catch { break; }
                        }
                    });

                    Task.WaitAll(writer, reader);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }
    }
}
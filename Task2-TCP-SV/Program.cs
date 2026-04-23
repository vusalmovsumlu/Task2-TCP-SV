using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Collections.Concurrent;

namespace Task2_TCP_SV
{
    public class UserInfo
    {
        public string Name { get; set; }
        public string RemoteEndPoint { get; set; }
        public TcpClient Client { get; set; }
    }

    public class Program
    {
        static TcpListener listener = null;
        static BinaryReader br = null;
        static BinaryWriter bw = null;
        static ConcurrentDictionary<string, UserInfo> onlineUsers = new ConcurrentDictionary<string, UserInfo>();

        static void Main(string[] args)
        {
            var ip = IPAddress.Parse("172.22.160.1");
            var port = 5000;

            var ep = new IPEndPoint(ip, port);
            listener = new TcpListener(ep);
            listener.Start();

            Console.WriteLine($"Listening on {listener.LocalEndpoint}");

            while (true)
            {
                var client = listener.AcceptTcpClient();

                Task.Run(() =>
                {
                    string clientName = "";
                    try
                    {
                        var stream = client.GetStream();
                        br = new BinaryReader(stream);
                        clientName = br.ReadString();

                        var user = new UserInfo
                        {
                            Name = clientName,
                            Client = client,
                            RemoteEndPoint = client.Client.RemoteEndPoint.ToString()
                        };

                        onlineUsers.TryAdd(clientName, user);
                        Console.WriteLine($"{clientName} connected");

                        var list = onlineUsers.Values.Select(u => new {
                            username = u.Name,
                            remoteendpoint = u.RemoteEndPoint
                        }).ToList();

                        string json = JsonSerializer.Serialize(list);

                        foreach (var u in onlineUsers.Values)
                        {
                            try
                            {
                                bw = new BinaryWriter(u.Client.GetStream());
                                bw.Write("USER_LIST:" + json);
                            }
                            catch { }
                        }

                        while (true)
                        {
                            var rdr = new BinaryReader(client.GetStream());
                            var msg = rdr.ReadString();
                            Console.WriteLine($"CLIENT : {msg}");
                        }
                    }
                    catch
                    {
                        if (!string.IsNullOrEmpty(clientName))
                        {
                            onlineUsers.TryRemove(clientName, out _);

                            var updated = onlineUsers.Values.Select(u => new {
                                username = u.Name,
                                remoteendpoint = u.RemoteEndPoint
                            }).ToList();

                            string jsonUpd = JsonSerializer.Serialize(updated);

                            foreach (var u in onlineUsers.Values)
                            {
                                try
                                {
                                    bw = new BinaryWriter(u.Client.GetStream());
                                    bw.Write("USER_LIST:" + jsonUpd);
                                }
                                catch { }
                            }
                        }
                    }
                });
            }
        }
    }
}
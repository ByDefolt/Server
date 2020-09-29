using Server.Classes;
using System;
using System.Net;
using System.Net.Sockets;

namespace Server
{
    class Program
    {
        static void Main(string[] args)
        {
            ClientControll clientControll = new ClientControll();
            TcpListener listener = new TcpListener(IPAddress.Any, 6000);
            listener.Start();

            while (true)
            {
                clientControll.AddClient(new ConnectionClass(listener.AcceptSocket()));
            }
        }
    }
}

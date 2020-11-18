using NFileSpy.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Server.Classes
{
    class ClientClass
    {
        public int ID { get; private set; }
        public byte[] Cookie { get; private set; }
        public string UserName { get; private set; }
        public string DesktopName { get; private set; }

        public bool Admin { get; set; }
        public bool Root { get; set; }
        public bool Audit { get; set; }

        public DateTime LastActive { get; set; }
        public bool Connected { get; set; }

        List<ConnectionClass> Connections = new List<ConnectionClass>();

        public event EventHandler Closed;

        public ClientClass(ConnectionClass client, int id, byte[] cookie, string userName, string desktopName)
        {
            Connected = true;
            client.Pulse += Client_Pulse;
            Connections.Add(client);

            ID = id;
            Cookie = cookie;
            UserName = userName;
            DesktopName = desktopName;

            Task.Run(Brander);
        }

        private void Client_Pulse(object sender, EventArgs e)
        {
            LastActive = DateTime.Now;
        }

        public void Close()
        {
            Connected = false;
            while (Connections.Count > 0)
            {
                Connections[0].Disconnect();
                Connections.RemoveAt(0);
            }

            Closed(this, EventArgs.Empty);
        }

        public void AddConnection(ConnectionClass connection)
        {
            connection.Pulse += Client_Pulse;
            Connections.Add(connection);
        }

        public void RemoveConnection(ConnectionClass connection)
        {
            Connections.Remove(connection);
        }

        public void SendMessage(MessageClass message)
        {
            for (int i = 0; i < Connections.Count; i++)
                Connections[i].SendMessage(message);
        }

        private void Brander()
        {
            LastActive = DateTime.Now;
            while (Connected)
            {
                if ((DateTime.Now - LastActive).TotalSeconds > 10)
                {
                    Close();
                }
                else
                {
                    Thread.Sleep(500);
                }
            }
        }
    }
}

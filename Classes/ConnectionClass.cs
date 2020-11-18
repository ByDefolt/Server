using NFileSpy.Model;
using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Server.Classes
{
    class ConnectionClass
    {
        private object locker = new object();
        private bool connected;
        public bool Connected
        {
            get
            {
                lock (locker)
                    return connected;
            }
            private set
            {
                lock (locker)
                    connected = value;
            }
        }
        public bool Secured { get; set; }

        public SecuredClass Secure { get; set; } = new SecuredClass();
        public Socket Client { get; set; } = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        public event EventHandler<MessageClass> Receive;
        public event EventHandler Closed;
        public event EventHandler Pulse;

        public ConnectionClass(Socket client)
        {
            Connected = true;
            Client = client;
        }

        public void Start()
        {
            Task.Run(Listener);
            Task.Run(Pulsar);
        }

        private void Listener()
        {
            while (Connected)
            {
                try
                {
                    if (Client.Available > 0)
                    {
                        Pulse?.Invoke(this, EventArgs.Empty);
                        Receive(this, ReciveMessage());
                    }
                    else
                    {
                        Thread.Sleep(1);
                    }
                }
                catch
                {
                    Disconnect();
                }
            }
        }

        private void Pulsar()
        {
            while (Connected)
            {
                SendMessage(new MessageClass(-1, 0, Commands.Ping, 0, null, null));
                Thread.Sleep(4000);
            }
        }

        public void SendMessage(MessageClass message)
        {
            Send(MessageClass.ToBytes(message));
        }

        public void Send(byte[] buffer)
        {
            try
            {
                if (Secured)
                    Client.Send(Secure.Encrypt(buffer));
                else
                    Client.Send(buffer);
            }
            catch
            {
                Disconnect();
            }
        }

        public MessageClass ReciveMessage()
        {
            int count = BitConverter.ToInt32(Recive(4));
            if (Secured)
                return MessageClass.FromBytes(Secure.Decrypt(Recive(count)));
            else
                return MessageClass.FromBytes(Recive(count));
        }

        public byte[] Recive(int count)
        {
            try
            {
                if (count > 65536)
                {
                    using (var ms = new MemoryStream())
                    {
                        byte[] fullPacket = new byte[65536];
                        byte[] partPacket = new byte[count % 65536];
                        int read = 0;
                        while (count != read)
                        {
                            if (count - read > 65536)
                            {
                                while (Client.Available < fullPacket.Length)
                                    Thread.Sleep(1);
                                Client.Receive(fullPacket);
                                ms.Write(fullPacket, 0, fullPacket.Length);
                                read += fullPacket.Length;
                            }
                            else
                            {
                                while (Client.Available < partPacket.Length)
                                    Thread.Sleep(1);
                                Client.Receive(partPacket);
                                ms.Write(partPacket, 0, partPacket.Length);
                                read += partPacket.Length;
                            }
                        }
                        return ms.ToArray();
                    }
                }
                else
                {
                    while (Client.Available < count)
                        Thread.Sleep(1);
                    byte[] bufferMessage = new byte[count];
                    Client.Receive(bufferMessage);
                    return bufferMessage;
                }
            }
            catch
            {
                Disconnect();
                return BitConverter.GetBytes(0);
            }
        }

        public void Disconnect()
        {
            if (Connected)
            {
                Connected = false;
                Secured = false;
                Client?.Dispose();

                Closed?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}

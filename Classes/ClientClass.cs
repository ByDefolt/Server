using System;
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
        public string UserName { get; private set; }
        public string DesktopName { get; private set; }
        public bool Connected { get; private set; }

        public bool Secured { get; set; }
        public bool Loggined { get; set; }
        public bool Admin { get; set; }
        public bool Root { get; set; }
        public bool Audit { get; set; }

        public DateTime LastActive { get; set; }

        public delegate void MessageHandler(ClientClass client, MessageClass message);
        public event MessageHandler AcceptMessage;

        public SecuredClass Secure;

        Socket Client;

        public ClientClass(Socket socket)
        {
            this.Client = socket;
            Secure = new SecuredClass();
            Connected = true;
        }

        public void Start()
        {
            LastActive = DateTime.Now;
            Task.Run(Listener);
            Task.Run(Brander);
        }

        private void Listener()
        {
            while (Connected)
            {
                try
                {
                    if (Client.Available > 0)
                    {
                        AcceptMessage(this, ReciveMessage());
                        LastActive = DateTime.Now;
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

        private void Brander()
        {
            while (Connected)
            {
                if ((DateTime.Now - LastActive).TotalSeconds > 10)
                {
                    Disconnect();
                }
                else
                {
                    Thread.Sleep(1);
                }
            }
        }

        public void SendMessage(MessageClass message)
        {
            Send(Secure.Encrypt(message.GetBytes(), Secured));
        }

        public void Send(byte[] buffer)
        {
            try
            {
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
                return new MessageClass(Secure.Decrypt(Recive(count)));
            else
                return new MessageClass(Recive(count));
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
                Loggined = false;
                Connected = false;
                Secured = false;
                if (Client != null)
                    Client.Dispose();
                AcceptMessage(this, new MessageClass(-1, -1, Commands.Disconnect, 0));
            }
        }
    }
}

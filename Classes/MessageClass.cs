using System;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;

namespace Server.Classes
{
    [Serializable]
    class MessageClass
    {
        public int Getter { get; set; }
        public int Sender { get; set; }
        public int Command { get; set; }
        public int ElementID { get; set; }
        public byte[] Cookie { get; set; }
        public byte[] Package { get; set; }

        public MessageClass() { }

        public MessageClass(int sender, int getter, int command, int id)
        {
            Getter = getter;
            Sender = sender;
            Command = command;
            ElementID = id;
            Package = null;
        }

        public MessageClass(int sender, int getter, int command, int id, string package)
        {
            Getter = getter;
            Sender = sender;
            Command = command;
            ElementID = id;
            Package = Encoding.UTF8.GetBytes(package);
        }

        public MessageClass(int sender, int getter, int command, int id, byte[] package)
        {
            Getter = getter;
            Sender = sender;
            Command = command;
            ElementID = id;
            Package = package;
        }

        public override string ToString()
        {
            return Encoding.UTF8.GetString(Package);
        }

        public static byte[] ToBytes(MessageClass message)
        {
            using (var ms = new MemoryStream())
            {
                new BinaryFormatter().Serialize(ms, message);

                ms.Seek(0, SeekOrigin.Begin);
                ms.Write(BitConverter.GetBytes(ms.ToArray().Length), 0, sizeof(int));

                return ms.ToArray();
            }
        }

        public static MessageClass FromBytes(byte[] data)
        {
            using (var ms = new MemoryStream(data))
                return new BinaryFormatter().Deserialize(ms) as MessageClass;
        }
    }
}
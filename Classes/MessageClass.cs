using System;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Xml.Serialization;

namespace NFileSpy.Model
{
    [Serializable]
    public class MessageClass
    {
        public int Getter { get; set; }
        public int Sender { get; set; }
        public int Command { get; set; }
        public int ElementID { get; set; }
        public byte[] Cookie { get; set; }
        public byte[] Data { get; set; }

        public MessageClass() { }

        public MessageClass(int getter, int sender, int command, int elementID, byte[] cookie, byte[] data)
        {
            Getter = getter;
            Sender = sender;
            Command = command;
            ElementID = elementID;
            Cookie = cookie;
            Data = data;
        }

        public override string ToString()
        {
            return Encoding.UTF8.GetString(Data);
        }

        public static byte[] ToBytes(MessageClass message)
        {
            using (var ms = new MemoryStream())
            {
                ms.Position = 4;
                new XmlSerializer(typeof(MessageClass)).Serialize(ms, message);
                ms.Seek(0, SeekOrigin.Begin);
                ms.Write(BitConverter.GetBytes(ms.Length - 4), 0, sizeof(int));
                return ms.ToArray();
            }
        }

        public static MessageClass FromBytes(byte[] data)
        {
            using (var ms = new MemoryStream(data))
                return new XmlSerializer(typeof(MessageClass)).Deserialize(ms) as MessageClass;
        }
    }
}
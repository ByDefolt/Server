using System.IO;
using System.Text;

namespace Server.Classes
{
    class MessageClass
    {
        public int Getter { get; set; }
        public int Sender { get; set; }
        public int Command { get; set; }
        public int ElementID { get; set; }
        public byte[] Package { get; set; }

        public MessageClass() { }

        public MessageClass(int sender, int getter, int command, int id)
        {
            Getter = getter;
            Sender = sender;
            Command = command;
            ElementID = id;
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

        public MessageClass(byte[] buffer)
        {
            if (buffer.Length != 4)
                using (var ms = new MemoryStream(buffer))
                {
                    using (var br = new BinaryReader(ms))
                    {
                        Getter = br.ReadInt32();
                        Sender = br.ReadInt32();
                        Command = br.ReadInt32();
                        ElementID = br.ReadInt32();
                        if (buffer.Length > 16)
                            Package = br.ReadBytes(buffer.Length - 16);
                    }
                }
        }

        public string GetStringPackage()
        {
            return Encoding.UTF8.GetString(Package);
        }

        public byte[] GetBytes()
        {
            using (var ms = new MemoryStream())
            {
                using (var bw = new BinaryWriter(ms))
                {
                    bw.Write(Getter);
                    bw.Write(Sender);
                    bw.Write(Command);
                    bw.Write(ElementID);
                    if (Package != null)
                        bw.Write(Package);
                }
                return ms.ToArray();
            }
        }
    }
}
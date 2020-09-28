using System;
using System.Net;

namespace Server.Classes
{
    [Serializable]
    class AuditMessage
    {
        public IPAddress SenderIP { get; set; }
        public string SenderName { get; set; }
        public string SenderDesktop { get; set; }
        public IPAddress GetterIP { get; set; }
        public string GetterName { get; set; }
        public string GetterDesktop { get; set; }
        public int Command { get; set; }

        public AuditMessage()
        {

        }
    }
}

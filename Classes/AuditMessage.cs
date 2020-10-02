using System;
using System.Net;

namespace Server.Classes
{
    [Serializable]
    class AuditMessage
    {
        public DateTime Time { get; set; }
        public EndPoint SenderIP { get; set; }
        public string SenderName { get; set; } = "[null]";
        public string SenderDesktop { get; set; } = "[null]";
        public string GetterName { get; set; } = "[null]";
        public string GetterDesktop { get; set; } = "[null]";
        public int Command { get; set; }
        public string Error { get; set; } = null;

        public AuditMessage(EndPoint senderIP, ClientClass fclient, ClientClass sclient, int command, string error)
        {
            Time = DateTime.Now;
            SenderIP = senderIP;
            if (fclient != null)
            {
                SenderName = fclient.UserName;
                SenderDesktop = fclient.DesktopName;
            }
            if (sclient != null)
            {
                GetterName = sclient.UserName;
                GetterDesktop = sclient.DesktopName;
            }
            Command = command;
            Error = error;
        }
    }
}

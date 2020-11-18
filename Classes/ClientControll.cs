using NFileSpy.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using System.Text;
using System.Linq;

namespace Server.Classes
{
    class ClientControll
    {
        List<ClientClass> Clients = new List<ClientClass>();
        List<AuditMessage> Errors = new List<AuditMessage>();
        ConnectionClass Auditor;

        public void AddClient(ConnectionClass client)
        {
            client.Receive += Client_Receive;
            client.Start();
        }

        private int GetID()
        {
            Random r = new Random();
            int id = -1;
            bool ok = true;
            while (ok)
            {
                ok = false;
                id = r.Next(1, Int32.MaxValue / 2);
                for (int i = 0; i < Clients.Count; i++)
                {
                    if (id == Clients[i].ID)
                        ok = true;
                }
            }

            return id;
        }

        private byte[] GetCookie()
        {
            Random r = new Random();
            byte[] result = new byte[16];

            for (int i = 0; i < result.Length; i++)
                result[i] = (byte)r.Next(0, 255);

            return result;
        }

        private byte[] GetList()
        {
            var result = new ListHandler();
            for (int i = 0; i < Clients.Count; i++)
                result.ClientList.Add(new ListClass(Clients[i].ID, Clients[i].UserName, Clients[i].DesktopName));

            using (var ms = new MemoryStream())
            {
                new XmlSerializer(typeof(ListHandler)).Serialize(ms, result);
                return ms.ToArray();
            }
        }

        private void Client_Receive(object sender, MessageClass message)
        {
            var client = sender as ConnectionClass;
            try
            {
                #region UpdaterAccepter
                if (message.Command == Commands.GetVersion)
                {
                    client.SendMessage(new MessageClass(-1, 0, Commands.Version, 0, null, SecuredClass.GetFileSum("FileSpy.exe")));
                }

                if (message.Command == Commands.GetFileSpy)
                {
                    client.SendMessage(new MessageClass(-1, 0, Commands.FileSpy, 0, null, File.ReadAllBytes("FileSpy.exe")));
                }
                #endregion

                #region FileSpyAccepter
                if (message.Getter != -1)
                {
                    if (message.Command != Commands.HVideoModule && message.Command != Commands.HFileModule)
                    {
                        var login = FindClass(message.Sender, message.Cookie);
                        if (login == null)
                            return;
                        if (message.Command == Commands.RVideoModule)
                        {
                            if ((login.Root || login.Admin) && !FindClass(message.Getter).Admin && !FindClass(message.Getter).Root)
                            {
                                message.Command = Commands.HVideoModule;
                            }
                            if (login.Root && FindClass(message.Getter).Admin && Auditor != null && Auditor.Connected)
                            {
                                Auditor.SendMessage(new MessageClass(message.Getter, message.Sender, Commands.Answer, message.ElementID, null, Encoding.UTF8.GetBytes(login.UserName + ";" + FindClass(message.Getter).UserName + ";V")));
                                return;
                            }
                            if (Auditor != null && client.Client.RemoteEndPoint == Auditor.Client.RemoteEndPoint && Auditor.Connected)
                                message.Command = Commands.HVideoModule;
                        }

                        if (message.Command == Commands.RFileModule)
                        {
                            if ((login.Root || login.Admin) && !FindClass(message.Getter).Admin && !FindClass(message.Getter).Root)
                            {
                                message.Command = Commands.HFileModule;
                            }
                            if (login.Root && FindClass(message.Getter).Admin && Auditor != null && Auditor.Connected)
                            {
                                Auditor.SendMessage(new MessageClass(message.Getter, message.Sender, Commands.Answer, message.ElementID, null, Encoding.UTF8.GetBytes(login.UserName + ";" + FindClass(message.Getter).UserName + ";F")));
                                return;
                            }
                            if (Auditor != null && client.Client.RemoteEndPoint == Auditor.Client.RemoteEndPoint && Auditor.Connected)
                                message.Command = Commands.HFileModule;
                        }
                        try
                        {
                            FindClass(message.Getter).SendMessage(message);
                        }
                        catch { }
                    }
                }

                if (message.Command == Commands.Login)
                {
                    var log = FindClass(message.Sender, message.Cookie);
                    if (log == null)
                    {
                        string[] com = message.ToString().Split(';');
                        var login = new ClientClass(client, GetID(), GetCookie(), com[0], com[1]);
                        login.Closed += Login_Closed;
                        Clients.Add(login);

                        SendAll(new MessageClass(login.ID, 0, Commands.List, 0, null, GetList()));
                        client.SendMessage(new MessageClass(login.ID, -1, Commands.AcceptLogin, 0, null, login.Cookie));
                        return;
                    }

                    log.AddConnection(client);
                    client.SendMessage(new MessageClass(log.ID, -1, Commands.AcceptLogin, 0, null, log.Cookie));
                }

                if (message.Command == Commands.RsaKey)
                {
                    client.Secure.SetPublicKey(message.ToString());
                    client.SendMessage(new MessageClass(0, -1, Commands.AesKey, 0, null, client.Secure.RsaEncrypt(client.Secure.AesKey)));
                    client.Secured = true;
                }

                if (message.Command == Commands.GetList)
                {
                    client.SendMessage(new MessageClass(0, -1, Commands.List, 0, null, GetList()));
                }

                if (message.Command == Commands.KeyPass)
                {
                    var login = FindClass(message.Sender, message.Cookie);
                    if (login != null)
                    {
                        string pass = message.ToString();
                        using (var fs = new FileStream("data.txt", FileMode.Open, FileAccess.Read))
                        {
                            using (var sr = new StreamReader(fs))
                            {
                                if (sr.ReadLine() == pass)
                                {
                                    login.Admin = true;
                                    login.Root = false;
                                    login.SendMessage(new MessageClass(-1, login.ID, Commands.ChangeStatus, 0, null, Encoding.UTF8.GetBytes("Admin")));
                                }
                                else if (sr.ReadLine() == pass)
                                {
                                    login.Admin = true;
                                    login.Root = true;
                                    login.SendMessage(new MessageClass(-1, login.ID, Commands.ChangeStatus, 0, null, Encoding.UTF8.GetBytes("Root")));
                                }
                                else
                                {
                                    login.Admin = false;
                                    login.Root = false;
                                    login.SendMessage(new MessageClass(-1, login.ID, Commands.ChangeStatus, 0, null, Encoding.UTF8.GetBytes("Simple")));
                                }
                            }
                        }
                    }
                }

                if (message.Command == Commands.ChangeName)
                {
                    //client.UserName = message.GetStringPackage();
                    //SendAll(new MessageClass(-1, client.ID, Commands.ChangeName, 0, message.Package));
                }
                #endregion

                #region AuditorAccepter
                if (message.Command == Commands.BecomeAuditor)
                {
                    if (message.ToString() == "MainPassword")
                    {
                        if (Auditor != null && Auditor.Connected)
                            Auditor.SendMessage(new MessageClass(-1, 0, Commands.CancelAuditor, 0, null, null));

                        Auditor = client;
                        client.SendMessage(new MessageClass(-1, 0, Commands.AcceptAuditor, 0, null, null));

                        string result = "";
                        for (int i = 0; i < Errors.Count; i++)
                            result += Errors[i];

                        client.SendMessage(new MessageClass(-1, 0, Commands.ErrorLog, 0, null, Encoding.UTF8.GetBytes(result)));

                        Errors.Clear();
                    }
                    else
                    {
                        SendAuditor(client, message, "[Failed to audit.]");
                        client.SendMessage(new MessageClass(-1, 0, Commands.CancelAuditor, 0, null, null));
                    }
                }

                if (message.Command == Commands.BugReport)
                {
                    SendAuditor(client, message, message.ToString());
                    return;
                }

                if (message.Command != Commands.Ping)
                {
                    if (Auditor != null && Auditor.Connected)
                        SendAuditor(client, message, null);
                }
                #endregion
            }
            catch (Exception e)
            {
                SendAuditor(client, message, e.Message);
            }
        }

        private void Login_Closed(object sender, EventArgs e)
        {
            Clients.Remove(sender as ClientClass);
        }

        private void SendAuditor(ConnectionClass client, MessageClass message, string text)
        {
            var msg = new AuditMessage(client.Client.RemoteEndPoint, FindClass(message.Sender, message.Cookie), FindClass(message.Getter), message.Command, text);
            byte[] result;

            using (var ms = new MemoryStream())
            {
                //new BinaryFormatter().Serialize(ms, msg);
                result = ms.ToArray();
            }

            if (Auditor != null && Auditor.Connected)
                if (text == null)
                {
                    Auditor.SendMessage(new MessageClass(-1, 0, Commands.Log, 0, null, result));
                }
                else
                {
                    Auditor.SendMessage(new MessageClass(-1, 0, Commands.ErrorLog, 0, null, result));
                }
            else
                if (text != null)
                Errors.Add(msg);
        }

        private string FindName(int id)
        {
            if (id == -1)
                return "Server";
            for (int i = 0; i < Clients.Count; i++)
                if (Clients[i] != null && Clients[i].ID == id)
                    return Clients[i].UserName;

            return "[Nobody]";
        }

        private void SendAll(MessageClass message)
        {
            for (int i = 0; i < Clients.Count; i++)
            {
                if (Clients[i].ID != message.Sender)
                    Clients[i].SendMessage(message);
            }
        }

        private ClientClass FindClass(int id, byte[] cookie)
        {
            if (cookie == null)
                return null;

            for (int i = 0; i < Clients.Count; i++)
                if (Clients[i].ID == id && Clients[i].Cookie.SequenceEqual(cookie))
                    return Clients[i];

            return null;
        }

        private ClientClass FindClass(int id)
        {
            for (int i = 0; i < Clients.Count; i++)
            {
                if (Clients[i].ID == id)
                    return Clients[i];
            }

            return null;
        }
    }
}
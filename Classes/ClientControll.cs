using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Reflection.Metadata;

namespace Server.Classes
{
    class ClientControll
    {
        List<ClientClass> Clients = new List<ClientClass>();
        List<string> Errors = new List<string>();
        ClientClass Auditor;

        public void AddClient(ClientClass client)
        {
            Clients.Add(client);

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

            client.ID = id;
            client.AcceptMessage += Client_AcceptMessage;
            client.Start();
        }

        private void Client_AcceptMessage(ClientClass client, MessageClass message)
        {
            try
            {
                #region UpdaterAccepter
                if (message.Command == Commands.GetVersion)
                {
                    client.SendMessage(new MessageClass(-1, client.ID, Commands.Version, 0, SecuredClass.GetFileSum("FileSpy.exe")));
                }

                if (message.Command == Commands.GetFileSpy)
                {
                    client.SendMessage(new MessageClass(-1, client.ID, Commands.FileSpy, 0, File.ReadAllBytes("FileSpy.exe")));
                }

                if (message.Command == Commands.SetFileSpy)
                {
                    File.WriteAllBytes("FileSpy.exe", message.Package);
                }
                #endregion

                #region FileSpyAccepter
                if (message.Getter != -1)
                {
                    if (message.Command != Commands.HVideoModule && message.Command != Commands.HFileModule)
                    {
                        if (message.Command == Commands.RVideoModule)
                        {
                            if (client.Admin && !FindClass(message.Getter).Admin)
                                message.Command = Commands.HVideoModule;
                            if (client.Root && Auditor != null && Auditor.Connected)
                            {
                                Auditor.SendMessage(new MessageClass(message.Getter, message.Sender, Commands.Answer, message.ElementID, client.UserName + ";" + FindClass(message.Getter).UserName + ";V"));
                                return;
                            }
                            if (Auditor != null && client.ID == Auditor.ID && Auditor.Connected)
                                message.Command = Commands.HVideoModule;
                        }

                        if (message.Command == Commands.RFileModule)
                        {
                            if (client.Admin && !FindClass(message.Getter).Admin)
                                message.Command = Commands.HFileModule;
                            if (client.Root && Auditor != null && Auditor.Connected)
                            {
                                Auditor.SendMessage(new MessageClass(message.Getter, message.Sender, Commands.Answer, message.ElementID, client.UserName + ";" + FindClass(message.Getter).UserName + ";F"));
                                return;
                            }
                            if (Auditor != null && client.ID == Auditor.ID && Auditor.Connected)
                                message.Command = Commands.HFileModule;
                        }

                        try
                        {
                            FindClass(message.Getter).SendMessage(message);
                        }
                        catch { }
                    }
                }

                if (message.Command == Commands.Disconnect)
                {
                    Clients.Remove(client);
                    string result = "";
                    for (int i = 0; i < Clients.Count; i++)
                    {
                        if (Clients[i].Loggined)
                        {
                            result += Clients[i].ID + ";";
                            result += Clients[i].UserName + ";";
                            result += Clients[i].DesktopName;
                            if (i != Clients.Count - 1)
                                result += ';';
                        }
                    }
                    SendAll(new MessageClass(client.ID, -1, Commands.List, 0, result));
                }

                if (message.Command == Commands.Login)
                {
                    string[] com = message.GetStringPackage().Split(';');
                    client.UserName = com[0];
                    client.DesktopName = com[1];
                    client.Loggined = true;
                    client.SendMessage(new MessageClass(-1, client.ID, Commands.AcceptLogin, 0));
                    string result = "";
                    for (int i = 0; i < Clients.Count; i++)
                    {
                        if (Clients[i].Loggined)
                        {
                            if (result != "")
                                result += ';';
                            result += Clients[i].ID + ";";
                            result += Clients[i].UserName + ";";
                            result += Clients[i].DesktopName;
                        }
                    }
                    SendAll(new MessageClass(client.ID, -1, Commands.List, 0, result));
                }

                if (message.Command == Commands.RsaKey)
                {
                    client.Secure.SetPublicKey(message.GetStringPackage());
                    client.SendMessage(new MessageClass(-1, client.ID, Commands.AesKey, 0, client.Secure.RsaEncrypt(client.Secure.AesKey)));
                    client.Secured = true;
                }

                if (message.Command == Commands.GetList)
                {
                    string result = "";
                    for (int i = 0; i < Clients.Count; i++)
                    {
                        if (Clients[i].Loggined)
                        {
                            result += Clients[i].ID + ";";
                            result += Clients[i].UserName + ";";
                            result += Clients[i].DesktopName;
                            if (i != Clients.Count - 1)
                                result += ';';
                        }
                    }
                    client.SendMessage(new MessageClass(-1, client.ID, Commands.List, 0, result));
                }

                if (message.Command == Commands.KeyPass)
                {
                    string pass = message.GetStringPackage();
                    using (var fs = new FileStream("data.txt", FileMode.Open, FileAccess.Read))
                    {
                        using (var sr = new StreamReader(fs))
                        {
                            if (sr.ReadLine() == pass)
                            {
                                client.Admin = true;
                                client.Root = false;
                                client.SendMessage(new MessageClass(-1, client.ID, Commands.ChangeStatus, 0, "Admin"));
                            }
                            else if (sr.ReadLine() == pass)
                            {
                                client.Admin = true;
                                client.Root = true;
                                client.SendMessage(new MessageClass(-1, client.ID, Commands.ChangeStatus, 0, "Root"));
                            }
                            else
                            {
                                client.Admin = false;
                                client.Root = false;
                                client.SendMessage(new MessageClass(-1, client.ID, Commands.ChangeStatus, 0, "Simple"));
                            }
                        }
                    }
                }

                if (message.Command == Commands.ChangeName)
                {
                    client.UserName = message.GetStringPackage();
                    SendAll(new MessageClass(-1, client.ID, Commands.ChangeName, 0, message.Package));
                }
                #endregion

                #region AuditorAccepter
                if (message.Command == Commands.BecomeAuditor)
                {
                    if (message.GetStringPackage() == "MainPassword")
                    {
                        if (Auditor != null && Auditor.Connected)
                            Auditor.SendMessage(new MessageClass(-1, Auditor.ID, Commands.CancelAuditor, 0));

                        Auditor = client;
                        client.SendMessage(new MessageClass(-1, client.ID, Commands.AcceptAuditor, 0));

                        string result = "";
                        for (int i = 0; i < Errors.Count; i++)
                            result += Errors[i];

                        client.SendMessage(new MessageClass(-1, client.ID, Commands.ErrorLog, 0, result));

                        Errors.Clear();
                    }
                    else
                    {
                        SendAuditor(client, message, "[Failed to audit.]");
                        client.SendMessage(new MessageClass(-1, client.ID, Commands.CancelAuditor, 0));
                    }
                }

                if (message.Command == Commands.BugReport)
                {
                    SendAuditor(client, message, message.GetStringPackage());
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

        private void SendAuditor(ClientClass client, MessageClass message, string text)
        {
            string exc = DateTime.Now.ToString() + "\t";
            exc += client.UserName + " ";
            exc += client.DesktopName + " -> ";
            exc += Commands.ToString(message.Command) + "\tto ";
            exc += FindName(message.Getter) + ".\n";
            if (text != null)
                exc += "[" + text + "]\n";

            if (Auditor != null && Auditor.Connected)
                if (text == null)
                {
                    Auditor.SendMessage(new MessageClass(-1, Auditor.ID, Commands.Log, 0, exc));
                }
                else
                {
                    Auditor.SendMessage(new MessageClass(-1, Auditor.ID, Commands.ErrorLog, 0, exc));
                }
            else
                if (text != null)
                Errors.Add(exc);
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
                if (Clients[i].Loggined && Clients[i].ID != message.Sender)
                    Clients[i].SendMessage(message);
            }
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
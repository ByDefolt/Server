using System;
using System.Collections.Generic;

namespace Server.Classes
{
    [Serializable]
    class ListClass
    {
        public int ID { get; set; }
        public string UserName { get; set; }
        public string DesktopName { get; set; }

        public ListClass(int id, string name, string desktop)
        {
            ID = id;
            UserName = name;
            DesktopName = desktop;
        }
    }

    [Serializable]
    class ListHandler
    {
        public List<ListClass> Users { get; set; }

        public void Add(ClientClass client)
        {
            Users.Add(new ListClass(client.ID, client.UserName, client.DesktopName));
        }
    }
}

using System;
using System.Collections.Generic;

namespace Server.Classes
{
    [Serializable]
    public class ListClass
    {
        public int ID { get; set; }
        public string UserName { get; set; }
        public string DesktopName { get; set; }

        public ListClass() { }
        public ListClass(int id, string name, string desktop)
        {
            ID = id;
            UserName = name;
            DesktopName = desktop;
        }
    }

    [Serializable]
    public class ListHandler
    {
        public List<ListClass> ClientList { get; set; } = new List<ListClass>();
    }
}

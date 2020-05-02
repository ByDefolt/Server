namespace Server.Classes
{
    static class Commands
    {
        public static int Disconnect { get; private set; } = -1;
        public static int Login { get; private set; } = 1;
        public static int AcceptLogin { get; private set; } = 2;

        public static int GetList { get; private set; } = 3;
        public static int List { get; private set; } = 4;
        public static int AddUser { get; private set; } = 5;
        public static int RemoveUser { get; private set; } = 6;

        public static int Ping { get; private set; } = 666;

        public static int RsaKey { get; private set; } = 7;
        public static int AesKey { get; private set; } = 8;

        public static int KeyPass { get; private set; } = 9;
        public static int ChangeStatus { get; private set; } = 10;

        public static int ChangeName { get; private set; } = 11;
    }
}

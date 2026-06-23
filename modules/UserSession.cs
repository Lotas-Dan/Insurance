namespace InsuranceApp.modules
{
    // Зберігає дані поточного користувача (Singleton)
    public class UserSession
    {
        private static UserSession _instance;

        public static UserSession Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new UserSession();
                }
                return _instance;
            }
        }

        private UserSession() { }

        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string Status { get; set; }

        public bool IsAuthorized()
        {
            return Id > 0 && !string.IsNullOrEmpty(Email) && Role != "guest";
        }

        public bool IsAdmin()
        {
            return Role?.ToLower() == "admin";
        }

        public bool IsClient()
        {
            return Role?.ToLower() == "client";
        }

        public bool IsGuest()
        {
            return Role?.ToLower() == "guest" || Id == 0;
        }

        public void Clear()
        {
            Id = 0;
            Name = null;
            Email = null;
            Role = null;
            Status = null;
        }

        public override string ToString()
        {
            return $"User: {Name} ({Email}) | Role: {Role} | Status: {Status}";
        }
    }
}


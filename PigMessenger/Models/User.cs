namespace PigMessenger.Models
{
    public class User
    {
        public User()
        {
        }

        public int id { get; set; }
        public string name { get; set; }
        public string psw { get; set; }
        public DateTime created_at { get; set; }
    }

    public class Contact
    {
        public Contact()
        {
        }
        public int id { get; set; } 
        public int user_id { get; set; } // Владелец списка
        public int contact_id { get; set; }
        public string contact_name { get; set; }
        public DateTime created_at { get; set; }
    }
}

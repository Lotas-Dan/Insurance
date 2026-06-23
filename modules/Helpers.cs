using System;
using System.Data;

namespace InsuranceApp.modules
{
    // Допоміжні методи, які використовуються в різних частинах програми
    internal static class Helpers
    {
        // Перевіряє чи email адреса коректна
        public static bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        // Отримує IP адресу комп'ютера
        public static string GetClientIp()
        {
            try
            {
                return System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName())
                    .AddressList[0].ToString();
            }
            catch
            {
                return "0.0.0.0";
            }
        }

        // Безпечно отримує int з DataRow (якщо значення NULL — повертає 0)
        public static int GetInt(DataRow row, string column)
        {
            if (row[column] == DBNull.Value)
                return 0;

            return Convert.ToInt32(row[column]);
        }

        // Безпечно отримує double з DataRow (якщо значення NULL — повертає 0)
        public static double GetDouble(DataRow row, string column)
        {
            if (row[column] == DBNull.Value)
                return 0;

            return Convert.ToDouble(row[column]);
        }
    }
}

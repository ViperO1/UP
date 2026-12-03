using System;
using System.Collections.Generic;
using System.Text;

using UP02.Models;

namespace UP02.Helpers
{
    public static class AppSession
    {
        public static User? CurrentUser { get; set; }

        public static string GetUserFullName()
        {
            if (CurrentUser == null)
            {
                return "Гость";
            }

            string fullName = $"{CurrentUser.LastName} {CurrentUser.FirstName} {CurrentUser.Patronymic}".Trim();
            return fullName;
        }
    }
}
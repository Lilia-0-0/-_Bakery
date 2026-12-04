using HashPasswordLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Тимченко_Bakery_Console.Models;

namespace Timchenko_Bakery_Console
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.Title = "Регистрация - Хлебопекарня";

            Console.WriteLine("=== Создание новой учетной записи ===\n");

            Console.Write("Введите имя пользователя: ");
            string firstName = Console.ReadLine();
            Console.Write("Введите фамилию пользователя: ");
            string lastName = Console.ReadLine();
            Console.Write("Введите логин пользователя: ");
            string login = Console.ReadLine();
            Console.Write("Введите пароль пользователя: ");
            string password = Console.ReadLine();
            string hashedPassword = Hash.GetHash(password);
            Console.WriteLine($"\nХешированный пароль: {hashedPassword}");

            try
            {
                using (var db = new BakeryDBEntities0())
                {
                    var newUser = new Users
                    {
                        FirstName = firstName,
                        LastName = lastName,
                        Login = login,
                        PasswordHash = hashedPassword,
                        RoleId = 1,
                        StatusId = 1,
                        PositionId = null
                    };

                    db.Users.Add(newUser);
                    db.SaveChanges();

                    Console.WriteLine("\n✅ Учетная запись успешно добавлена!");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n❌ Ошибка: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"Детали: {ex.InnerException.Message}");
            }

            Console.ReadKey();
        }
    }
}
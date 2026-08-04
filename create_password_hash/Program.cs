using BCrypt.Net;


Console.WriteLine("Generador de Hash BCrypt");
Console.WriteLine("------------------------");


Console.Write("Ingrese contraseña: ");

string password = Console.ReadLine()!;


string hash = BCrypt.Net.BCrypt.HashPassword(password);


Console.WriteLine();
Console.WriteLine("Password Hash:");
Console.WriteLine(hash);


Console.ReadKey();
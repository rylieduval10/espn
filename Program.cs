using System;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("ESPN Cookie Extractor");
        
        Console.Write("Enter ESPN username (email): ");
        string username = Console.ReadLine() ?? "";
        
        Console.Write("Enter ESPN password: ");
        string password = Console.ReadLine() ?? "";
        
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            Console.WriteLine("Username and password are required.");
            return;
        }
        
        string? swid = null;
        string? s2 = null;
        
        var espnLib = new ESPNLoginLib();
        bool success = espnLib.FillESPNSWID(username, password, ref swid, ref s2);
        
        if (success)
        {
            Console.WriteLine("SUCCESS! Cookies retrieved:");
            Console.WriteLine($"SWID: {swid}");
            Console.WriteLine($"ESPN_S2: {s2}");
        }
        else
        {
            Console.WriteLine("FAILED to retrieve cookies.");
            Console.WriteLine("Please check your credentials and try again.");
        }
        
        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}
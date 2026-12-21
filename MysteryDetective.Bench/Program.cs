using System;
using System.IO;

namespace MysteryDetective.Bench
{
    class Program
    {
        // Usage:
        //   MysteryDetective.Bench.exe          -> menu
        //   MysteryDetective.Bench.exe --demo   -> original DSA demonstration
        //   MysteryDetective.Bench.exe --bench  -> run all benchmarks
        static void Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0].ToLower() : "";

            if (mode == "")
            {
                Console.WriteLine("MYSTERY MANSION - DSA BENCH");
                Console.WriteLine("-------------------------");
                Console.WriteLine("1. Run the DSA demonstration");
                Console.WriteLine("2. Run the performance benchmarks");
                Console.Write("Choose 1 or 2: ");

                string choice = Console.ReadLine();
                mode = choice != null && choice.Trim() == "2" ? "--bench" : "--demo";
                Console.WriteLine();
            }

            if (mode == "--bench")
            {
                string results = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Results");

                new BenchmarkRunner().RunAll(results);
            }
            else
            {
                DsaDemo.Run();
            }

            if (!Console.IsInputRedirected)
            {
                Console.WriteLine();
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
            }
        }
    }
}

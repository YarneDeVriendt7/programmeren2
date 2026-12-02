
using ParallelAsyncDemo.Ministerie;
using ParallelAsyncDemo.Patisserie;

/*
var bakkerij = new Bakkerij();
bakkerij.RunSingle();
Console.WriteLine(new string('-', 80));
bakkerij.RunSequential100();
Console.WriteLine(new string('-', 80));
bakkerij.RunParallel();
*/

var ministerie = new Ministerie();
ministerie.RunRustigeDag();
Console.WriteLine(new string('-', 80));
ministerie.RunDrukkeDag();
Console.WriteLine(new string('-', 80));
ministerie.RunDrukkeDagChefTerug();
Console.WriteLine(new string('-', 80));
await ministerie.RunDrukkeDagChefTerugAsync();
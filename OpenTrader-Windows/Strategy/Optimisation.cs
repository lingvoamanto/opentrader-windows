using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace OpenTrader
{
    public class Optimisation
    {
        public readonly List<Phenotype> GenePool;
        private readonly List<Phenotype> Offspring;
        public List<StrategyParameter> Parameters;

        private TraderBook traderbook;

        int GenePoolSize;
        double ReproductionRate;
        int OffspringSize;
        double MutationRate;
        int MaxGenerations;
        MethodInfo? fitnessMethod;
        MethodInfo? fitnessAllMethod;     // GetFitness(Phenotype, DataSet): scores a whole data set
        PropertyInfo? fitnessProperty;

        // Set by OptimiseAll while it runs; null for an ordinary single-stock Optimise
        private OpenTrader.Data.DataSet? dataSet;

        private readonly Random random = new Random();   // .NET 6+: could use Random.Shared instead
        private const int MaxAttemptsPerSlot = 20;       // my addition: guards against endless loops

        private readonly Stopwatch stopwatch = new Stopwatch();
        private const int ProgressSteps = 5;      // progress lines per seeding or generation
        private int currentGeneration;
        private int lastAttempts;

        private static string FormatTime(TimeSpan t)
        {
            return t.ToString(t.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss");
        }

        private static string Describe(Exception e)
        {
            if (e is TargetInvocationException && e.InnerException != null)
                e = e.InnerException;
            return e.Message;
        }

        public Optimisation(TraderBook traderbook)
        {
            this.traderbook = traderbook;
            Parameters = traderbook.TraderScript.StrategyParameters;

            try
            {
                GenePoolSize = traderbook.intProperty("GenePoolSize");
                ReproductionRate = traderbook.doubleProperty("ReproductionRate");
                OffspringSize = (int)(GenePoolSize * ReproductionRate);
                MutationRate = traderbook.doubleProperty("MutationRate");
                MaxGenerations = traderbook.intProperty("MaxGenerations");
            }
            catch (Exception e)
            {
                throw new InvalidOperationException("Optimisation settings are missing or invalid: " + e.Message, e);
            }

            Type scriptType = traderbook.TraderScript.GetType();

            fitnessMethod = scriptType.GetMethod("GetFitness", new Type[] { typeof(Phenotype) });
            if (fitnessMethod != null && fitnessMethod.ReturnType != typeof(double))
                throw new InvalidOperationException("GetFitness(Phenotype) must return double.");

            // EXTRA (mine): the whole-data-set version, used by OptimiseAll
            fitnessAllMethod = scriptType.GetMethod("GetFitness", new Type[] { typeof(Phenotype), typeof(OpenTrader.Data.DataSet) });
            if (fitnessAllMethod != null && fitnessAllMethod.ReturnType != typeof(double))
                throw new InvalidOperationException("GetFitness(Phenotype, DataSet) must return double.");

            fitnessProperty = scriptType.GetProperty("Fitness");
            if (fitnessProperty != null && fitnessProperty.PropertyType != typeof(double))
                throw new InvalidOperationException("The Fitness property must be of type double.");

            if (fitnessMethod == null && fitnessProperty == null && fitnessAllMethod == null)
                throw new InvalidOperationException("The script needs a GetFitness(Phenotype) method or a Fitness property.");

            GenePool = new List<Phenotype>();
            Offspring = new List<Phenotype>();
        }

        // Optimise against the current data file only
        public void Optimise()
        {
            dataSet = null;
            Run();
        }

        // Optimise against every data file in a data set. The script scores each individual
        // through its GetFitness(Phenotype, DataSet) method.
        public void OptimiseAll(OpenTrader.Data.DataSet ds)
        {
            if (fitnessAllMethod == null)
            {
                traderbook.LogWriteLine("Error optimising (OptimiseAll) The script needs a GetFitness(Phenotype, DataSet) method to optimise a whole data set.");
                return;
            }

            // Make sure every file's bars are loaded, as the Calibrate button does
            Parallel.ForEach(ds.DataFiles, df =>
            {
                if (df.Bars.Close.Count < 1)
                {
                    try { df.Read(); }
                    catch { }
                }
            });

            dataSet = ds;
            try
            {
                Run();
            }
            finally
            {
                dataSet = null;
            }
        }

        private void Run()
        {
            stopwatch.Restart();
            GenePool.Clear();
            Offspring.Clear();
            try
            {
                string target = dataSet == null ? "" : $" across {dataSet.DataFiles.Count()} data files";
                traderbook.LogWriteLine($"Optimising{target}: pool of {GenePoolSize}, {OffspringSize} children a generation, up to {MaxGenerations} generations");
                Seed();
                traderbook.LogWriteLine($"Seeded {GenePool.Count} individuals, best fitness {GenePool[0].Fitness:0.####} ({FormatTime(stopwatch.Elapsed)})");

                for (int generation = 0; generation < MaxGenerations; generation++)
                {
                    currentGeneration = generation;
                    NextGeneration();
                    SelectFittest();

                    int joined = GenePool.Count(p => Offspring.Contains(p));
                    TimeSpan elapsed = stopwatch.Elapsed;
                    TimeSpan remaining = TimeSpan.FromTicks(elapsed.Ticks / (generation + 1) * (MaxGenerations - generation - 1));

                    traderbook.LogWriteLine(
                        $"Generation {generation + 1}/{MaxGenerations}: best {GenePool[0].Fitness:0.####}, " +
                        $"average {GenePool.Average(p => p.Fitness):0.####}, " +
                        $"{Offspring.Count} children scored from {lastAttempts} attempts, {joined} joined the pool, " +
                        $"elapsed {FormatTime(elapsed)}, about {FormatTime(remaining)} to go");
                }

                // Leave the script holding the best parameters
                if (dataSet != null)
                    ApplyParameters(GenePool[0]);   // the whole-data-set method doesn't set them itself
                else
                    GetFitness(GenePool[0]);

                traderbook.RunTraderScript();                 // run the script with the best parameters
                traderbook.ChartControl?.BuildParameters();   // rebuild the parameter boxes so they show the new values
                traderbook.ChartControl?.UpdateChartLayout(); // ask the chart itself to redraw
                traderbook.LogWriteLine("Best parameters: " + string.Join(", ",
                    Parameters.Select((p, i) => $"{p.Name} {GenePool[0].Chromosomes[i]:0.####}")));
                traderbook.LogWriteLine($"Finished in {FormatTime(stopwatch.Elapsed)}, best fitness {GenePool[0].Fitness:0.####}");
            }
            catch (Exception e)
            {
                traderbook.LogWriteLine("Error optimising (Optimise) " + e);
            }
        }

        // Sets the script's parameters from an individual without re-running the script for each one
        private void ApplyParameters(Phenotype phenotype)
        {
            bool wasPaused = traderbook.DrawingPaused;
            traderbook.DrawingPaused = true;
            try
            {
                for (int i = 0; i < Parameters.Count; i++)
                    Parameters[i].Value = phenotype.Chromosomes[i];
            }
            finally
            {
                traderbook.DrawingPaused = wasPaused;
            }
        }

        public void SelectFittest()
        {
            if (MainWindow.IsProfiling)
                MainWindow.ProfileStack.Push("Optimisation", "SelectFittest");
            try
            {
                traderbook.LogWriteLine("(SelectFittest) Begin");

                var unique = new List<Phenotype>();
                foreach (Phenotype individual in GenePool.Concat(Offspring))
                {
                    if (!unique.Exists(p => p.Matches(individual)))
                        unique.Add(individual);
                }

                // OrderByDescending is stable, so pool members still win ties, as before
                List<Phenotype> fittest = unique.OrderByDescending(p => p.Fitness).Take(GenePoolSize).ToList();

                GenePool.Clear();
                GenePool.AddRange(fittest);

                traderbook.LogWriteLine("(SelectFittest) End");
            }
            finally
            {
                if (MainWindow.IsProfiling)
                    MainWindow.ProfileStack.Pop();
            }
        }

        public void Seed()
        {
            traderbook.LogWriteLine("(Seed) Begin");

            int attempts = 0;
            int maxAttempts = GenePoolSize * MaxAttemptsPerSlot;
            int step = Math.Max(1, GenePoolSize / ProgressSteps);

            while (GenePool.Count < GenePoolSize && attempts++ < maxAttempts)
            {
                Phenotype individual = Phenotype.Seed(Parameters);

                if (GenePool.Exists(p => p.Matches(individual)))
                    continue;

                try
                {
                    GetFitness(individual);
                }
                catch (Exception e)
                {
                    traderbook.LogWriteLine("Error optimising (Seed) " + Describe(e));
                    continue;
                }

                if (!double.IsNaN(individual.Fitness))
                {
                    GenePool.Add(individual);
                    if (GenePool.Count % step == 0)
                        traderbook.LogWriteLine($"  Seeding: {GenePool.Count}/{GenePoolSize} ({attempts} attempts, {FormatTime(stopwatch.Elapsed)})");
                }
            }

            if (GenePool.Count == 0)
                throw new InvalidOperationException("Seeding produced no individuals with a usable fitness.");

            GenePool.Sort((a, b) => b.Fitness.CompareTo(a.Fitness));
            traderbook.LogWriteLine("(Seed) End");
        }

        public void GetFitness(Phenotype phenotype)
        {
            // EXTRA (mine): when optimising a whole data set the script scores it itself
            if (dataSet != null)
            {
                if (fitnessAllMethod == null)
                    throw new InvalidOperationException("The script needs a GetFitness(Phenotype, DataSet) method to optimise a whole data set.");
                phenotype.Fitness = (double)fitnessAllMethod.Invoke(traderbook.TraderScript, new object[] { phenotype, dataSet })!;
                return;
            }

            if (fitnessMethod != null)
            {
                traderbook.ClearCache();
                phenotype.Fitness = (double)fitnessMethod.Invoke(traderbook.TraderScript, new object[] { phenotype });
            }
            else if (fitnessProperty != null)
            {
                // Pausing stops each parameter assignment from re-running the script;
                // we run it once, after all the values are in.
                bool wasPaused = traderbook.DrawingPaused;
                traderbook.DrawingPaused = true;
                try
                {
                    for (int i = 0; i < Parameters.Count; i++)
                        Parameters[i].Value = phenotype.Chromosomes[i];

                    // Run() clears the bar cache itself, and skips RunTraderScript's chart redraw
                    traderbook.TraderScript.Run();
                    phenotype.Fitness = (double)fitnessProperty.GetValue(traderbook.TraderScript, null);
                }
                finally
                {
                    traderbook.DrawingPaused = wasPaused;
                }
            }
        }

        public void ShowSolution()
        {
            // traderbook.Section.AppendPage( new OptimisationView(Parameters,GenePool), new Label("Genetic") );
        }

        public double TotalFitness
        {
            get
            {
                double totalfitness = 0;
                for (int i = 0; i < GenePool.Count; i++)
                {
                    totalfitness += GenePool[i].Fitness;
                }
                return totalfitness;
            }
        }

        public Phenotype FindWeighted(double index)
        {
            double thisindex = 0;
            for (int i = 0; i < GenePool.Count; i++)
            {
                if (thisindex < index)
                    return GenePool[i];
                thisindex += GenePool[i].Fitness;
            }
            return GenePool[GenePool.Count - 1];
        }

        public void NextGeneration()
        {
            if (MainWindow.IsProfiling)
                MainWindow.ProfileStack.Push("Optimisation", "NextGeneration");
            try
            {
                Offspring.Clear();

                int attempts = 0;
                int maxAttempts = OffspringSize * MaxAttemptsPerSlot;
                int step = Math.Max(1, OffspringSize / ProgressSteps);

                while (Offspring.Count < OffspringSize && attempts++ < maxAttempts)
                {
                    Phenotype father = GenePool[random.Next(GenePool.Count)];
                    Phenotype mother = GenePool[random.Next(GenePool.Count)];

                    Phenotype offspring = Phenotype.Reproduce(father, mother, MutationRate);

                    // Skip repeats before paying for a fitness run
                    if (GenePool.Exists(p => p.Matches(offspring)) || Offspring.Exists(p => p.Matches(offspring)))
                        continue;

                    try
                    {
                        GetFitness(offspring);
                        if (!double.IsNaN(offspring.Fitness))
                        {
                            Offspring.Add(offspring);
                            if (Offspring.Count % step == 0)
                                traderbook.LogWriteLine($"  Generation {currentGeneration + 1}: {Offspring.Count}/{OffspringSize} children scored ({FormatTime(stopwatch.Elapsed)})");
                        }
                    }
                    catch (Exception e)
                    {
                        traderbook.LogWriteLine("Error optimising (NextGeneration) " + Describe(e));
                    }
                }

                lastAttempts = Math.Min(attempts, maxAttempts);
                if (Offspring.Count < OffspringSize)
                    traderbook.LogWriteLine($"  Generation {currentGeneration + 1}: only {Offspring.Count} of {OffspringSize} children found in {lastAttempts} attempts, so the pool may have converged");
            }
            finally
            {
                if (MainWindow.IsProfiling)
                    MainWindow.ProfileStack.Pop();
            }
        }
    }


}
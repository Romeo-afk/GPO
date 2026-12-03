using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using MathApp.Models;

namespace MathApp.Core
{
    // Static calculation. Scalar regions run sample-by-sample; an antenna is a
    // barrier between regions. All regions use the same time indices 0..N-1.
    // The existing real-only engine remains unchanged for diagrams without antennas.
    internal sealed class AntennaSimulation
    {
        private sealed class Node
        {
            public Guid Id;
            public MathTool Tool; // null = transparent subsystem port
            public Node A, B;
            public Complex[] Values, Spectrum;
            public ProbingObject Probing;
            public Complex Current, State, Previous;
            public bool Done;
            public bool Batch => Tool != null && IsBatchBlock(Tool.Type);
            public bool Delay => Tool != null && Tool.Type == ToolType.FeedbackDelay;
            public string Name => Tool == null ? "порт подсистемы" : Tool.Name + " #" + Tool.BlockId;
        }
        private sealed class Wire
        {
            public Connection Connection;
            public Node Source;
        }
        private readonly Dictionary<Guid, Node> nodes = new Dictionary<Guid, Node>();
        private readonly List<Wire> wires = new List<Wire>();
        private readonly Dictionary<Guid, List<Node>> subsystemOutputs = new Dictionary<Guid, List<Node>>();
        private readonly List<MathTool> subsystems = new List<MathTool>();
        private readonly CalculationEngine engine;
        private readonly int count;
        private readonly double dt;

        private AntennaSimulation(CalculationEngine engine, int count)
        { this.engine = engine; this.count = count; dt = engine.TimeStep; }

        public static bool IsAntenna(ToolType t) => t == ToolType.TransmittingAntenna || t == ToolType.ReceivingAntenna;
        public static bool ContainsAntennas(IEnumerable<MathTool> tools)
        {
            return tools.Any(t => IsAntenna(t.Type) || (t.Type == ToolType.SubSystem && t.SubSystemData != null && ContainsAntennas(t.SubSystemData.InternalTools)));
        }
        public static bool IsBatchBlock(ToolType t) => IsAntenna(t) || t == ToolType.ProbingObject;
        public static bool ContainsBatchBlocks(IEnumerable<MathTool> tools)
        {
            return tools.Any(t => IsBatchBlock(t.Type) || (t.Type == ToolType.SubSystem && t.SubSystemData != null && ContainsBatchBlocks(t.SubSystemData.InternalTools)));
        }
        public static void ClearWireValues(IEnumerable<MathTool> tools, IEnumerable<Connection> connections)
        {
            foreach (var c in connections) { c.CurrentValue = null; c.ComplexCurrentValue = null; }
            foreach (var t in tools)
                if (t.Type == ToolType.SubSystem && t.SubSystemData != null)
                    ClearWireValues(t.SubSystemData.InternalTools, t.SubSystemData.InternalConnections);
        }
        public static void Run(CalculationEngine engine, List<MathTool> tools, List<Connection> connections, int count)
        {
            var sim = new AntennaSimulation(engine, count);
            sim.Build(tools, connections);
            sim.Execute();
        }
        private Node Add(Guid id, MathTool tool = null)
        {
            var n = new Node { Id = id, Tool = tool };
            nodes.Add(id, n);
            return n;
        }
        private void Build(List<MathTool> tools, List<Connection> connections)
        {
            var local = tools.ToDictionary(t => t.Id);
            foreach (var tool in tools)
            {
                if (tool.Type == ToolType.CombinedChart) continue;
                if (tool.Type != ToolType.SubSystem) { if (tool.Type != ToolType.Port) Add(tool.Id, tool); continue; }
                subsystems.Add(tool);
                var d = tool.SubSystemData;
                var output = new List<Node>();
                subsystemOutputs.Add(tool.Id, output);
                if (d == null) continue;
                foreach (var p in d.InputPorts) Add(p.Id);
                foreach (var p in d.OutputPorts) output.Add(Add(p.Id));
                Build(d.InternalTools, d.InternalConnections);
            }
            foreach (var c in connections)
            {
                Node src, dst;
                MathTool st, tt;
                if (local.TryGetValue(c.SourceToolId, out st) && st.Type == ToolType.SubSystem)
                {
                    var ports = subsystemOutputs[st.Id];
                    if (c.SourcePortIndex < 0 || c.SourcePortIndex >= ports.Count) throw new InvalidOperationException("Некорректный выход подсистемы.");
                    src = ports[c.SourcePortIndex];
                }
                else if (!nodes.TryGetValue(c.SourceToolId, out src)) throw new InvalidOperationException("Не найден источник соединения.");
                if (local.TryGetValue(c.TargetToolId, out tt) && tt.Type == ToolType.SubSystem)
                {
                    var d = tt.SubSystemData;
                    if (d == null || c.TargetPortIndex < 0 || c.TargetPortIndex >= d.InputPorts.Count) throw new InvalidOperationException("Некорректный вход подсистемы.");
                    dst = nodes[d.InputPorts[c.TargetPortIndex].Id];
                }
                else if (!nodes.TryGetValue(c.TargetToolId, out dst)) throw new InvalidOperationException("Не найден приёмник соединения.");
                bool b = dst.Tool != null && dst.Tool.Type == ToolType.Operation && c.TargetInput == InputType.B;
                if (b) { if (dst.B != null) throw new InvalidOperationException("Несколько источников входа B."); dst.B = src; }
                else { if (dst.A != null) throw new InvalidOperationException("Несколько источников входа A."); dst.A = src; }
                wires.Add(new Wire { Connection = c, Source = src });
            }
        }
        private static bool DependsOn(Node n, HashSet<Node> set)
        { return (n.A != null && set.Contains(n.A)) || (n.B != null && set.Contains(n.B)); }
        private void Execute()
        {
            if (count < 2 || !AntennaSignal.IsFinite(new Complex(dt, 0)) || dt <= 0)
                throw new InvalidOperationException("Некорректные параметры моделирования.");
            // An unconnected antenna has no signal. Skip it and its dependent
            // branches, without affecting independent, complete signal chains.
            var unavailable = new HashSet<Node>(nodes.Values.Where(n => n.Batch && n.A == null));
            bool added;
            do
            {
                added = false;
                foreach (var n in nodes.Values)
                    if (!unavailable.Contains(n) && DependsOn(n, unavailable))
                    {
                        unavailable.Add(n);
                        added = true;
                    }
            } while (added);
            var active = nodes.Values.Where(n => !unavailable.Contains(n)).ToList();
            foreach (var n in unavailable.Where(n => n.Batch && n.A == null))
                System.Diagnostics.Debug.WriteLine("Пропущен неподключённый пакетный блок: " + n.Name);

            long batchCount = active.Count(n => n.Batch);
            int fftSize = batchCount > 0 ? FourierTransform.NextPowerOfTwo(count) : 0;
            // Estimate arrays (including graph projections and FFT working arrays).
            long bytes = 16L * count * (active.Count + 2L * active.Count(n => n.Tool != null && n.Tool.Type == ToolType.Chart))
                       + 16L * fftSize * (batchCount + 4);
            if (bytes > 384L * 1024 * 1024) throw new InvalidOperationException("Слишком большой объём данных для пакетного расчёта. Уменьшите Fs или время моделирования.");

            // Validate every cycle before starting any calculation (no partial file writes).
            var stages = new List<List<Node>>();
            var finished = new HashSet<Node>();
            while (finished.Count < active.Count)
            {
                var remaining = active.Where(n => !finished.Contains(n)).ToList();
                var blocked = new HashSet<Node>(remaining.Where(n => n.Batch));
                bool changed;
                do
                {
                    changed = false;
                    foreach (var n in remaining) if (!blocked.Contains(n) && DependsOn(n, blocked)) { blocked.Add(n); changed = true; }
                } while (changed);
                var scalar = remaining.Where(n => !blocked.Contains(n)).ToList();
                if (scalar.Count > 0)
                {
                    // Topological order inside the region, treating a delay's output
                    // as known from the previous sample. Its input updates at end of step.
                    var order = new List<Node>(); var pending = new HashSet<Node>(scalar);
                    while (pending.Count > 0)
                    {
                        var ready = scalar.Where(n => pending.Contains(n) && (n.Delay || !DependsOn(n, pending))).ToList();
                        if (ready.Count == 0) throw new InvalidOperationException("Обнаружен контур без блока обратной связи (задержки).");
                        foreach (var n in ready) { pending.Remove(n); order.Add(n); }
                    }
                    stages.Add(order);
                    foreach (var n in order) finished.Add(n);
                    continue;
                }
                var batches = remaining.Where(n => n.Batch && (n.A == null || finished.Contains(n.A)) && (n.B == null || finished.Contains(n.B))).ToList();
                if (batches.Count == 0) throw new InvalidOperationException("Пакетный блок находится в замкнутом контуре. Пакетный FFT в обратной связи пока не поддерживается.");
                foreach (var n in batches) { stages.Add(new List<Node> { n }); finished.Add(n); }
            }
            // Prepare characteristics before any scalar stage changes state or writes files.
            foreach (var n in active.Where(x => x.Tool != null && x.Tool.Type == ToolType.ProbingObject))
            {
                try
                {
                    ProbingObject.ValidateTimeStep(dt);
                    n.Probing = new ProbingObject(n.Tool.ProbingCharacteristicPath);
                }
                catch (Exception ex) { throw new InvalidOperationException(n.Name + ": " + ex.Message, ex); }
            }
            foreach (var stage in stages)
            {
                if (stage[0].Batch) RunAntenna(stage[0]);
                else RunScalarStage(stage);
            }
            foreach (var n in active)
            {
                if (n.Tool == null) continue;
                Complex last = n.Values[count - 1];
                n.Tool.ComplexLastResult = last;
                n.Tool.LastResult = last.Imaginary == 0 ? (double?)last.Real : null;
                if (n.Tool.Type == ToolType.Chart && n.A != null)
                {
                    n.Tool.ComplexHistory.AddRange(n.Values);
                    // Real projection for the existing mini-graph and legacy UI only.
                    foreach (var v in n.Values) n.Tool.ValueHistory.Add(v.Real);
                    n.Tool.CurrentValue = last.Real;
                }
            }
            foreach (var s in subsystems)
            {
                var output = subsystemOutputs[s.Id];
                for (int i = 0; i < output.Count; i++)
                {
                    if (unavailable.Contains(output[i])) continue;
                    var v = output[i].Values[count - 1];
                    s.ComplexOutputPortResults[i] = v;
                    if (v.Imaginary == 0) s.OutputPortResults[i] = v.Real;
                }
            }
            foreach (var w in wires)
            {
                if (unavailable.Contains(w.Source)) continue;
                Complex v = w.Source.Values[count - 1];
                w.Connection.ComplexCurrentValue = v;
                w.Connection.CurrentValue = v.Imaginary == 0 ? (double?)v.Real : null;
            }
        }
        private void RunAntenna(Node n)
        {
            if (n.A == null) throw new InvalidOperationException("Подключите вход: " + n.Name);
            var input = n.A.Values;
            var spectrum = n.A.Spectrum;
            if (n.Tool.Type == ToolType.ProbingObject)
            {
                // The source model consumes the actual time samples, not a possibly
                // longer cached spectrum from a preceding antenna.
                n.Values = n.Probing.Process(input, dt, out _, out _);
                n.Spectrum = null;
            }
            else if (n.Tool.Type == ToolType.TransmittingAntenna)
                n.Values = TransmittingAntenna.Process(n.Tool, input, dt, spectrum, out n.Spectrum);
            else n.Values = ReceivingAntenna.Process(n.Tool, input, dt, spectrum, out n.Spectrum);
            foreach (var v in n.Values) Check(n, v);
            n.Done = true;
        }
        private void RunScalarStage(List<Node> stage)
        {
            foreach (var n in stage) n.Values = new Complex[count];
            for (int i = 0; i < count; i++)
            {
                engine.CurrentTime = i * dt;
                foreach (var n in stage)
                {
                    Complex value = n.Delay ? n.State : Evaluate(n, i);
                    Check(n, value);
                    n.Values[i] = n.Current = value;
                    if (n.Tool != null) n.Tool.LastResult = value.Imaginary == 0 ? (double?)value.Real : null;
                }
                foreach (var n in stage) if (n.Delay && n.A != null) n.State = Read(n.A, i, 0);
            }
            foreach (var n in stage)
            {
                n.Done = true;
                if (n.Tool != null && n.Delay && n.State.Imaginary == 0) n.Tool.FeedbackStoredValue = n.State.Real;
                // Subsystem ports do not change samples; retain an exact spectrum cache.
                if (n.Tool == null && n.A != null) n.Spectrum = n.A.Spectrum;
            }
        }
        private static Complex Read(Node n, int i, double fallback)
        { return n == null ? new Complex(fallback, 0) : n.Done ? n.Values[i] : n.Current; }
        private static void Check(Node n, Complex value)
        { if (!AntennaSignal.IsFinite(value)) throw new InvalidOperationException("Неконечный результат: " + n.Name); }
        private static double RequireReal(Node n, Complex value)
        {
            if (value.Imaginary != 0) throw new InvalidOperationException("Блок " + n.Name + " не поддерживает мнимую составляющую. Данные не преобразованы автоматически.");
            return value.Real;
        }
        private Complex Evaluate(Node n, int i)
        {
            MathTool t = n.Tool;
            Complex a = Read(n.A, i, t == null ? 0 : t.CustomValueA);
            if (t == null || t.Type == ToolType.Chart) return a;
            Complex b = Read(n.B, i, t.CustomValueB);
            switch (t.Type)
            {
                case ToolType.Generator: return SignalGenerator.Calculate(t, engine.CurrentTime, engine.SimulationDuration);
                case ToolType.Operation:
                    switch (t.Operation)
                    {
                        case MathOperation.Addition: return a + b;
                        case MathOperation.Subtraction: return a - b;
                        case MathOperation.Multiplication: return a.Imaginary == 0 && b.Imaginary == 0 ? new Complex(a.Real * b.Real, 0) : a * b;
                        case MathOperation.Division:
                            if (b.Magnitude <= 1e-12) return Complex.Zero;
                            return a.Imaginary == 0 && b.Imaginary == 0 ? new Complex(a.Real / b.Real, 0) : a / b;
                        case MathOperation.Integrator:
                            n.State += (n.Previous + a) * 0.5 * dt; n.Previous = a; return n.State;
                        case MathOperation.Differentiator:
                            Complex diff = (a - n.Previous) / (dt < 1e-12 ? 1e-6 : dt); n.Previous = a; return diff;
                        case MathOperation.FileIO:
                            if (t.IsReading) return engine.Calculate(t.Operation, 0, 0, t);
                            return engine.Calculate(t.Operation, RequireReal(n, a), 0, t);
                        default: return engine.Calculate(t.Operation, RequireReal(n, a), RequireReal(n, b), t);
                    }
                case ToolType.Amplifier: return a * t.Gain;
                case ToolType.Antenna: return a * t.EffectiveArea * 10.0;
                case ToolType.Channel:
                    // Keep the existing real-noise model and attenuation; no new RF model assumed.
                    return new Complex(engine.ProcessSpecialTool(t, a.Real), a.Imaginary * Math.Exp(-t.Attenuation * t.Distance / 1000.0));
                case ToolType.Object:
                    n.State = i == 0 ? a : n.State + (a - n.State) * (0.1 / Math.Max(t.TimeConstant, 1e-6)); return n.State;
                case ToolType.NonlinearFirstOrderFilter: return engine.ProcessNonlinearFirstOrderFilter(t, RequireReal(n, a));
                case ToolType.ADC: return engine.ProcessSpecialTool(t, RequireReal(n, a));
                case ToolType.ADC2: return engine.ProcessAdc2(t, RequireReal(n, a));
                default: throw new InvalidOperationException("Неподдерживаемый тип блока: " + n.Name);
            }
        }
    }
}

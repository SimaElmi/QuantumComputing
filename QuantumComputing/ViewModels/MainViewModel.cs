using System;
using System.Numerics;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Quantum.Simulation.Core;
using QuantumComputing.Services;

namespace QuantumComputing.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly QuantumService _quantum = new QuantumService();

        public ObservableCollection<string> TeleportInitOptions { get; } =
            new ObservableCollection<string> { "|0⟩", "|1⟩" };

        // bindable property ,update wpf
        private Result init = Result.Zero;

        [ObservableProperty] private string teleportInitState = "|0⟩";

        [ObservableProperty] private double blochX;
        [ObservableProperty] private double blochY;
        [ObservableProperty] private double blochZ;

        // Estimated (shots / Q#)
        [ObservableProperty] private double estX;
        [ObservableProperty] private double estY;
        [ObservableProperty] private double estZ;

        [ObservableProperty] private int shots = 2000; // later you can bind this to a slider

        // Ideal amplitudes (orange point)
        [ObservableProperty] private Complex alpha = new Complex(1, 0);
        [ObservableProperty] private Complex beta = new Complex(0, 0);

        // ===== Bell UI state =====
        [ObservableProperty] private bool bellApplyX;
        [ObservableProperty] private int bellStep;
        [ObservableProperty] private bool bellMeasured;
        [ObservableProperty] private string bellResultText = "";

        // Bell qubit display (two spheres via EstX/EstY/EstZ bindings)
        [ObservableProperty] private double bellQ1X;
        [ObservableProperty] private double bellQ1Y;
        [ObservableProperty] private double bellQ1Z = 1;

        [ObservableProperty] private double bellQ2X;
        [ObservableProperty] private double bellQ2Y;
        [ObservableProperty] private double bellQ2Z = 1;

        // ===== Teleportation UI text =====
        [ObservableProperty] private string teleportQ0Line = "q0 (message): -";
        [ObservableProperty] private string teleportQ1Line = "q1 (Alice): -";
        [ObservableProperty] private string teleportQ2Line = "q2 (Bob): -";

        [ObservableProperty] private string teleportAfterHLine = "After Hadamard on q1: -";
        [ObservableProperty] private string teleportBellPairLine = "Bell pair (q1,q2): -";
        [ObservableProperty] private string teleportBellMeasLine = "Bell measurement: -";
        [ObservableProperty] private string teleportClassicalBitsLine = "Classical bits (m0,m1): -";
        [ObservableProperty] private string teleportCorrectionLine = "Bob's correction: -";
        [ObservableProperty] private string teleportFinalLine = "Bob's final state: -";

        // we can write by Observable property as well
        private string _qubitState = "|0⟩";
        public string QubitState
        {
            get => _qubitState;
            set
            {
                if (SetProperty(ref _qubitState, value))
                    OnPropertyChanged(nameof(MathDisplay));
            }
        }

        // Return the result of Qubitstate
        public string MathDisplay => QubitState switch
        {
            "|0⟩" => "|0⟩ = (1, 0)",
            "|1⟩" => "|1⟩ = (0, 1)",
            "|+⟩" => "|+⟩ = 1/√2 (|0⟩ + |1⟩)",
            "|-⟩" => "|−⟩ = 1/√2 (|0⟩ − |1⟩)",
            _ => QubitState
        };

        public MainViewModel()
        {
            QubitState = "|0⟩";
        }

        [RelayCommand]
        private void SetZero()
        {
            init = Result.Zero;
            Alpha = new Complex(1, 0);
            Beta = new Complex(0, 0);
            QubitState = "|0⟩";
        }

        [RelayCommand]
        private void SetOne()
        {
            init = Result.One;
            Alpha = new Complex(0, 0);
            Beta = new Complex(1, 0);
            QubitState = "|1⟩";
        }

        [RelayCommand]
        private async Task SetPlus()
        {
            var (x, y, z) = await _quantum.HadamardBlochAsync(init, shots: 2000);

            var (a, b) = QuantumService.BlochToState(x, y, z);

            Alpha = a;
            Beta = b;

            QubitState = (init == Result.Zero) ? "|+⟩" : "|-⟩";
        }

        [RelayCommand]
        private async Task ApplyHadamardToZero()
        {
            // Ideal (exact) -> ORANGE
            double s = 1.0 / Math.Sqrt(2.0);
            Alpha = new Complex(s, 0);
            Beta = new Complex(s, 0);
            QubitState = "|+⟩";

            // Estimated (shots) -> CYAN
            var (x, y, z) = await _quantum.HadamardBlochAsync(Result.Zero, shots: 50);
            EstX = x;
            EstY = y;
            EstZ = z;
        }

        [RelayCommand]
        private async Task ApplyHadamardToOne()
        {
            // Estimated from Q#
            var (x, y, z) = await _quantum.HadamardBlochAsync(Result.One, shots: 2000);
            EstX = x;
            EstY = y;
            EstZ = z;

            var (a, b) = QuantumService.BlochToState(x, y, z);
            Alpha = a;
            Beta = b;

            QubitState = "|-⟩";
        }

        [RelayCommand]
        private void SetMinus()
        {
            double s = 1.0 / Math.Sqrt(2.0);
            Alpha = new Complex(s, 0);
            Beta = new Complex(-s, 0);
            QubitState = "|-⟩";
        }

        [RelayCommand]
        private void ApplyX()
        {
            // X gate: swap amplitudes
            (Alpha, Beta) = (Beta, Alpha);
            QubitState = "X(|ψ⟩)";
        }

        // ===== Teleportation commands =====

        [RelayCommand]
        private void TeleportHOnQ1()
        {
            TeleportAfterHLine = "After Hadamard on q1: done";
        }

        [RelayCommand]
        private void TeleportEntangle()
        {
            TeleportBellPairLine = "Bell pair (q1,q2): created";
        }

        [RelayCommand]
        private async Task TeleportRun()
        {
            // Map ComboBox value to Result for Q#
            var initRes = TeleportInitState == "|1⟩" ? Result.One : Result.Zero;

            // Call Q#
            var (m0, m1, bobZ) = await _quantum.RunTeleportationAsync(initRes);

            TeleportQ0Line = $"q0 (message): {TeleportInitState}";
            TeleportQ1Line = "q1 (Alice): (measured)";
            TeleportQ2Line = "q2 (Bob): (corrected)";

            TeleportBellMeasLine = $"Bell measurement: m0={m0}, m1={m1}";
            TeleportClassicalBitsLine =
                $"Classical bits (m0,m1): ({(m0 == Result.One ? 1 : 0)},{(m1 == Result.One ? 1 : 0)})";

            // Explain correction
            string corr = "";
            if (m1 == Result.One) corr += "X ";
            if (m0 == Result.One) corr += "Z ";
            TeleportCorrectionLine = $"Bob's correction: {(string.IsNullOrWhiteSpace(corr) ? "none" : corr.Trim())}";

            TeleportFinalLine = $"Bob's final (Z measure): {bobZ}";
        }

        [RelayCommand]
        private void TeleportShowCorrection()
        {
            TeleportCorrectionLine = "Bob's correction rule: apply X if m1=1, apply Z if m0=1";
        }

        // ===== Bell stepper =====

        [RelayCommand]
        private async Task RunBellStep(int step)
        {
            BellStep = step;

            var (measured, r1, r2) = await _quantum.RunBellStepAsync(BellApplyX, step);

            System.Diagnostics.Debug.WriteLine($"Bell step={step} measured={measured} r1={r1} r2={r2}");
            BellMeasured = measured;

            switch (step)
            {
                case 0:
                    SetBellQubits(0, 0, +1, 0, 0, +1);
                    BellResultText = "|00⟩";
                    break;

                case 1:
                    if (BellApplyX) SetBellQubits(0, 0, -1, 0, 0, +1);
                    else SetBellQubits(0, 0, +1, 0, 0, +1);
                    BellResultText = BellApplyX ? "X on q1" : "No X";
                    break;

                case 2:
                    if (BellApplyX) SetBellQubits(-1, 0, 0, 0, 0, +1);
                    else SetBellQubits(0, 0, 0, 0, 0, +0);
                    BellResultText = "After H on q1";
                    break;

                case 3:
                    SetBellQubits(1, 0, 0, 0, 0, 1);
                    BellResultText = "After CNOT (entangled)";
                    break;

                case 4:
                    if (measured)
                    {
                        double z1 = (r1 == Result.Zero) ? +1 : -1;
                        double z2 = (r2 == Result.Zero) ? +1 : -1;
                        SetBellQubits(0, 0, z1, 0, 0, z2);
                        BellResultText = $"Measured: q1={r1}, q2={r2}";
                    }
                    break;
            }
        }

        private void SetBellQubits(
            double q1x, double q1y, double q1z,
            double q2x, double q2y, double q2z)
        {
            BellQ1X = q1x; BellQ1Y = q1y; BellQ1Z = q1z;
            BellQ2X = q2x; BellQ2Y = q2y; BellQ2Z = q2z;
        }
    }
}

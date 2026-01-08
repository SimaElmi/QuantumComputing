using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Quantum.Simulation.Core;
using Microsoft.Quantum.Simulation.Simulators;
using HelixToolkit.Wpf;
//sing QuantumLogic;


namespace QuantumComputing.Services
{
    public sealed class QuantumService : IDisposable
    {
        private readonly QuantumSimulator _sim = new QuantumSimulator();

        // QuantumSimulator is NOT thread-safe. This ensures only one Q# call at a time.
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1); //only one can be run at time

        public void Dispose()
        {
            _sim.Dispose();
            _gate.Dispose();
        }

        /// <summary>
        /// Estimate Bloch vector (x,y,z) after preparing |init> then applying H,
        /// by measuring many shots in X/Y/Z basis.
        /// </summary>
        public async Task<(double x, double y, double z)> HadamardBlochAsync(Result init, int shots = 50)
        {
            double x = await EstimateExpectationAsync(init, Pauli.PauliX, shots);
            double y = await EstimateExpectationAsync(init, Pauli.PauliY, shots);
            double z = await EstimateExpectationAsync(init, Pauli.PauliZ, shots);
            return (x, y, z);
        }

        private async Task<double> EstimateExpectationAsync(Result init, Pauli basis, int shots)
        {
            int zeros = 0;

            await _gate.WaitAsync();
            try
            {
                for (int i = 0; i < shots; i++)
                {
                    var r = await global::QuantumLogic.HadamardThenMeasure.Run(_sim, init, basis);

                    if (r == Result.Zero) zeros++;
                }
            }
            finally
            {
                _gate.Release();
            }
            //Pauli measurements (X, Y, Z) have outcomes called eigenvalues
            int ones = shots - zeros;
            double expectation = (zeros - ones) / (double)shots;

            Debug.WriteLine($"shots={shots} init={init} basis={basis}");
            Debug.WriteLine($"zeros={zeros} ones={ones}");
            Debug.WriteLine($"expectation={expectation}");

            return expectation;
        }
        //one average and running 2000 times
        //one run,one result
        public async Task<Result> SafeRunOnce(Result init, Pauli basis)
        {
            await _gate.WaitAsync();
            try
            {
                return await QuantumLogic.HadamardThenMeasure.Run(_sim, init, basis);
            }
            finally
            {
                _gate.Release();
            }
        }

        // Convert Bloch (x,y,z) -> (alpha,beta)
        public static (Complex alpha, Complex beta) BlochToState(double x, double y, double z)
        {
            x = Clamp(x, -1, 1);
            y = Clamp(y, -1, 1);
            z = Clamp(z, -1, 1);

            double norm = Math.Sqrt(x * x + y * y + z * z);
            if (norm > 1e-9)
            {
                x /= norm;
                y /= norm;
                z /= norm;
            }

            double theta = Math.Acos(z);
            double phi = Math.Atan2(y, x);

            double ct = Math.Cos(theta / 2.0);
            double st = Math.Sin(theta / 2.0);

            Complex alpha = new Complex(ct, 0);
            Complex beta = new Complex(st * Math.Cos(phi), st * Math.Sin(phi));

            return (alpha, beta);
        }
        // result of x,y,z should be between 1&-1
        private static double Clamp(double v, double lo, double hi)
            => v < lo ? lo : (v > hi ? hi : v);
       /* double Fix(double v)
        {
            if (v < -1)
                return -1;

            if (v > 1)
                return 1;

            return v;
        }*/


        //Bell sate sun
        public async Task<(bool measured, Result r1, Result r2)> RunBellStepAsync(bool applyX, int step)
        {
            await _gate.WaitAsync();
            try
            {
                //calling q#
                var (measured, r1, r2) = await global::QuantumLogic.RunBellStep.Run(_sim, applyX, step);

                return (measured, r1, r2);
            }
            finally
            {
                _gate.Release();
            }
        }
        public async Task<(Result m0, Result m1, Result bobZ)> RunTeleportationAsync(Result init)
        {
            await _gate.WaitAsync();
            try
            {
                var (m0, m1, bobZ) = await global::QuantumLogic.RunTeleportation.Run(_sim, init);
                return (m0, m1, bobZ);
            }
            finally
            {
                _gate.Release();
            }
        }

    }
}

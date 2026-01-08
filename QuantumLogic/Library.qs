

namespace QuantumLogic{
    open Microsoft.Quantum.Intrinsic;
    open Microsoft.Quantum.Canon;

    // ------------------------------------------------------------
    // for Single-qubit: prepare |0⟩ or |1⟩, apply H, measure in basis
    // ------------------------------------------------------------
   operation HadamardThenMeasure(init : Result, basis : Pauli) : Result
 {

        use q = Qubit();

        // Prepare initial computational basis state
        if (init == One) {
            X(q);
        }

        // Apply Hadamard
        H(q);

        // Rotate requested basis into Z, then measure with M
        // X basis: H then M
        // Y basis: S† then H then M
        // Z basis: M directly
        if (basis == PauliX) {
            H(q);

        } elif (basis == PauliY) {
        //S†∣0⟩=∣0⟩
        //S†∣1⟩=−i∣1⟩
            Adjoint S(q);
            H(q);
        } else {
            // PauliZ: do nothing
        }

        let r = M(q);
        Reset(q);
        return r;
    }

    // ------------------------------------------------------------
    // 2) Two-qubit Bell experiment step-by-step
    // step:
    // 0 = only prepare (|0⟩|0⟩)
    // 1 = after X on q1 so it goes on one position
    // 2 = after H on q1
    // 3 = after CNOT (q1 -> q2)
    // 4 = measure (Z-basis)
    // returns: (measured?, r1, r2)
    // ------------------------------------------------------------
    operation RunBellStep(applyX : Bool, step : Int) : (Bool, Result, Result) {
        use q1 = Qubit();
        use q2 = Qubit();

        mutable measured = false;
        mutable r1 = Zero;
        mutable r2 = Zero;

        // Optional X on q1 (only when step >= 1)
        if (applyX and step >= 1) {
            X(q1);
        }

        // H on q1 (step >= 2)
        if (step >= 2) {
            H(q1);
        }

        // CNOT q1 -> q2 (step >= 3)
        if (step >= 3) {
            CNOT(q1, q2);
        }

        // Measure both qubits in Z basis (step >= 4)
        if (step >= 4) {
            set r1 = M(q1);
            set r2 = M(q2);
            set measured = true;
        }

        ResetAll([q1, q2]);
        return (measured, r1, r2);
    }

    //  circuit (X? -> H -> CNOT) then measures

   operation RunTeleportation(init : Result) : (Result, Result, Result) {
    use q0 = Qubit(); // message
    use q1 = Qubit(); // Alice
    use q2 = Qubit(); // Bob

    // Prepare |0> or |1>
    if (init == One) {
        X(q0);
    }

    // Create Bell pair between q1 and q2
    H(q1);
    CNOT(q1, q2);

    // Bell measurement on (q0,q1)
    CNOT(q0, q1);
    H(q0);

    let m0 = M(q0);
    let m1 = M(q1);

    // Bob correction
    if (m1 == One) { X(q2); }
    if (m0 == One) { Z(q2); }

    // Measure Bob in Z (just to output something)
    let bobZ = M(q2);

    ResetAll([q0, q1, q2]);
    return (m0, m1, bobZ);
}

}

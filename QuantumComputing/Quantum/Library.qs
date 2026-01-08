namespace QuantumLogic {
    open Microsoft.Quantum.Intrinsic;
    open Microsoft.Quantum.Measurement;
   
    
    // Bell State Test
    
    operation BellTest(myValue : Result) : (Result, Result) {

        use q1 = Qubit();
        use q2 = Qubit();

        // Prepare q1 in |0⟩ or |1⟩

        if (myValue == One) {
            X(q1);
        }

        // Create Bell pair

        H(q1);
        CNOT(q1, q2);

        // Measure
        let r1 = M(q1);
        let r2 = M(q2);

        // Q# requires resetting qubits to |0⟩ before releasing them

        if (r1 == One) { X(q1); }
        if (r2 == One) { X(q2); }

        Reset(q1);
        Reset(q2);

        return (r1, r2);
    }

    // *********************************************************

    // Quantum Teleportation AND Alice-Bob Communication Protocol
    // *********************************************************
    // Returns m0, m1, m2 as classical bits
    

    operation Teleport(myValue : Result) : (Result, Result, Result) {

        use q0 = Qubit();     //  message from Alce
        use q1 = Qubit();     // Alice's entangled partner
        use q2 = Qubit();                        // Bob 

        // Prepare input |0⟩ or |1⟩

        if (myValue == One) {
            X(q0);           //flip to |1⟩
        }

        //  Create Bell pair between q1 and q2

        H(q1);
        CNOT(q1, q2);

        //  Alice Bell-measures (q0, q1)

        CNOT(q0, q1);
        H(q0);

        let m0 = M(q0);
        let m1 = M(q1);


        //  Bob's output state
        
// Bob’s correction depends on Alice’s classical bits (m0, m1)
//  m1 → X correction
//  m0 → Z correction



if (m0 == Zero && m1 == Zero) {

// when : Alice measured (0,0)
    // any correction needed
    
    
    //  Operation: I 
}

elif (m0 == Zero && m1 == One) {
   
    // apply X
    X(q2);
}

elif (m0 == One && m1 == Zero) {
    
    // Apply Z
    Z(q2);
}

elif (m0 == One && m1 == One) {
    

    // Apply X then Z
    X(q2);
    Z(q2);
}

        let m2 = M(q2);

        // reset all qubits because Q# requires it

        if (m0 == One) { X(q0); }
        if (m1 == One) { X(q1); }
        if (m2 == One) { X(q2); }

        Reset(q0);
        Reset(q1);
        Reset(q2);

        return (m0, m1, m2);
    }
}

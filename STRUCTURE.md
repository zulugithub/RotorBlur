# control.cs
**Rotor (Mainrotor)**

```mermaid
graph TD
    Root["<b>control.cs</b>"] --> MainRotor["Rotor (Mainrotor)"]
    Root --> TailRotor["Rotor (Tailrotor or 2x mainrotor)"]

    MainRotor --> Blades["<b>Blades</b>"]
    MainRotor --> Hub["<b>Hub</b>"]
    TailRotor --> TR_Dots1["..."]
    TailRotor --> TR_Dots2["..."]

    Blades --> B_3D["3d Geometry<br/><span style='color:red'>rpm<br/>flapping A<br/>flapping B<br/>cone<br/>AoA</span>"]
    Blades --> B_Bound["bound<br/><span style='color:red'>rpm<br/>flapping A<br/>flapping B<br/>cone<br/>AoA</span>"]

    B_3D --> B_3D_K["with kinematics"]
    B_3D --> B_3D_NK["without kinematics"]

    B_Bound --> B_B_K["with kinematics"]
    B_Bound --> B_B_NK["without kinematics"]

    Hub --> H_3D["3d Geometry"]
    Hub --> H_Bound["bound<br/><span style='color:red'>rpm</span>"]

    H_3D --> H_3D_K["with kinematics"]
    H_3D --> H_3D_NK["without kinematics<br/><span style='color:red'>rpm</span>"]

    H_Bound --> H_B_K["with kinematics"]
    H_Bound --> H_B_NK["without kinematics<br/><span style='color:red'>rpm</span>"]

```

#asd

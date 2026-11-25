"""Compile the local view adapter against the installed editor's actual Unity API."""
from pathlib import Path
import subprocess
import tempfile

root=Path(__file__).resolve().parents[2]
unity=Path("/Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/Resources/Scripting")
with tempfile.TemporaryDirectory() as name:
    tmp=Path(name)
    # Motion is independently accepted; only its public signature is needed for TableData.
    stub=tmp/"Contract.cs"
    stub.write_text("public sealed class Motion {public Motion(int[][][] cells,int[][] axes){}}")
    modules=unity/"Managed/UnityEngine"
    refs=[*modules.glob("*.dll"),unity/"MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll"]
    subprocess.run(["mcs","-target:library","-out:"+str(tmp/"View.dll"),*["-r:"+str(r) for r in refs],
                    str(stub),str(root/"Game/Assets/Scripts/TableData.cs"),
                    str(root/"Game/Assets/Scripts/StudioArt.cs"),"StudioView.cs"],check=True)
    # Confirm that integration may call every public entry point with the agreed types.
    if "verify" in __import__("sys").argv:
        api=tmp/"Caller.cs"
        api.write_text("""using UnityEngine;
class Caller {public static void Check(StudioView v,TableData t, Vector2 p){v.Create(t);v.ResetView();
v.Orbit(p);int i=v.Pick(p);var a=v.AxisPixels(i);v.Place(i,Vector3.zero,false);v.Highlight(i);
Camera c=v.Lens;Transform part=v.Piece(i);}}""")
        subprocess.run(["mcs","-target:library","-out:"+str(tmp/"Caller.dll"),"-r:"+str(tmp/"View.dll"),
                        *["-r:"+str(r) for r in refs],str(api)],check=True)

"""Run the offline Steam room simulation with the bundled .NET runtime."""
from pathlib import Path
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
runtime = root / "runtime/MelonLoader/Dependencies/dotnet/dotnet.exe"
checks = root / "Checks/bin/Release/net6.0/FrostBound.IntegrationTests.dll"
if not runtime.is_file() or not checks.is_file():
    sys.exit("Prepare runtime and build Checks as described in BUILD.txt.")
sys.exit(subprocess.call([str(runtime), str(checks), "steam"], cwd=root))

"""Exercise a local .NET job with a real failing control, empty selection and lost artifact."""
import os
from pathlib import Path
import subprocess
import tempfile
import xml.etree.ElementTree as ET


def main():
    project = Path(__file__).resolve().parent / "checks" / "Studio.Tests.csproj"
    root = Path(tempfile.mkdtemp(prefix="studio-jobs-"))
    print("Evidence", root, flush=True)
    subprocess.run(["dotnet", "build", str(project)], check=True)
    for condition in ("green", "red", "empty", "missing"):
        folder = root / condition
        folder.mkdir()
        location = folder / "result.trx"
        command = ["dotnet", "test", str(project), "--no-build", "--results-directory", str(folder),
                   "--filter", "Name=" + ("NoSuchCase" if condition == "empty" else "Charging")]
        if condition != "missing":
            command.extend(["--logger", "trx;LogFileName=result.trx"])
        run = subprocess.run(command, env={**os.environ, "STUDIO_MUTANT": str(int(condition == "red"))},
                             stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
        (folder / "runner.log").write_text(run.stdout, encoding="utf-8")
        if location.exists():
            outcomes = ET.parse(location).findall(".//{*}UnitTestResult")
            if any(row.get("testName") != "Charging" for row in outcomes):
                raise ValueError("Unexpected selection")
            observed = [row.get("outcome") for row in outcomes]
        else:
            observed = None
        print(condition, run.returncode, observed)
        expected = {"green": ["Passed"], "red": ["Failed"], "empty": [], "missing": None}
        if observed != expected[condition] or (run.returncode != 0) != (condition == "red"):
            raise RuntimeError(f"Unexpected evidence in {folder}")
        if condition == "red" and "exact threshold" not in location.read_text(encoding="utf-8"):
            raise RuntimeError("Failure did not detect the intended mutation")


if __name__ == "__main__":
    main()

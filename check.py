"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True, timeout=20)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

assert report["outsideTolerance"] == 1
assert report["results"][0]["deviationCents"] == 1.955
assert report["results"][0]["comparison"] == "higher"
assert report["results"][1]["measuredCents"] == -1200 and report["results"][1]["deviationCents"] == 0
assert report["results"][2]["deviationCents"] < -5 and not report["results"][2]["withinTolerance"]
assert variant({"toleranceCents": 0, "pairs": [sample["pairs"][1]]})["outsideTolerance"] == 0
assert variant({"pairs": [{**sample["pairs"][0], "fromHz": 0}]}, 2)
assert variant({"pairs": [sample["pairs"][0]] * 2}, 2)
print("Sample, edge case and invalid input checks passed.")

root = Path(__file__).resolve().parent
with TemporaryDirectory() as directory:
    path = Path(directory) / "case.json"
    data = json.loads((root / "sample.json").read_text(encoding="utf-8"))
    data.update({'pairs': [{'label': 'octave', 'fromHz': 440, 'toHz': 880, 'expectedSemitones': 11}]})
    path.write_text(json.dumps(data), encoding="utf-8")
    args = ['dotnet', 'bin/Release/net8.0/App.dll'] + [str(path)]
    actual = json.loads(subprocess.check_output(args, cwd=root, timeout=30))
    assert actual["maximumDeviationCents"] == 100, actual
    path.write_text("{" + json.dumps(next(iter(data))) + ":-1," + json.dumps(data)[1:], encoding="utf-8")
    duplicate = subprocess.run(args, cwd=root, capture_output=True, timeout=30)
    assert duplicate.returncode == 2 and b"Duplicate field" in duplicate.stderr, duplicate

    data["pairs"] = [dict(label="Tiny", fromHz=440, toHz=440.000001, expectedSemitones=0)]
    path.write_text(json.dumps(data), encoding="utf-8")
    pair = json.loads(subprocess.check_output(args, cwd=root, timeout=30))["results"][0]
    assert pair["deviationCents"] == 0 and pair["rawDeviationCents"] > 0 and pair["comparison"] == "higher"
    data.update({'toleranceCents': -1})
    path.write_text(json.dumps(data), encoding="utf-8")
    bad = subprocess.run(args, cwd=root, capture_output=True, timeout=30)
    assert bad.returncode == 2 and bad.stderr and not bad.stdout, bad
print("maximumDeviationCents and input validation passed.")

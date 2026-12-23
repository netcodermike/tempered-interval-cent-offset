# Tempered Interval Cent Offset

Compare synthetic measured intervals with equal temperament and show signed cent deviations by pair.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

Supply pairs of positive frequencies and the expected signed number of semitones. A downward interval uses a negative number. The measured interval in cents is 1200 times the base-2 logarithm of the frequency ratio. The equal-tempered target is 100 cents per semitone.

The signed difference compares the measured interval with that target. Set toleranceCents to compare its magnitude against a threshold. The default is 5 cents.
## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.

## Report field `maximumDeviationCents`

Largest absolute deviation in cents at display precision. Null for no intervals. Direction and tolerance use unrounded values. Each pair includes `rawDeviationCents` to explain differences that round to zero in the display.

Every JSON object must have unique field names, including nested records.

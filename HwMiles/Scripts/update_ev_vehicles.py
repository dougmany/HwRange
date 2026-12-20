import csv
import gzip
import io
import json
import urllib.error
import urllib.request
import zipfile
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
LOCAL_SEED_GZ = REPO_ROOT / "HwMiles" / "Scripts" / "vehicles_seed.csv.gz"
OUT_PATH = REPO_ROOT / "HwMiles" / "wwwroot" / "evVehicles.json"

LIVE_URL = "https://www.fueleconomy.gov/feg/epadata/vehicles.csv.zip"

OUTPUT_FIELDS = (
    "id",
    "year",
    "make",
    "model",
    "drive",
    "trany",
    "VClass",
    "atvType",
    "fuelType",
    "cityE",
    "combE",
    "highwayE",
    "range",
    "rangeCity",
    "rangeHwy",
    "rangeHwyA",
)

EV_TYPES = {"EV", "Plug-in Hybrid"}


def fetch_csv_text():
    try:
        req = urllib.request.Request(LIVE_URL, headers={"User-Agent": "HwRange-Updater/1.0"})
        with urllib.request.urlopen(req, timeout=30) as resp:
            raw = resp.read()
            with zipfile.ZipFile(io.BytesIO(raw)) as zf:
                csv_names = [name for name in zf.namelist() if name.lower().endswith(".csv")]
                if not csv_names:
                    raise ValueError("EPA zip contained no CSV file")
                return zf.read(csv_names[0]).decode("utf-8-sig", errors="replace")
    except (
        OSError,
        urllib.error.URLError,
        TimeoutError,
        zipfile.BadZipFile,
        zipfile.LargeZipFile,
        KeyError,
        RuntimeError,
        ValueError,
    ) as e:
        print(f"Live EPA zip unavailable ({e}); using local seed {LOCAL_SEED_GZ.name}")
        with gzip.open(LOCAL_SEED_GZ, "rt", encoding="utf-8-sig", errors="replace") as f:
            return f.read()


def parse_float(value):
    try:
        return float(value)
    except (TypeError, ValueError):
        return 0.0


def convert_row(row):
    atv_type = row["atvType"]
    is_plugin_hybrid = atv_type == "Plug-in Hybrid"

    values = {
        "id": parse_float(row["id"]),
        "year": int(parse_float(row["year"])),
        "make": row["make"],
        "model": row["model"],
        "drive": row["drive"],
        "trany": row["trany"],
        "VClass": row["VClass"],
        "atvType": atv_type,
        "fuelType": row["fuelType"],
        "cityE": parse_float(row["cityE"]),
        "combE": parse_float(row["combE"]),
        "highwayE": parse_float(row["highwayE"]),
        "range": 0.0 if is_plugin_hybrid else parse_float(row["range"]),
        "rangeCity": 0.0 if is_plugin_hybrid else parse_float(row["rangeCity"]),
        "rangeHwy": 0.0 if is_plugin_hybrid else parse_float(row["rangeHwy"]),
        "rangeHwyA": parse_float(row["rangeA"]),
    }
    return {field: values[field] for field in OUTPUT_FIELDS}


def main():
    csv_text = fetch_csv_text()
    reader = csv.DictReader(io.StringIO(csv_text))
    vehicles = [convert_row(row) for row in reader if row["atvType"] in EV_TYPES]

    OUT_PATH.write_text(
        json.dumps(vehicles, ensure_ascii=False, separators=(",", ":")),
        encoding="utf-8",
    )
    print(f"Wrote {len(vehicles)} vehicles to {OUT_PATH}")


if __name__ == "__main__":
    main()
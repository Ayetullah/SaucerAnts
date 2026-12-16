"""Print a Markdown summary from the isolated campaign run."""
import csv
import sys
from collections import defaultdict
from pathlib import Path


def main(output):
    profiles = defaultdict(list)
    with (output / "campaign.tsv").open(newline="") as stream:
        for row in csv.DictReader(stream, delimiter="\t"):
            profiles[row["profile"]].append(row)

    print("| Profil | Kazanılan bölüm | Hamle | En yüksek eşzamanlı sevk |")
    print("|---|---:|---:|---:|")
    for name, rows in profiles.items():
        won = sum(row["outcome"] == "Won" for row in rows)
        moves = sum(int(row["moves"]) for row in rows)
        flights = max(int(row["peak_flights"]) for row in rows)
        print(f"| {name} | {won} | {moves} | {flights} |")

    rows = [row for group in profiles.values() for row in group]
    if not rows:
        return
    slowest = max(rows, key=lambda row: float(row["gap_after_tap"]))
    print()
    print(f"En uzun dokunuş → ilk yükün tamamen yenmesi: {slowest['gap_after_tap']} oyun saniyesi "
          f"(Bölüm {slowest['level']}, {slowest['profile']}).")
    print("Oyun süresi simülasyon zamanıdır. İnsan tepki süresini veya cihaz performansını ölçmez.")

    with (output / "retries.tsv").open(newline="") as stream:
        retries = list(csv.DictReader(stream, delimiter="\t"))
    print(f"\nKazanılan bölüm koşusu: {sum(row['outcome'] == 'Won' for row in rows)}. "
          f"Yeniden deneme: {len(retries)}.")
    for retry in retries:
        print(f"- {retry['profile']}, Bölüm {retry['level']}, {retry['moves']} hamle: {retry['outcome']}")


if __name__ == "__main__":
    main(Path(sys.argv[1]))

"""One function that does everything. Keep this file: it shows what the program did before."""

import csv


def run(path, day):
    f = open(path, encoding="utf-8")
    text = "BILLS\n"
    sum_all = 0
    for row in csv.DictReader(f):
        total = 0
        count = 0
        for item in row["items"].split(";"):
            p = item.split(":")
            total = total + int(p[1]) * int(p[2])
            count = count + int(p[2])
        off = 0
        if row["kind"] == "member":
            off = off + total * 5 // 100
        if count >= 10:
            off = off + 300
        if day == "monday" and total >= 10000:
            off = off + 1000
        if off > total // 2:
            off = total // 2
        pay = total - off
        text = text + f"{row['id']} {row['customer']}: {total / 100:.2f} - {off / 100:.2f} = {pay / 100:.2f}\n"
        sum_all = sum_all + pay
        if pay > 5000:
            print("MAIL", row["customer"], f"Your bill: {pay / 100:.2f}")
    text = text + f"SUM {sum_all / 100:.2f}\n"
    f.close()
    return text


if __name__ == "__main__":
    print(run("orders.csv", "monday"))

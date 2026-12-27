"""A sales report that is correct and slow. Usage: python report.py [number of rows]"""

import random
import sys
import time
import unicodedata
from contextlib import contextmanager


def normalize(name):
    """Bring a city name into one form. This function is slow on purpose and stays as it is."""
    text = unicodedata.normalize("NFKD", name)
    for _ in range(30):
        text = "".join(c for c in text if not unicodedata.combining(c)).casefold().strip()
    return text


def make_rows(count, seed=1):
    """Rows (city, customer number, cents) in random order."""
    rnd = random.Random(seed)
    cities = [f"{start}{middle}{end}" for start in ("Mün", "Łó", "São ", "Bre", "Göte") for middle in ("cha", "de", "Pau", "bo") for end in ("n", "lo", "rg ")]
    return [(rnd.choice(cities), rnd.randrange(count // 4 + 1), rnd.randrange(100, 9999)) for _ in range(count)]


def build_report(rows):
    """Return lines for each city, highest sales first: "city;sales in cents;different customers;median in cents".

    The median of an even number of values is the lower one of the two in the middle.
    """
    # lab:begin Repair one hot spot at a time, guided by the profile. The result must stay the same.
    # lab:give cities = []
    # lab:give for city, _, _ in rows:
    # lab:give     if normalize(city) not in cities:
    # lab:give         cities.append(normalize(city))
    # lab:give result = []
    # lab:give for city in cities:
    # lab:give     total, customers, values = 0, [], []
    # lab:give     for name, customer, cents in rows:
    # lab:give         if normalize(name) == city:
    # lab:give             total += cents
    # lab:give             if customer not in customers:
    # lab:give                 customers.append(customer)
    # lab:give             values.append(cents)
    # lab:give             values.sort()
    # lab:give     result.append((city, total, len(customers), values[(len(values) - 1) // 2]))
    # lab:give result.sort(key=lambda row: (-row[1], row[0]))
    # lab:give text = ""
    # lab:give for city, total, customers, median in result:
    # lab:give     text += f"{city};{total};{customers};{median}\n"
    # lab:give return text.splitlines()
    names, groups = {}, {}
    for name, customer, cents in rows:
        if name not in names:
            names[name] = normalize(name)
        customers, values = groups.setdefault(names[name], (set(), []))
        customers.add(customer)
        values.append(cents)
    result = []
    for city, (customers, values) in groups.items():
        values.sort()
        result.append((-sum(values), city, len(customers), values[(len(values) - 1) // 2]))
    return [f"{city};{-total};{customers};{median}" for total, city, customers, median in sorted(result)]
    # lab:end


def best_of(function, repeat=5, clock=time.perf_counter):
    """Call the function several times and return the shortest time."""
    # lab:begin
    times = []
    for _ in range(repeat):
        start = clock()
        function()
        times.append(clock() - start)
    return min(times)
    # lab:end


class Calls:
    count = 0


@contextmanager
def count_calls(module, name):
    """with count_calls(report, "normalize") as calls: ... counts in calls.count. Afterwards the original is back."""
    # lab:begin getattr and setattr read and replace the function. Restore it in finally.
    # lab:give yield Calls()
    calls, original = Calls(), getattr(module, name)

    def counting(*args, **kwargs):
        calls.count += 1
        return original(*args, **kwargs)

    setattr(module, name, counting)
    try:
        yield calls
    finally:
        setattr(module, name, original)
    # lab:end


if __name__ == "__main__":
    rows = make_rows(int(sys.argv[1]) if len(sys.argv) > 1 else 1000)
    begin = time.perf_counter()
    lines = build_report(rows)
    print("\n".join(lines[:5]))
    print(f"{len(rows)} rows in {time.perf_counter() - begin:.2f} s")

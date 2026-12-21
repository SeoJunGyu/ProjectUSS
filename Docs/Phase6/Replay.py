"""Independent replay of the v7 demonstration formula with v8 spirit prices."""
from pathlib import Path
import json
import random

here = Path(__file__).resolve().parent
table = json.loads((here.parents[1]/"Assets/AfterRiver/Resources/FirstShift/Ferry.json").read_text(encoding="utf-8-sig"))
base = [x["base"] for x in table["spirits"]]
bonus = [x["percent"] for x in table["charms"]]


def price(a, bag, turn, pay, day, extra):
    m = len(a)
    k = [i % 3 for i in a]
    counts = [k.count(i) for i in range(3)]
    chain = any(k[i-2] == k[i-1] == k[i] for i in range(2, m))
    mix = all(counts)
    n = m + extra
    due = table["quotas"][day - 1]
    values = [base[i] for i in a]
    income = sum(values)
    for j, spirit in enumerate(a):
        if spirit == 0 and j == 0 or spirit == 1 and j == m-1 or spirit == 2 and j == 1 or 3 <= spirit < 6 and counts[spirit % 3] >= 2:
            income += 1
        if spirit == 6 and chain or spirit == 7 and mix or spirit == 8 and m == 4:
            income += 2
    flags = [*(v >= 2 for v in counts), m > 1 and k[0] == k[-1], mix, chain, m == 4,
             len(set(a)) >= 4, m == 3, m >= 3 and all(x != y for x, y in zip(k, k[1:])),
             m >= 2 and k[0] == k[1], len(set(a)) < m, turn == 0, turn == 4, turn in (1, 3),
             pay*2 < due, pay >= due, 0 < due-pay <= 20, values.count(2) >= 2, values.count(4) >= 2,
             max(values) >= 6, n == m and n >= 4, n >= m+2, n >= 10]
    active = [i for i, item in enumerate(bag) if flags[item-1]]
    added = sum(bonus[bag[i]-1] for i in active)
    return income, added, sum(1 << i for i in active), income*(100+added)//100


with (here/"Cases.csv").open("w", encoding="utf-8") as out:
    print("seed,day,used,before,hand,slots,extraForCondition,subtotal,percent,lit,pay", file=out)
    for seed in range(1, 1001):
        r = random.Random(seed)
        day, turn = r.randint(1, 7), r.randrange(5)
        before = r.randint(0, 44*turn)
        hand = [r.randrange(12) for _ in range(r.randint(1, 4))]
        bag = r.sample(range(1,25), r.randint(4, 6))
        extra = r.choice([0,0,0,2,4,6,8])
        print(seed,day,turn,before," ".join(map(str,hand))," ".join(map(str,bag)),extra,
              *price(hand,bag,turn,before,day,extra),sep=",",file=out)

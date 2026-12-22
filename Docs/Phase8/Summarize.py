from pathlib import Path
from statistics import mean, median
from collections import Counter
import csv
import json
import shutil

root = Path(__file__).resolve().parents[2]
docs = root/'Docs/Phase8'
source = root/'Temp/Phase8Runs.csv'
shutil.copyfile(source, docs/'Runs.csv')
with source.open(encoding='utf-8-sig') as file:
    data = list(csv.DictReader(file))
items = json.loads((root/'Assets/AfterRiver/Resources/FirstShift/Ferry.json').read_text(encoding='utf-8-sig'))['charms']

out = ['# Phase 8 · 조합별 주회 비교', '',
       '시드 1~64를 각 조합에 한 번씩 적용해 총 192판을 계산했다. 게임의 실제 인양, 연쇄, 장비, 구매, 정산 규칙을 사용했다. 첫 인양은 고정 경로를 쓰고 이후에는 각 행에서 용량만큼 오른쪽으로 이을 수 있는 모든 구간을 검사해 예상 품삯이 가장 큰 구간을 골랐다. 동점이면 위쪽 왼쪽부터 고른다. 하루 다섯 번을 모두 사용했다.', '',
       '매일 장터에서 정한 순서의 장비를 최대 한 단계 강화하고, 그 뒤 우선순위에서 살 수 있는 물품 한 개를 구매했다. 잔액이 부족하면 강화를 다음 날 다시 시도한다. 진열 교체와 마개는 사용하지 않았다. 시드가 같아도 인양 결과에 따라 이후의 배치와 진열은 달라진다.', '',
       '| 조합 | 장비 순서 | 물품 우선순위 |','|---|---|---|',
       '| 연속 | 동심결 → 큰 박 → 동심결 → 큰 박 | 달그물 → 쌍생끈 → 먹빛 벼루 → 붉은 댕기 → 달빗 → 연지갑 |',
       '| 삼색 | 큰 박 → 삼색 댕기 → 삼색 댕기 → 큰 박 | 홍련등 → 금별패 → 오색실 → 은방울 → 나비 노리개 → 솔잎 |',
       '| 안전 | 큰 박 → 큰 박 → 동심결 → 삼색 댕기 | 솔잎 → 빈 부적 → 해시계 → 작은 주판 → 닭깃 → 저녁 등잔 |', '',
       '그날에 진입한 판만 평균에 포함했다. 목표 초과율은 당일 평균 품삯을 할당으로 나눈 뒤 1을 빼서 계산했다. 장터 후 잔액에는 강화와 구매 비용을 반영했다. 7일차에는 장터가 없다. 실패한 날에는 납부와 지출 없이 전날까지 남은 명전을 기록했다.', '']
for policy in ['연속','삼색','안전']:
    runs=[r for r in data if r['policy']==policy]
    final=[int(r['wallet']) for r in runs if r['day']=='7' and r['passed']=='1']
    counts=Counter(int(r['item']) for r in runs if r['item']!='0')
    print(policy,len(final),mean(final),median(final),min(final),max(final))
    out += [f'## {policy} 조합', '', f'완주 {len(final)}/64판. 완주 시 잔액은 평균 {mean(final):.1f}닢, 중앙값 {median(final):g}닢, 범위 {min(final)}~{max(final)}닢이었다.', '',
            '| 일차 | 진입 | 납부 성공 | 평균 품삯 | 할당 | 목표 초과율 | 장터 전 잔액 | 장터 후 잔액 |',
            '|---:|---:|---:|---:|---:|---:|---:|---:|']
    for day in range(1,8):
        rows=[r for r in runs if int(r['day'])==day]
        pay, quota, before, wallet=[mean(int(r[k]) for r in rows) for k in ('pay','quota','beforeShop','wallet')]
        passed=sum(int(r['passed']) for r in rows)
        out.append(f'| {day} | {len(rows)} | {passed} | {pay:.1f} | {quota} | {100*(pay/quota-1):+.1f}% | {before:.1f} | {wallet:.1f} |')
    out+=['', '구매 횟수는 '+', '.join(items[i-1]['name']+' '+str(count)+'회' for i,count in counts.most_common())+'였다.','']
out+=['## 해석과 다음 실험', '',
      '연속과 삼색은 5일차 장터 뒤에 이미 평균 100닢 이상을 남겼다. 두 조합 모두 4단계 구매 계획을 소진한 뒤에는 장비 구입이 멈춰 잔액 증가가 더 크게 나타난다. 안전 조합은 4일차부터 탈락하기 시작했다. 이 조건에서는 모든 조합의 할당을 올리면 안전 조합이 먼저 불리해진다.', '',
      '조합 안에서 구매 횟수는 정해 둔 우선순위와 물품이 진열되는 조건에 좌우된다. 실제 유저의 선호도나 전체 클리어 확률을 추정하는 자료로 쓰면 안 된다. 마개 개방이나 곡선 드래그, 추가 강화, 조기 납부를 사용할 때는 결과가 달라질 수 있다.', '',
      '기능 구현을 마친 뒤 같은 시드로 마개 개방과 추가 장비 강화를 포함해 다시 측정한다. 연쇄가 큰 조합에만 후반 명전 소비처를 추가하는 안과 추가 연쇄의 보상을 단계별로 조정하는 안을 분리해 시험한다. 현재 비용과 보상, 할당은 유지했다.', '',
      '[원자료](Runs.csv) · [계산 코드](../../Assets/Tests/Harvest/Editor/RunTests.cs) · [집계 코드](Summarize.py)']
(docs/'Balance.md').write_text('\n'.join(out)+'\n',encoding='utf-8')

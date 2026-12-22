"""Phase 10 CSV 원본의 표본 수와 순위를 검증한 뒤 보고서를 만든다."""
import csv
import math
import re
import statistics as stats
from pathlib import Path

root = Path(__file__).resolve().parents[2]
build = root / 'Builds/Phase10'
checks = build / 'Checks'


def pct(values, p=95):
    return sorted(values)[math.ceil(len(values) * p / 100) - 1]


def field(rows, name):
    return [row[name] for row in rows]


def load(n):
    name = 'weekPerf' + str(n)
    log = (build / (name + '.log')).read_text(encoding='utf-8', errors='replace')
    assert name+' failures=0' in log and '1920x1080 cap=120 vsync=0 seed=4' in log
    metrics = re.search(r'seen=(\d+) maxLateMs=([0-9.]+)', log)
    assert metrics and metrics[1] == '18'
    with (checks / (name + '.csv')).open(encoding='utf-8-sig') as source:
        data = [{k: float(v) for k, v in row.items()} for row in csv.DictReader(source)]
    assert sum(r['frameMs'] for r in data if r['phase']==1) >= 59950
    for part, count in enumerate((100,100,100,30,20,20), 1):
        assert [int(r['index']) for r in data if r['part']==part] == list(range(1,count+1))
    assert all(min(r['mainNs'], r['frameGC'], r['batchNs']) >= 0 for r in data)
    return data, float(metrics[2])


def render(runs):
    lines = ['# 강가 실측 결과', '',
        'Windows x64 개발 빌드 · Unity 6000.7.1f1 · 1920×1080 창 모드 · 수직 동기화 끔 · 120fps 제한',
        '', 'AMD Ryzen 9 7950X · NVIDIA GeForce RTX 4070 Ti SUPER · RAM 31,831MB · 난수 상태 4 · 5일차',
        '', '1~3회는 같은 빌드의 반복 측정이다. 4회는 저장 시각을 미리 준비하고, 인양 직후 안내와 화면 전환을 다듬은 뒤 동일한 조건에서 별도로 실행했다.', '',
        '## 프레임과 화면 갱신', '',
        '시간은 ms, 할당량은 프레임당 B다. P95는 표본을 오름차순으로 정렬한 뒤 95% 위치를 올림해 읽은 값이다. 60fps의 한 프레임 예산인 16.7ms를 기준으로 비교했다.',
        '', '| 회차 | 구간 | 프레임 수 | P95 | 최대 | 16.7ms 초과 | 메인 P95 | 강가 Update P95 | GC P95 | GC 최대 | UI 변경 P95 | 배치 P95 | 음원 최대 |',
        '|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|']
    for n,(data,_) in enumerate(runs,1):
        for phase,label in enumerate(['대기','인양','메뉴','저장'],1):
            rows=[r for r in data if r['phase']==phase]
            ms=field(rows,'frameMs')
            def p(key):return pct(field(rows,key))
            lines.append(f"| {n} | {label} | {len(ms)} | {pct(ms):.3f} | {max(ms):.3f} | {sum(t>16.7 for t in ms)} | {p('mainNs')/1e6:.3f} | {p('tickUs')/1000:.3f} | {p('frameGC'):.0f} | {max(field(rows,'frameGC')):.0f} | {p('vertices'):.0f} | {p('batchNs')/1e6:.3f} | {max(field(rows,'sources')):.0f} |")
    lines += ['', '## 작업별 비용', '',
        '셀은 1회 / 2회 / 3회 / 후속 4회 순서다. 각 작업을 별도 프레임에 실행했다. 작업 시간은 해당 메서드 호출 전후의 경과 시간이다. 할당량은 Unity가 보고한 프레임 전체 값이므로 다른 시스템의 활동도 포함한다.',
        '', '| 작업 | 회차당 횟수 | 중앙값 ms | P95 ms | 최대 ms | 프레임 GC P95 B |',
        '|---|---:|---:|---:|---:|---:|']
    for part,label in enumerate(['인양 계산','미리보기 HUD','연출 시작','수동 저장','일시정지 열기','계속하기'],1):
        rows=[[r for r in data if r['part']==part] for data,_ in runs]
        def values(stat):
            return ' / '.join(f"{stat(field(group,'workUs'))/1000:.3f}" for group in rows)
        gc=' / '.join(f"{pct(field(group,'frameGC')):.0f}" for group in rows)
        lines.append(f'| {label} | {len(rows[0])} | {values(stats.median)} | {values(pct)} | {values(max)} | {gc} |')
    late=' / '.join(f'{t:.2f}' for _,t in runs)
    lines += ['', '## 해석', '',
        '- 대기 중 할당이 있었던 프레임 수는 ' + ' / '.join(str(sum(r['phase']==1 and r['frameGC']>0 for r in data)) for data,_ in runs) + '이다. 1회차에서 관측한 단발성 할당의 발생 주체는 특정하지 못했다.',
        '- 메인 스레드 시간은 프레임 제한에 따른 대기 시간을 포함할 수 있다. 강가 Update는 게임의 입력과 상태 처리 시간이다. 계산·화면·연출의 분리 측정은 별도 호출로 수행했다.',
        '- UI 변경은 강가의 Graphic 정점 갱신 요청 수다. 한 요소에 여러 번 발생할 수 있다. 배치는 Canvas.PrepareBatches 시간이다. 음원은 재생 중인 음소거 해제 AudioSource 수로 예약 재생을 포함할 수 있다.',
        '- 예열 후 매 회차 60초 대기, 고정 인양 100회, 일시정지 열고 닫기 20회, 수동 저장 30회를 수행했다. 저장과 인양을 분리하기 위해 같은 판 사본을 사용했다. 1·20·100번째는 끝까지 보고 나머지 97회는 여섯 프레임 뒤 넘겼다. 중단 시 잔상과 예약음도 검사했다.',
        f'- 회차마다 18개의 발동 표시가 모두 나타났다. 음원 예약 시각과 표시가 관측된 DSP 시각의 최대 차이는 {late}ms였다. 실제 스피커나 모니터의 출력 지연은 포함하지 않았다.',
        '- 36명 인계, 물품 6개, 할당 첫 달성이 겹치는 조건이다. 모든 구간의 최댓값과 느린 프레임 수를 함께 기록해 일시적인 지연도 확인할 수 있다.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    report = render([load(i) for i in range(1,5)])
    (Path(__file__).parent / 'Measurements.md').write_text(report,encoding='utf-8')
    print(report)

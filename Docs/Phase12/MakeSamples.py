"""새 프로필에 시연용 장면을 준비한다. 실사용 세이브를 열지 않는다."""
import json
from pathlib import Path
import runpy
import uuid

root = Path(__file__).resolve().parents[2]
build = root / 'Builds/Phase12'
previous = runpy.run_path(str(root / 'Docs/Phase9/MakeSamples.py'))['prepare']
previous.__globals__['build'] = build


def prepare(mode, key):
    if mode == 'Fresh':
        return
    if mode == 'Legacy':
        previous('Final', key)
        return
    previous('Normal', key)
    folder = build / 'Checks/Profiles' / key
    data = json.loads((folder / 'slot.json').read_text(encoding='utf-8-sig'))
    data.update(version=13, firstHaulComplete=True)
    run = data['shifts'][0]
    run.update(longRun=True, offered=0, earnings=0, delivered=0, actionId=0, report=0,
               dailyStoryRead=False, orderPending=False, briefingPending=True)
    if mode == 'First':
        data['firstHaulComplete'] = False
        seed = 2
        souls = [0, 3, 0, 3, 0, 3, 0, 3, 3, 0, 0, 0]
        run.update(runId=seed, wallet=0, tutorialRun=True, orderPending=True, briefingPending=False)
        for _ in range(28):
            seed = seed * 48271 % 2147483647
            souls.append(0 if seed % 10 < 6 else 3)
        run.update(souls=souls, randomState=seed)
    else:
        day = {'Lights': 4, 'Test': 8, 'Shop': 10, 'Last': 14, 'Risk': 11}[mode]
        run.update(day=day, wallet=312, previousDelivered=28 * (day-1),
                   gearLevels=[2, 2, 2, 2, 0], equipped=[25, 28, 31, 34, 37, 41],
                   souls=([0, 3, 0, 1, 2, 3, 5, 4] + list(range(12))*3)[:40])
        if mode == 'Lights':
            run.update(gearLevels=[1, 1, 0, 0, 0], equipped=[1, 25, 31],
                       souls=([0, 3, 6, 1, 2, 5, 4, 7]*5))
        if mode == 'Risk':
            run.update(equipped=[39, 40, 38, 34, 36, 7], gearLevels=[2, 2, 2, 2, 2])
        if mode == 'Shop':
            run.update(earnings=500, delivered=96, report=4, stock=[37, 38, 39, 40, 41, 42],
                       equipped=[25, 28, 31, 34], actionId=5, dailyStoryRead=True, briefingPending=False)
    for filename in ('slot.json', 'slot.bak'):
        (folder / filename).write_text(json.dumps(data, indent=4), encoding='utf-8')


if __name__ == '__main__':
    for mode in ['Fresh', 'First', 'Lights', 'Test', 'Risk', 'Shop', 'Last', 'Legacy']:
        key = uuid.uuid4().hex
        prepare(mode, key)
        cmd = (f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key} '
               '-screen-width 1280 -screen-height 720 -screen-fullscreen 0\n')
        (build / (mode + '.cmd')).write_text(cmd, encoding='ascii')

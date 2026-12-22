"""Phase 9 시연은 실행 파일 옆 독립 저장을 사용한다."""
import json
import runpy
import uuid
from pathlib import Path

root = Path(__file__).resolve().parents[2]
build = root / 'Builds/Phase9'
sample = runpy.run_path(str(root / 'Docs/Phase5/MakeSamples.py'))['sample']


def prepare(mode, key):
    if mode == 'ThreeSlots':
        prepare('Normal', key)
        prepare('Cork', Path(key)/'Slot2')
        prepare('Final', Path(key)/'Slot3')
        return
    profile = json.loads(sample(60))
    profile['version'] = 12
    s = profile['shifts'][0]
    cells = s.pop('souls')
    s.update(equipped=[], stock=[], restocked=False, briefingPending=False, tutorialRun=False,
             orderPending=False, merchantPending=False, gearLevels=[0]*5, bottle=[], uncorkRoll=0,
             previousDelivered=0, promotionPending=False, repeatBottleChoice=False, lastBottleOpen=False,
             dailyStoryRead=False, runId=16384, souls=cells)
    if mode in ('Normal', 'Retry', 'Damaged', 'Interrupted', 'Legacy', 'Future', 'BothBad'):
        s.update(actionId=3, delivered=12, earnings=36)
    elif mode == 'Cork':
        s.update(day=5, actionId=1, delivered=4, earnings=12, previousDelivered=106,
                 gearLevels=[2,2,2,2,1], equipped=[1,5,6,23,24], randomState=4)
        cells[:6] = [0,3,0,1,2,3]
    elif mode == 'Pay':
        s.update(day=2, earnings=80, previousDelivered=20, report=1, wallet=39)
    elif mode == 'Exchange':
        s.update(report=4, wallet=39, equipped=[1,11,6,7], stock=[2,12,25,28,4,15])
    elif mode == 'Shop':
        s.update(report=4, wallet=39, stock=[1,2,7,11,6,15])
    elif mode == 'Verdict':
        s.update(actionId=4, earnings=35, delivered=12, report=1)
    elif mode == 'Promotion':
        s.update(day=2, earnings=80, previousDelivered=20, report=2, wallet=40)
    elif mode in ('Triple', 'ThreeSigns'):
        s.update(day=2, earnings=80, previousDelivered=20, report=4, wallet=40,
                 randomState=4, stock=[25,26,7,1,2,6])
    elif mode == 'Final':
        profile['settings'].update(music=35, colorVision=1)
        s.update(day=7, earnings=218, previousDelivered=208, delivered=50, wallet=40, report=1,
                 gearLevels=[2,2,1,1,1], equipped=[1,2,7,11,15], repeatBottleChoice=True,
                 lastBottleOpen=True, dailyStoryRead=True)
    else:
        raise ValueError(mode)

    folder = build / 'Checks/Profiles' / key
    folder.mkdir(parents=True, exist_ok=False)
    def store(name, data):
        (folder / name).write_text(json.dumps(data, indent=4), encoding='utf-8')

    if mode == 'Legacy':
        profile['version'] = 3
        del profile['shifts'], profile['firstHaulComplete']
        profile['progress'] = [dict(voyageId=12, actionId=1, step=1, night=1, selectedColumn=-1,
                                    mass=0, basePrice=0, bonusHalfSteps=0)]
    else:
        store('slot.bak', profile)
        profile['sequence'] += 1
        s['wallet'] += 1
    if mode in ('Damaged', 'BothBad'):
        (folder / 'Transfer').mkdir()
        store('Transfer/healthy.json', profile)
        if mode == 'BothBad':
            (folder / 'slot.bak').write_text('{', encoding='utf-8')
        (folder / 'slot.json').write_text('{', encoding='utf-8')
        return
    if mode == 'Future':
        profile['version'] = 999
    store('slot.json', profile)
    if mode == 'Interrupted':
        profile['sequence'] += 1
        s.update(actionId=4, delivered=16, earnings=48)
        store('slot.tmp', profile)


if __name__ == '__main__':
    build.mkdir(parents=True, exist_ok=True)
    for mode in ('Normal', 'Damaged', 'Interrupted', 'Legacy', 'Future', 'BothBad', 'Fresh', 'Cork', 'Shop', 'ThreeSlots'):
        key = uuid.uuid4().hex
        if mode != 'Fresh':
            prepare(mode, key)
        (build / (mode + '.cmd')).write_text(
            f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key}\n', encoding='ascii')

"""Phase 8 시연은 실행 파일 옆 독립 저장을 사용한다."""
import json
import runpy
import uuid
from pathlib import Path

root = Path(__file__).resolve().parents[2]
build = root / 'Builds/Phase8'
sample = runpy.run_path(str(root / 'Docs/Phase5/MakeSamples.py'))['sample']


def prepare(mode, key):
    profile = json.loads(sample(60))
    profile['version'] = 11
    s = profile['shifts'][0]
    cells = s.pop('souls')
    s.update(equipped=[], stock=[], restocked=False, briefingPending=False, tutorialRun=False,
             orderPending=False, merchantPending=False, gearLevels=[0]*5, bottle=[], uncorkRoll=0,
             previousDelivered=0, promotionPending=False, repeatBottleChoice=False, lastBottleOpen=False,
             dailyStoryRead=False, souls=cells)
    if mode == 'Verdict':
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
    (folder / 'slot.json').write_text(json.dumps(profile, indent=4), encoding='utf-8')


if __name__ == '__main__':
    for mode in ('Verdict', 'Promotion', 'Triple', 'ThreeSigns', 'Final', 'Fresh'):
        key = uuid.uuid4().hex
        if mode != 'Fresh':
            prepare(mode, key)
        (build / (mode + '.cmd')).write_text(
            f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key}\n', encoding='ascii')

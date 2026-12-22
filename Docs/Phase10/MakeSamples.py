"""Windows 개발 빌드 전용. 기존 플레이어 저장과 분리한 고정 시드 시연."""
from pathlib import Path
import json
import runpy
import uuid

root = Path(__file__).resolve().parents[2]
build = root / "Builds/Phase10"
sample = runpy.run_path(str(root / 'Docs/Phase5/MakeSamples.py'))['sample']
modes = ['Mix', 'Effects', 'Silent', 'Zero', 'Four', 'Contrast', 'Protan', 'Deutan', 'Tritan',
         'Reduced', 'NoTransition', 'Chain', 'QuietChain']


def prepare(mode, key):
    assert mode in modes
    profile = json.loads(sample(36))
    profile['version'] = 12
    s = profile['shifts'][0]
    prefs = profile['settings']
    cells = s.pop('souls')
    cells[:6] = [0, 3, 0, 1, 2, 3]
    size = {'Zero': 0, 'Four': 4}.get(mode, 6)
    s.update(day=5, actionId=1, delivered=4, earnings=12, randomState=4,
             equipped=[1,5,6,7,23,24][:size], stock=[], restocked=False,
             briefingPending=False, tutorialRun=False, orderPending=False, merchantPending=False,
             gearLevels=[2,2,2,2,1], bottle=[], uncorkRoll=0, previousDelivered=106,
             promotionPending=False, repeatBottleChoice=True, lastBottleOpen=True,
             dailyStoryRead=True, runId=31415, souls=cells)
    if mode in ('Chain', 'QuietChain'):
        s.update(actionId=0, delivered=0, earnings=0, gearLevels=[0]*5,
                 equipped=[25,26,27,28,29,30], repeatBottleChoice=False, lastBottleOpen=False)
        cells[:] = [0,3,0,3,1,2,6,3, 2,3,6,0,0,4,0,3, 5,3,1,0,4,0,3,0,
                    6,0,0,2,3,3,0,0, 1,0,4,5,0,6,0,2]
    if mode == 'Effects':
        prefs['music'] = 0
    if mode in ('Silent','QuietChain'):
        prefs['master'] = 0
    if mode in ('Reduced','QuietChain'):
        prefs['reduceMotion'] = True
    if mode == 'Contrast':
        prefs['highContrast'] = True
    if mode == 'NoTransition':
        prefs['transitions'] = False
    prefs['colorVision'] = {'Protan':1, 'Deutan':2, 'Tritan':3}.get(mode, 0)
    folder = build/'Checks/Profiles'/key
    folder.mkdir(parents=True, exist_ok=False)
    (folder/'slot.json').write_text(json.dumps(profile, indent=4), encoding="utf-8")


def prepare_story_checks():
    build.mkdir(parents=True, exist_ok=True)
    slots = runpy.run_path(str(root / 'Docs/Phase9/MakeSamples.py'))['prepare']
    slots.__globals__['build'] = build
    for name, mode in [('FirstSouls', None), ('RiverRepeat', 'Cork'), ('Records', 'ThreeSlots')]:
        key = uuid.uuid4().hex
        if mode:
            slots(mode, key)
        (build / (name + '.cmd')).write_text(
            f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key} -screen-width 1280 -screen-height 720 -screen-fullscreen 0\n',
            encoding='ascii')


if __name__ == '__main__':
    prepare_story_checks()
    # 반복 비교는 지정된 시험 기록에서만 시작한다. 보상을 저장하지 않는다.
    demo = uuid.uuid4().hex
    prepare('Mix', demo)
    (build/'Twenty.cmd').write_text(
        f'@echo off\nstart "" "%~dp0AfterRiver.exe" -checkTitle -checkShift weekPerfListen -testProfile {demo} -screen-width 1920 -screen-height 1080 -screen-fullscreen 0\n', encoding='ascii')
    for mode in modes:
        key = uuid.uuid4().hex
        prepare(mode, key)
        (build/(mode+'.cmd')).write_text(
            f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key} -screen-width 1920 -screen-height 1080 -screen-fullscreen 0\n',encoding='ascii')

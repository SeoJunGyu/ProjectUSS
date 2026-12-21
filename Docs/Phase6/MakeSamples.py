"""Local samples for the Phase 6 development player. Never modify an existing slot."""
import json
from pathlib import Path
import runpy
import uuid

root = Path(__file__).resolve().parents[2]
build = root / "Builds/Phase6"
profile = runpy.run_path(str(root / 'Docs/Phase5/MakeSamples.py'))['sample']


def prepare(mode, key):
    data = json.loads(profile(60, mode == 'Swap5'))
    shift = data["shifts"][0]
    if mode in ('MerchantGuide','MerchantFree'):
        data['version'] = 9
        board = shift.pop('souls')
        shift.update(report=1, equipped=[], stock=[], restocked=False, briefingPending=False,
                     tutorialRun=mode == 'MerchantGuide', orderPending=False, merchantPending=False, souls=board)
    elif mode == "ReviewUX":
        shift.update(report=1)
    elif mode == "Settled":
        # Load a real schema 6 shape before the first visit.
        shift.update(report=2, earnings=86, wallet=50)
    else:
        data["version"] = 7
        board = shift.pop("souls")
        gear = [1, 11, 6, 7, 8, 21]
        shift.update(report=4, wallet=50, equipped=[], stock=[1,2,7,11,6,12], restocked=False, souls=board)
        if mode == "Sundial":
            shift.update(stock=[15,1,7,2,11,6])
        if mode.startswith("Swap"):
            capacity = int(mode[-1])
            shift.update(day={4:1,5:3,6:5}[capacity], earnings={4:60,5:78,6:122}[capacity],
                         equipped=gear[:capacity], stock=[2,4,10,12,13,14])
        if mode == "Chain":
            shift.update(day=2, report=0, earnings=0, delivered=0, actionId=0, equipped=gear[:4], stock=[])
            board[:8] = [0,3,0,3,1,4,4,1]
    folder = build / 'Checks/Profiles' / key
    folder.mkdir(parents=True, exist_ok=False)
    (folder/'slot.json').write_text(json.dumps(data, indent=4), encoding="utf-8")


if __name__ == "__main__":
    for mode in ['Market50','Swap4','Swap5','Swap6','Chain','ReviewUX','Sundial','MerchantGuide','MerchantFree']:
        key = uuid.uuid4().hex
        prepare(mode, key)
        launch = f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key}\n'
        (build/(mode+'.cmd')).write_text(launch, encoding='ascii')
    (build/'FirstDay.cmd').write_text('@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial\n', encoding='ascii')

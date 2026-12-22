"""Phase 7 개발 빌드용 독립 저장. 기존 프로필은 수정하지 않는다."""
import json, runpy, uuid
from pathlib import Path

root = Path(__file__).resolve().parents[2]
build = root/'Builds/Phase7'
sample = runpy.run_path(str(root/'Docs/Phase5/MakeSamples.py'))['sample']

def prepare(mode,key):
    profile = json.loads(sample(60))
    profile['version'] = 10
    s = profile['shifts'][0]
    cells = s.pop('souls')
    s.update(report=4, wallet=40, equipped=[], stock=[1,2,7,11,6,15], restocked=False,
             briefingPending=False,tutorialRun=False,orderPending=False,merchantPending=False,
             gearLevels=[0]*5,bottle=[],uncorkRoll=0,previousDelivered=0,promotionPending=False,souls=cells)
    if mode in ('Echo','EchoQuiet','EchoCork'):
        s.update(day=5,actionId=0,delivered=0,earnings=0,report=0,stock=[],previousDelivered=110,
                 gearLevels=[0]*5,equipped=[25,26,27,28,29,30],randomState=4)
        cells[:]=[0,3,0,3,1,2,6,3, 2,3,6,0,0,4,0,3, 5,3,1,0,4,0,3,0, 6,0,0,2,3,3,0,0, 1,0,4,5,0,6,0,2]
        if mode=='EchoQuiet':
            profile['settings'].update(reduceMotion=True,colorVision=1)
        if mode=='EchoCork':
            s['gearLevels']=[2,2,2,2,2]
            cells[:6]=[0,3,6,1,2,2]
    elif mode=='SwapConfirm':
        s.update(equipped=[1,11,6,7],stock=[2,12,25,28,4,15])
    elif mode=='EchoShop':
        s.update(day=4,previousDelivered=96,earnings=160,wallet=62,stock=[25,26,27,28,29,30],gearLevels=[2,1,1,0,0])
    elif mode.startswith('Cork'):
        level = int(mode[-1])
        s.update(day=5,actionId=1,delivered=4,earnings=12,report=0,stock=[],previousDelivered=106,
                 gearLevels=[2,2,2,2,level],equipped=[1,5,6,23,24],randomState=4 if mode=='CorkWin1' else 1)
        cells[:6] = [0,3,0,1,2,3]
        if mode=='CorkLoss2':
            s['gearLevels']=[1,0,0,0,2]
            s['equipped']=[1,7]
    elif mode.startswith('Rank'):
        day=int(mode[-1])-1
        s.update(day=day, report=2, stock=[], earnings=80 if day==2 else 124, previousDelivered=20*(day-1),
                 gearLevels=[1,1,0,0,0],equipped=[1,7,11])
    elif mode in ('Final','FinalCheck','FinalCalm'):
        if mode=='FinalCalm':
            profile['settings'].update(reduceMotion=True,transitions=False)
        s.update(day=7,report=1,stock=[],earnings=218,delivered=50,previousDelivered=208,
                 gearLevels=[2,2,1,1,0],equipped=[1,2,7,11,15])
    elif mode=='Verdict':
        s.update(actionId=4,delivered=12,earnings=35,report=1,stock=[],wallet=0)
    elif mode!='Forge':
        raise ValueError(mode)
    folder=build/'Checks/Profiles'/key
    folder.mkdir(parents=True,exist_ok=False)
    (folder/'slot.json').write_text(json.dumps(profile,indent=4),encoding='utf-8')

if __name__=='__main__':
    for mode in ('SwapConfirm','Echo','EchoShop','EchoQuiet','EchoCork','Forge','Cork0','CorkWin1','CorkLoss1','CorkLoss2','Rank3','Rank5','Final','Verdict','FirstDay'):
        key=uuid.uuid4().hex
        if mode!='FirstDay':
            prepare(mode,key)
        (build/(mode+'.cmd')).write_text(f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key}\n',encoding='ascii')

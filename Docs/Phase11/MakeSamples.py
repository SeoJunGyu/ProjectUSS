"""Phase 11 독립 저장으로 청등 UI를 확인한다."""
from pathlib import Path
import runpy
import uuid

root = Path(__file__).resolve().parents[2]
build = root / "Builds/Phase11"


def prepare(mode, key):
    if mode == 'Fresh':
        return
    phase = 7 if mode in ('EchoShop', 'Forge') else 10 if mode in ('Mix', 'Reduced', 'Contrast') else 9
    source = runpy.run_path(str(root / f'Docs/Phase{phase}/MakeSamples.py'))
    example = source['prepare']
    example.__globals__['build'] = build
    example(mode, key)


if __name__ == '__main__':
    build.mkdir(parents=True, exist_ok=True)
    for mode in ['Fresh', 'ThreeSlots', 'Cork', 'Forge', 'Exchange', 'EchoShop', 'Promotion',
                 'Verdict', 'Final', 'Contrast', 'Reduced']:
        key = uuid.uuid4().hex
        prepare(mode, key)
        command = (f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key} '
                   '-screen-width 1280 -screen-height 720 -screen-fullscreen 0\n')
        (build / (mode + '.cmd')).write_text(command, encoding='ascii')

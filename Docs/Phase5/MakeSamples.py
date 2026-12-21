"""Development-only report profiles. Existing slots are never overwritten."""
from pathlib import Path
import json
import uuid
from datetime import datetime, timezone

root = Path(__file__).resolve().parents[2] / "Builds/Phase5"
profiles = root / "Checks/Profiles"


def sample(pay, contrast=False):
    attempts, count = {35: (4, 12), 36: (3, 12), 60: (5, 20)}[pay]
    settings = dict(master=80, music=80, effects=100, highContrast=contrast,
                    transitions=not contrast, reduceMotion=contrast, rightClickRecover=True,
                    numberKeys=True, enterConfirm=True, lastTab=0, colorVision=2 if contrast else 0)
    shift = dict(actionId=attempts, day=1, earnings=pay, delivered=count, randomState=17533,
                 wallet=0, report=0, souls=[0, 3, 0, 3, 0, 3, 0, 3, 3, 0, 0, 0, 0, 3, 3, 0,
                                         3, 0, 0, 3, 0, 3, 0, 3, 0, 0, 3, 3, 0, 3, 3, 0, 3, 3, 0, 3, 0, 0, 0, 3])
    now = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%S.%f0Z")
    profile = dict(version=6, sequence=attempts+1, savedUtc=now, settings=settings,
                   record=dict(clears=0, memoryMask=0), progress=[], shifts=[shift], firstHaulComplete=True)
    return json.dumps(profile, indent=4)


def prepare(pay, key, contrast=False):
    directory = profiles / key
    directory.mkdir(parents=True, exist_ok=False)
    (directory / "slot.json").write_text(sample(pay, contrast), encoding="utf-8")


if __name__ == "__main__":
    for amount in (35, 36, 60):
        key = uuid.uuid4().hex
        prepare(amount, key)
        command = f'@echo off\nstart "" "%~dp0AfterRiver.exe" -previewTutorial -testProfile {key}\n'
        (root / f"Report{amount}.cmd").write_text(command, encoding="ascii")
